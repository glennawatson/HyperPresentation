// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// The images of a window that the GPU presents. Each frame is drawn into the backend's own frame image and then copied into the next
/// window image on the GPU, so drawing is the same whether or not a window is attached.
/// </summary>
[DebuggerDisplay("VulkanSwapchain: {_width} x {_height}, {_imageCount} images")]
public sealed class VulkanSwapchain : IVulkanFrameOutput
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 112;

    /// <summary>The most window images the swapchain keeps.</summary>
    private const int MaxImages = 8;

    /// <summary>The most surface formats read from the driver.</summary>
    private const int MaxFormats = 64;

    /// <summary>The size of a VkSurfaceFormatKHR.</summary>
    private const int SurfaceFormatSize = 8;

    /// <summary>The size of VkSurfaceCapabilitiesKHR.</summary>
    private const int CapabilitiesSize = 52;

    /// <summary>The offset of the fewest images in the capabilities.</summary>
    private const int MinImageCountOffset = 0;

    /// <summary>The offset of the largest image count in the capabilities.</summary>
    private const int MaxImageCountOffset = 4;

    /// <summary>The offset of the current extent in the capabilities.</summary>
    private const int CurrentExtentOffset = 8;

    /// <summary>The offset of the smallest extent in the capabilities.</summary>
    private const int MinImageExtentOffset = 16;

    /// <summary>The offset of the largest extent in the capabilities.</summary>
    private const int MaxImageExtentOffset = 24;

    /// <summary>The offset of the current transform in the capabilities.</summary>
    private const int CurrentTransformOffset = 40;

    /// <summary>The offset of the supported composite alpha bits in the capabilities.</summary>
    private const int SupportedCompositeAlphaOffset = 44;

    /// <summary>The offset of the supported usage bits in the capabilities.</summary>
    private const int SupportedUsageOffset = 48;

    /// <summary>The size of one side of an extent in the capabilities.</summary>
    private const int ExtentSideSize = 4;

    /// <summary>The offset of the optimal tiling features in VkFormatProperties.</summary>
    private const int OptimalTilingFeaturesOffset = 4;

    /// <summary>The size of VkFormatProperties.</summary>
    private const int FormatPropertiesSize = 12;

    /// <summary>The window images asked for: one shown and one being drawn.</summary>
    private const uint WantedImages = 2;

    /// <summary>The image transition of a window image before the frame is copied into it. What it held is not kept.</summary>
    private static readonly ImageTransition ToCopyTarget = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutTransferDestination,
        0,
        VkEnums.AccessTransferWrite,
        VkEnums.StageTopOfPipe,
        VkEnums.StageTransfer);

    /// <summary>The image transition of a window image once the frame is in it.</summary>
    private static readonly ImageTransition ToPresent = new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutPresentSource,
        VkEnums.AccessTransferWrite,
        0,
        VkEnums.StageTransfer,
        VkEnums.StageColorAttachmentOutput);

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The window surface.</summary>
    private readonly ulong _surface;

    /// <summary>The semaphore the driver signals when a window image is ready to draw into.</summary>
    private readonly ulong _acquired;

    /// <summary>The window images.</summary>
    private readonly ulong[] _images = new ulong[MaxImages];

    /// <summary>The semaphores signalled when the frame has been copied into a window image, one for each image, which presenting waits on.</summary>
    private readonly ulong[] _finished = new ulong[MaxImages];

    /// <summary>The format and colour space of the window images.</summary>
    private readonly SurfaceFormat _format;

    /// <summary>The swapchain handle, or 0 while the window has no size.</summary>
    private ulong _swapchain;

    /// <summary>The number of window images.</summary>
    private uint _imageCount;

    /// <summary>The index of the window image this frame goes to.</summary>
    private uint _current;

    /// <summary>The index the last acquire gave.</summary>
    private uint _acquiredIndex;

    /// <summary>The width the window asked for.</summary>
    private int _width;

    /// <summary>The height the window asked for.</summary>
    private int _height;

    /// <summary>The width of the window images, which is the surface's own width when the surface has one.</summary>
    private int _extentWidth;

    /// <summary>The height of the window images, which is the surface's own height when the surface has one.</summary>
    private int _extentHeight;

    /// <summary>Whether a window image was acquired for the frame being recorded.</summary>
    private bool _hasImage;

    /// <summary>Initializes a new instance of the <see cref="VulkanSwapchain"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The window surface, which the swapchain owns from here on.</param>
    /// <param name="acquired">The semaphore signalled when a window image is ready.</param>
    private VulkanSwapchain(VulkanContext context, ulong surface, ulong acquired)
    {
        _context = context;
        _surface = surface;
        _acquired = acquired;
        _format = ChooseSurfaceFormat(context, surface);
    }

    /// <inheritdoc/>
    public VulkanSubmitSync Sync => _hasImage ? new(_acquired, _finished[_current]) : default;

    /// <summary>Makes a swapchain for an X11 window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="display">The Xlib display pointer.</param>
    /// <param name="window">The X11 window id.</param>
    /// <returns>The swapchain, or <see langword="null"/> when the GPU cannot present to the window.</returns>
    public static VulkanSwapchain? TryCreateForXlib(VulkanContext context, nint display, nuint window) =>
        context.CanPresent ? FromSurface(context, CreateXlibSurface(context, display, window)) : null;

    /// <summary>Makes a swapchain for a Windows window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="instance">The module handle of the program that owns the window.</param>
    /// <param name="window">The window handle.</param>
    /// <returns>The swapchain, or <see langword="null"/> when the GPU cannot present to the window.</returns>
    /// <exception cref="EntryPointNotFoundException">The Vulkan loader is not the Windows one.</exception>
    public static VulkanSwapchain? TryCreateForWin32(VulkanContext context, nint instance, nint window) =>
        context.CanPresent ? FromSurface(context, CreateWin32Surface(context, instance, window)) : null;

    /// <summary>Makes a surface for an X11 window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="display">The Xlib display pointer.</param>
    /// <param name="window">The X11 window id.</param>
    /// <returns>The surface, or 0 when the driver refused.</returns>
    public static ulong CreateXlibSurface(VulkanContext context, nint display, nuint window)
    {
        Span<byte> info = stackalloc byte[StructSize];
        WriteWindowSurfaceInfo(info, VkEnums.XlibSurfaceCreateInfoType, display, (nint)window);
        return VkResults.MadeOrNone(NativeMethods.CreateXlibSurface(context.Instance, info, out var surface), surface);
    }

    /// <summary>
    /// Writes the create info of a window surface. Xlib and Win32 share its layout: the structure type, no next structure, no flags,
    /// then the handle of the connection or program that owns the window, and the window.
    /// </summary>
    /// <param name="info">The buffer to write into.</param>
    /// <param name="type">The structure type.</param>
    /// <param name="owner">The Xlib display or the Win32 module handle.</param>
    /// <param name="window">The window.</param>
    public static void WriteWindowSurfaceInfo(Span<byte> info, uint type, nint owner, nint window)
    {
        var writer = new VkWriter(info);
        writer.U32(type);
        writer.Pointer(0);
        writer.U32(0);
        writer.Pointer(owner);
        writer.Pointer(window);
    }

    /// <summary>Makes a swapchain on a surface, or lets the surface go when the GPU cannot present to it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface, which the swapchain owns from here on, or 0 when the driver refused to make one.</param>
    /// <returns>The swapchain, or <see langword="null"/> when there is no surface or the GPU cannot present to it.</returns>
    public static VulkanSwapchain? FromSurface(VulkanContext context, ulong surface)
    {
        if (surface == 0)
        {
            return null;
        }

        var asked = NativeMethods.GetSurfaceSupport(context.PhysicalDevice, context.QueueFamily, surface, out var supported);

        // A surface the queue family cannot present to must not be asked for its capabilities.
        var usable = Both(IsSupported(asked, supported), new SurfaceQuery(context, surface), static query => CanBlitTo(query.Context, query.Surface));
        return Finish(context, surface, CreateSemaphoreIf(context, usable));
    }

    /// <summary>Makes the swapchain once its semaphore exists, or lets the surface go.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface, which the swapchain owns from here on.</param>
    /// <param name="semaphore">The semaphore signalled when a window image is ready, or 0 when there is none.</param>
    /// <returns>The swapchain, or <see langword="null"/> when there is no semaphore.</returns>
    public static VulkanSwapchain? Finish(VulkanContext context, ulong surface, ulong semaphore)
    {
        if (semaphore == 0)
        {
            NativeMethods.DestroySurface(context.Instance, surface);
            return null;
        }

        return new(context, surface, semaphore);
    }

    /// <summary>Makes a semaphore when one is wanted.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="wanted">Whether to make the semaphore.</param>
    /// <returns>The semaphore, or 0 when none was wanted or the driver refused.</returns>
    public static ulong CreateSemaphoreIf(VulkanContext context, bool wanted)
    {
        if (!wanted)
        {
            return 0;
        }

        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.SemaphoreCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        return VkResults.MadeOrNone(NativeMethods.CreateSemaphore(context.Device, info, out var handle), handle);
    }

    /// <summary>Tells whether the queue can present to a surface.</summary>
    /// <param name="asked">The VkResult of the question.</param>
    /// <param name="supported">The answer, non-zero for yes.</param>
    /// <returns><see langword="true"/> when the question was answered yes.</returns>
    public static bool IsSupported(int asked, uint supported) => asked == VkConstants.Success && supported != 0;

    /// <summary>Tells whether a window image was handed out.</summary>
    /// <param name="acquired">The VkResult of the request.</param>
    /// <returns><see langword="true"/> when there is an image, including one that no longer matches the window exactly.</returns>
    public static bool IsImageReady(int acquired) => acquired is VkConstants.Success or VkEnums.Suboptimal;

    /// <summary>Picks the format of the window images: BGRA when the surface has it, otherwise its first format, which the copy converts to.</summary>
    /// <param name="formats">The surface's VkSurfaceFormatKHR list.</param>
    /// <returns>The format, or BGRA when the driver listed nothing.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint ChooseFormat(ReadOnlySpan<byte> formats) => ChooseSurfaceFormat(formats).Format;

    /// <summary>Picks the format and colour space of the window images: BGRA when the surface has it, otherwise its first pair, which the copy converts to.</summary>
    /// <param name="formats">The surface's VkSurfaceFormatKHR list, each a format followed by its colour space.</param>
    /// <returns>The pair, which is always one the surface listed unless it listed nothing; then BGRA with the first colour space.</returns>
    public static SurfaceFormat ChooseSurfaceFormat(ReadOnlySpan<byte> formats)
    {
        for (var at = 0; at + SurfaceFormatSize <= formats.Length; at += SurfaceFormatSize)
        {
            if (MemoryMarshal.Read<uint>(formats[at..]) == VkEnums.FormatB8G8R8A8Unorm)
            {
                return new(VkEnums.FormatB8G8R8A8Unorm, MemoryMarshal.Read<uint>(formats[(at + sizeof(uint))..]));
            }
        }

        return formats.Length < SurfaceFormatSize
            ? new(VkEnums.FormatB8G8R8A8Unorm, 0)
            : new(MemoryMarshal.Read<uint>(formats), MemoryMarshal.Read<uint>(formats[sizeof(uint)..]));
    }

    /// <summary>Picks the number of window images: at least two, as many as the surface needs, and no more than it allows.</summary>
    /// <param name="least">The fewest images the surface needs.</param>
    /// <param name="most">The most images the surface allows, or 0 for no limit.</param>
    /// <returns>The number of images to ask for.</returns>
    public static uint ImageCount(uint least, uint most)
    {
        var wanted = Math.Max(WantedImages, least);
        return most == 0 ? wanted : Math.Min(wanted, most);
    }

    /// <summary>Works out what a swapchain on a surface is made with, from the surface's capabilities and the size the window asked for.</summary>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR, 52 bytes.</param>
    /// <param name="width">The width the window asked for.</param>
    /// <param name="height">The height the window asked for.</param>
    /// <returns>The settings, or <see langword="null"/> when the surface cannot have a swapchain now: it has no size, or its images cannot be copied into.</returns>
    public static SwapchainSettings? ChooseSettings(ReadOnlySpan<byte> capabilities, int width, int height)
    {
        if (!SupportsTransferDestination(capabilities))
        {
            return null;
        }

        var current = ReadExtent(capabilities, CurrentExtentOffset);

        // A surface that sets its own size reports it; one that takes the window's size reports a size no window has.
        var extent = current.Width == VkEnums.UndefinedExtent
            ? new SurfaceExtent(
                Fit((uint)Math.Max(width, 0), ReadExtent(capabilities, MinImageExtentOffset).Width, ReadExtent(capabilities, MaxImageExtentOffset).Width),
                Fit((uint)Math.Max(height, 0), ReadExtent(capabilities, MinImageExtentOffset).Height, ReadExtent(capabilities, MaxImageExtentOffset).Height))
            : current;
        return extent.Width == 0 || extent.Height == 0
            ? null
            : new SwapchainSettings(
                extent.Width,
                extent.Height,
                ImageCount(MemoryMarshal.Read<uint>(capabilities[MinImageCountOffset..]), MemoryMarshal.Read<uint>(capabilities[MaxImageCountOffset..])),
                MemoryMarshal.Read<uint>(capabilities[CurrentTransformOffset..]),
                ChooseCompositeAlpha(MemoryMarshal.Read<uint>(capabilities[SupportedCompositeAlphaOffset..])),
                VkEnums.ImageUsageTransferDestination);
    }

    /// <summary>Picks the composite alpha mode: opaque when the surface allows it, otherwise the first it does.</summary>
    /// <param name="supported">The surface's supported composite alpha bits.</param>
    /// <returns>The bit to ask for.</returns>
    public static uint ChooseCompositeAlpha(uint supported)
    {
        foreach (var bit in (ReadOnlySpan<uint>)[VkEnums.CompositeAlphaOpaque, VkEnums.CompositeAlphaPreMultiplied, VkEnums.CompositeAlphaPostMultiplied, VkEnums.CompositeAlphaInherit])
        {
            if ((supported & bit) != 0)
            {
                return bit;
            }
        }

        return VkEnums.CompositeAlphaOpaque;
    }

    /// <summary>Tells whether the surface's images can be the destination of a copy, which is how frames reach them.</summary>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR, 52 bytes.</param>
    /// <returns><see langword="true"/> when the surface supports the transfer destination usage.</returns>
    public static bool SupportsTransferDestination(ReadOnlySpan<byte> capabilities) =>
        (MemoryMarshal.Read<uint>(capabilities[SupportedUsageOffset..]) & VkEnums.ImageUsageTransferDestination) != 0;

    /// <summary>Tells whether a format can be the destination of a blit when its image has optimal tiling, as a window image does.</summary>
    /// <param name="formatProperties">The VkFormatProperties of the format, 12 bytes.</param>
    /// <returns><see langword="true"/> when the format supports blit destinations.</returns>
    public static bool SupportsBlitDestination(ReadOnlySpan<byte> formatProperties) =>
        (MemoryMarshal.Read<uint>(formatProperties[OptimalTilingFeaturesOffset..]) & VkEnums.FormatFeatureBlitDestination) != 0;

    /// <summary>Tells whether a swapchain has to be made again after a call, because its images no longer fit the surface.</summary>
    /// <param name="result">The VkResult of the acquire or present call.</param>
    /// <param name="capabilities">The surface's VkSurfaceCapabilitiesKHR now.</param>
    /// <param name="width">The width of the swapchain's images.</param>
    /// <param name="height">The height of the swapchain's images.</param>
    /// <returns>
    /// <see langword="true"/> for an out of date swapchain, and for a suboptimal one only when the surface's size is known and differs from
    /// the images'. A surface that stays suboptimal for any other reason, such as a rotated output, would otherwise be rebuilt every frame.
    /// </returns>
    public static bool NeedsRebuild(int result, ReadOnlySpan<byte> capabilities, int width, int height)
    {
        if (result == VkEnums.OutOfDate)
        {
            return true;
        }

        if (result != VkEnums.Suboptimal)
        {
            return false;
        }

        var current = ReadExtent(capabilities, CurrentExtentOffset);
        return current.Width != VkEnums.UndefinedExtent && (current.Width != (uint)width || current.Height != (uint)height);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        DestroySwapchain();
        NativeMethods.DestroySemaphore(_context.Device, _acquired);
        NativeMethods.DestroySurface(_context.Instance, _surface);
    }

    /// <inheritdoc/>
    public void Resize(int width, int height)
    {
        _width = width;
        _height = height;
        Rebuild();
    }

    /// <inheritdoc/>
    public void RecordCopy(VulkanCommandBuffer commandBuffer, VulkanFrameTarget frame)
    {
        _hasImage = false;
        if (_swapchain == 0 || !Acquire())
        {
            return;
        }

        _hasImage = true;
        var image = _images[_current];
        VulkanCommands.Barrier(commandBuffer, frame.Image.Handle, ReadTransitions.ToRead);
        VulkanCommands.Barrier(commandBuffer, image, ToCopyTarget);
        VulkanCommands.Blit(commandBuffer, frame.Image.Handle, image, new(frame.Width, frame.Height, _extentWidth, _extentHeight));
        VulkanCommands.Barrier(commandBuffer, image, ToPresent);
        VulkanCommands.Barrier(commandBuffer, frame.Image.Handle, ReadTransitions.ToDraw);
    }

    /// <inheritdoc/>
    public void Present()
    {
        if (!_hasImage)
        {
            return;
        }

        _hasImage = false;
        var swapchain = _swapchain;
        var index = _current;
        var finished = _finished[index];
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.PresentInfoType);
        writer.Pointer(0);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in finished)));
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in swapchain)));
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<uint>(in index)));
        writer.Pointer(0);
        var result = _context.Calls.QueuePresent(_context.GraphicsQueue, info);
        _ = _context.NoteResult(result);
        if (RebuildNeeded(result))
        {
            // The images no longer fit the surface. Until the new ones exist, frames are skipped.
            Rebuild();
        }
    }

    /// <summary>Reads the images of a swapchain.</summary>
    /// <param name="swapchain">The swapchain, or 0 when the driver refused to make one.</param>
    /// <returns>The number of images read.</returns>
    public uint ReadImages(ulong swapchain)
    {
        if (swapchain == 0)
        {
            return 0;
        }

        var count = (uint)MaxImages;
        _ = NativeMethods.GetSwapchainImages(_context.Device, swapchain, ref count, _images);
        return Math.Min(count, MaxImages);
    }

    /// <summary>Makes a swapchain again and asks it for an image.</summary>
    /// <param name="swapchain">The swapchain.</param>
    /// <returns>The VkResult, or out of date when no swapchain could be made.</returns>
    /// <remarks>Internal so the tests can reach Renew without a surface going out of date.</remarks>
    internal static int Renew(VulkanSwapchain swapchain)
    {
        swapchain.Rebuild();
        return AcquireWhenBuilt(swapchain._swapchain, swapchain, static built => built.AcquireImage());
    }

    /// <summary>Checks a condition, and only when it holds, a second one that would be invalid to check otherwise.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="first">The first condition.</param>
    /// <param name="state">What the second check needs.</param>
    /// <param name="second">The second check.</param>
    /// <returns>Whether both hold.</returns>
    /// <remarks>Internal so the tests can reach Both without a driver that fails.</remarks>
    internal static bool Both<TState>(bool first, TState state, Func<TState, bool> second) => first && second(state);

    /// <summary>Determines whether a capabilities query succeeded and the surface's images can be copied into.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR it filled.</param>
    /// <returns>Whether they can.</returns>
    /// <remarks>Internal so the tests can reach TakesCopies without a driver that fails.</remarks>
    internal static bool TakesCopies(int queried, ReadOnlySpan<byte> capabilities) => queried == VkConstants.Success && SupportsTransferDestination(capabilities);

    /// <summary>Works out a swapchain's settings from a capabilities query.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR it filled.</param>
    /// <param name="width">The width the window asked for.</param>
    /// <param name="height">The height the window asked for.</param>
    /// <returns>The settings, or <see langword="null"/> when the query failed or the surface cannot have a swapchain.</returns>
    /// <remarks>Internal so the tests can reach ChooseSettings without a driver that fails.</remarks>
    internal static SwapchainSettings? ChooseSettings(int queried, ReadOnlySpan<byte> capabilities, int width, int height) =>
        queried == VkConstants.Success ? ChooseSettings(capabilities, width, height) : null;

    /// <summary>Tells whether a swapchain has to be made again, taking a failed capabilities query as a reason to.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="result">The VkResult of presenting.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR the query filled.</param>
    /// <param name="images">The size of the swapchain's images.</param>
    /// <returns>Whether it has to.</returns>
    /// <remarks>Internal so the tests can reach NeedsRebuild without a driver that fails.</remarks>
    internal static bool NeedsRebuild(int queried, int result, ReadOnlySpan<byte> capabilities, SurfaceSize images) =>
        queried != VkConstants.Success || NeedsRebuild(result, capabilities, images.Width, images.Height);

    /// <summary>Determines whether a swapchain got images and every image got its semaphore.</summary>
    /// <param name="count">The number of images.</param>
    /// <param name="semaphores">The semaphores, zero where one could not be made.</param>
    /// <returns>Whether all were made.</returns>
    /// <remarks>Internal so the tests can reach AllMade without a driver that fails.</remarks>
    internal static bool AllMade(uint count, ReadOnlySpan<ulong> semaphores) => count != 0 && !semaphores[..(int)count].Contains(0UL);

    /// <summary>Tries a call once more when the swapchain is out of date.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="result">The VkResult of the first try.</param>
    /// <param name="state">What the retry needs.</param>
    /// <param name="retry">Makes the swapchain again and calls once more.</param>
    /// <returns>The result of the last try.</returns>
    /// <remarks>Internal so the tests can reach RetryWhenStale without a surface going out of date.</remarks>
    internal static int RetryWhenStale<TState>(int result, TState state, Func<TState, int> retry) => result == VkEnums.OutOfDate ? retry(state) : result;

    /// <summary>Calls on a swapchain only when one was made.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="swapchain">The swapchain, or zero.</param>
    /// <param name="state">What the call needs.</param>
    /// <param name="call">The call.</param>
    /// <returns>The call's result, or out of date when there is no swapchain.</returns>
    /// <remarks>Internal so the tests can reach AcquireWhenBuilt without a driver that fails.</remarks>
    internal static int AcquireWhenBuilt<TState>(ulong swapchain, TState state, Func<TState, int> call) => swapchain != 0 ? call(state) : VkEnums.OutOfDate;

    /// <summary>Keeps a complete swapchain, and destroys one that cannot show frames so that frames are skipped.</summary>
    /// <param name="complete">Whether it has images and each has its semaphore.</param>
    /// <returns>Whether it was kept.</returns>
    /// <remarks>Internal so the tests can reach Settle without a driver that fails.</remarks>
    internal bool Settle(bool complete)
    {
        if (complete)
        {
            return true;
        }

        DestroySwapchain();
        _imageCount = 0;
        return false;
    }

    /// <summary>Makes a surface for a Windows window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="instance">The module handle of the program that owns the window.</param>
    /// <param name="window">The window handle.</param>
    /// <returns>The surface, or 0 when the driver refused.</returns>
    /// <exception cref="EntryPointNotFoundException">The Vulkan loader is not the Windows one.</exception>
    /// <remarks>
    /// Only the Windows Vulkan loader has <c>vkCreateWin32Surface</c>, and the Windows CI runners have no Vulkan driver, so no test
    /// machine can run this. It holds only the native call: <see cref="WriteWindowSurfaceInfo"/> writes its create info and <see cref="FromSurface"/>
    /// does the rest, and both are tested.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    private static ulong CreateWin32Surface(VulkanContext context, nint instance, nint window)
    {
        Span<byte> info = stackalloc byte[StructSize];
        WriteWindowSurfaceInfo(info, VkEnums.Win32SurfaceCreateInfoType, instance, window);
        return VkResults.MadeOrNone(NativeMethods.CreateWin32Surface(context.Instance, info, out var surface), surface);
    }

    /// <summary>Reads the formats a surface offers and picks one.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns>The format and its colour space.</returns>
    private static SurfaceFormat ChooseSurfaceFormat(VulkanContext context, ulong surface)
    {
        var count = (uint)MaxFormats;
        Span<byte> formats = stackalloc byte[MaxFormats * SurfaceFormatSize];
        _ = NativeMethods.GetSurfaceFormats(context.PhysicalDevice, surface, ref count, formats);
        return ChooseSurfaceFormat(formats[..((int)Math.Min(count, MaxFormats) * SurfaceFormatSize)]);
    }

    /// <summary>Tells whether frames can be copied into the images of a surface: they can be the destination of a copy and of a blit in the format that will be chosen.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns><see langword="true"/> when they can.</returns>
    private static bool CanBlitTo(VulkanContext context, ulong surface)
    {
        Span<byte> capabilities = stackalloc byte[CapabilitiesSize];
        var queried = NativeMethods.GetSurfaceCapabilities(context.PhysicalDevice, surface, capabilities);
        return Both(TakesCopies(queried, capabilities), new SurfaceQuery(context, surface), static query => FormatTakesBlits(query.Context, query.Surface));
    }

    /// <summary>Determines whether the format chosen for a surface can be blitted into.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns>Whether it can.</returns>
    private static bool FormatTakesBlits(VulkanContext context, ulong surface)
    {
        Span<byte> properties = stackalloc byte[FormatPropertiesSize];
        NativeMethods.GetPhysicalDeviceFormatProperties(context.PhysicalDevice, ChooseSurfaceFormat(context, surface).Format, properties);
        return SupportsBlitDestination(properties);
    }

    /// <summary>Keeps a side between the smallest and largest a surface allows, letting the largest win when a driver reports them the wrong way round.</summary>
    /// <param name="side">The side the window asked for.</param>
    /// <param name="smallest">The smallest side the surface allows.</param>
    /// <param name="largest">The largest side the surface allows.</param>
    /// <returns>The side to use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Fit(uint side, uint smallest, uint largest) => Math.Min(Math.Max(side, smallest), largest);

    /// <summary>Reads a width and height from the capabilities.</summary>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR.</param>
    /// <param name="offset">The offset of the width, which the height follows.</param>
    /// <returns>The extent.</returns>
    private static SurfaceExtent ReadExtent(ReadOnlySpan<byte> capabilities, int offset) =>
        new(MemoryMarshal.Read<uint>(capabilities[offset..]), MemoryMarshal.Read<uint>(capabilities[(offset + ExtentSideSize)..]));

    /// <summary>Makes the swapchain again for the size the window asked for, and destroys the one it replaces.</summary>
    private void Rebuild()
    {
        _ = NativeMethods.DeviceWaitIdle(_context.Device);
        var old = _swapchain;
        _swapchain = 0;
        _imageCount = 0;
        _extentWidth = 0;
        _extentHeight = 0;
        _hasImage = false;
        DestroyFinished();
        if (_width > 0 && _height > 0)
        {
            Create(old);
        }

        if (old != 0)
        {
            NativeMethods.DestroySwapchain(_context.Device, old);
        }
    }

    /// <summary>Creates the swapchain and reads its images.</summary>
    /// <param name="old">The swapchain being replaced, or 0.</param>
    private void Create(ulong old)
    {
        Span<byte> capabilities = stackalloc byte[CapabilitiesSize];

        // A window that is gone, or a surface the driver has lost, has no swapchain until the platform layer makes a new one.
        var queried = NativeMethods.GetSurfaceCapabilities(_context.PhysicalDevice, _surface, capabilities);
        if (ChooseSettings(queried, capabilities, _width, _height) is not { } settings)
        {
            return;
        }

        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.SwapchainCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U64(_surface);
        writer.U32(settings.ImageCount);
        writer.U32(_format.Format);
        writer.U32(_format.ColorSpace);
        writer.U32(settings.Width);
        writer.U32(settings.Height);
        writer.U32(1);
        writer.U32(settings.Usage);
        writer.U32(0);
        writer.U32(0);
        writer.Pointer(0);
        writer.U32(settings.Transform);
        writer.U32(settings.CompositeAlpha);
        writer.U32(VkEnums.PresentModeFifo);
        writer.U32(1);
        writer.U64(old);
        _swapchain = VkResults.MadeOrNone(NativeMethods.CreateSwapchain(_context.Device, info, out var swapchain), swapchain);
        _imageCount = ReadImages(_swapchain);

        // A discarded swapchain leaves no handle, so the extent set below is never read.
        _ = Settle(AllMade(_imageCount, CreateFinished(_imageCount)));

        _extentWidth = (int)settings.Width;
        _extentHeight = (int)settings.Height;
    }

    /// <summary>Makes the semaphores that tell presenting a frame is in its image.</summary>
    /// <param name="count">The number of window images.</param>
    /// <returns>The semaphores, zero where one could not be made.</returns>
    private ReadOnlySpan<ulong> CreateFinished(uint count)
    {
        for (var i = 0; i < count; i++)
        {
            _finished[i] = CreateSemaphoreIf(_context, true);
        }

        return _finished;
    }

    /// <summary>Destroys the semaphores of the window images. The device is idle.</summary>
    private void DestroyFinished()
    {
        for (var i = 0; i < _finished.Length; i++)
        {
            if (_finished[i] == 0)
            {
                continue;
            }

            NativeMethods.DestroySemaphore(_context.Device, _finished[i]);
            _finished[i] = 0;
        }
    }

    /// <summary>Gets the next window image for the frame, making the swapchain again once when the surface says it is out of date.</summary>
    /// <returns><see langword="true"/> when an image is ready for this frame.</returns>
    private bool Acquire()
    {
        // A surface can go out of date with no change of the window's size, such as when the monitor or its mode changes.
        var result = RetryWhenStale(
            AcquireImage(),
            this,
            Renew);

        _ = _context.NoteResult(result);
        if (!IsImageReady(result))
        {
            return false;
        }

        _current = _acquiredIndex;
        return _current < _imageCount;
    }

    /// <summary>Asks the swapchain for its next image and keeps the image's index.</summary>
    /// <returns>The VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int AcquireImage() => _context.Calls.AcquireNextImage(new(_swapchain), VkEnums.FenceTimeout, new(_acquired), default, out _acquiredIndex);

    /// <summary>Tells whether the result of presenting means the swapchain must be made again, looking at the surface as it is now.</summary>
    /// <param name="result">The VkResult of presenting.</param>
    /// <returns><see langword="true"/> when the swapchain must be made again.</returns>
    private bool RebuildNeeded(int result)
    {
        Span<byte> capabilities = stackalloc byte[CapabilitiesSize];
        return (result is VkEnums.OutOfDate or VkEnums.Suboptimal)
            && NeedsRebuild(
                NativeMethods.GetSurfaceCapabilities(_context.PhysicalDevice, _surface, capabilities),
                result,
                capabilities,
                new(_extentWidth, _extentHeight));
    }

    /// <summary>Destroys the swapchain, if there is one.</summary>
    private void DestroySwapchain()
    {
        if (_swapchain == 0)
        {
            return;
        }

        _ = NativeMethods.DeviceWaitIdle(_context.Device);
        DestroyFinished();
        NativeMethods.DestroySwapchain(_context.Device, _swapchain);
        _swapchain = 0;
    }

    /// <summary>The format and colour space of a surface's images.</summary>
    /// <param name="Format">The VkFormat.</param>
    /// <param name="ColorSpace">The VkColorSpaceKHR.</param>
    [DebuggerDisplay("SurfaceFormat {Format}, colour space {ColorSpace}")]
    public readonly record struct SurfaceFormat(uint Format, uint ColorSpace);

    /// <summary>What a swapchain is made with.</summary>
    /// <param name="Width">The width of the images.</param>
    /// <param name="Height">The height of the images.</param>
    /// <param name="ImageCount">The number of images.</param>
    /// <param name="Transform">The pre-transform, which is the surface's current one.</param>
    /// <param name="CompositeAlpha">The composite alpha bit.</param>
    /// <param name="Usage">The image usage bits.</param>
    [DebuggerDisplay("SwapchainSettings {Width} x {Height}, {ImageCount} images")]
    public readonly record struct SwapchainSettings(uint Width, uint Height, uint ImageCount, uint Transform, uint CompositeAlpha, uint Usage);

    /// <summary>A width and height read from the capabilities.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    private readonly record struct SurfaceExtent(uint Width, uint Height);

    /// <summary>A surface to ask about.</summary>
    /// <param name="Context">The Vulkan context.</param>
    /// <param name="Surface">The surface.</param>
    private readonly record struct SurfaceQuery(VulkanContext Context, ulong Surface);
}
