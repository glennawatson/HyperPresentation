// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// The images of a window that the GPU presents. Each frame is drawn into the backend's own frame image and then copied into the next
/// window image on the GPU, so drawing is the same whether or not a window is attached.
/// </summary>
[DebuggerDisplay("VulkanSwapchain: {_width} x {_height}, {_imageCount} images")]
internal sealed unsafe class VulkanSwapchain : IVulkanFrameOutput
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

    /// <summary>The offset of the largest image count in the capabilities.</summary>
    private const int MaxImageCountOffset = 4;

    /// <summary>The offset of the current transform in the capabilities.</summary>
    private const int CurrentTransformOffset = 40;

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

    /// <summary>The fence signalled when a window image is ready to draw into.</summary>
    private readonly ulong _acquired;

    /// <summary>The window images.</summary>
    private readonly ulong[] _images = new ulong[MaxImages];

    /// <summary>The format of the window images.</summary>
    private readonly uint _format;

    /// <summary>The swapchain handle, or 0 while the window has no size.</summary>
    private ulong _swapchain;

    /// <summary>The number of window images.</summary>
    private uint _imageCount;

    /// <summary>The index of the window image this frame goes to.</summary>
    private uint _current;

    /// <summary>The width of the window images.</summary>
    private int _width;

    /// <summary>The height of the window images.</summary>
    private int _height;

    /// <summary>Whether a window image was acquired for the frame being recorded.</summary>
    private bool _hasImage;

    /// <summary>Initializes a new instance of the <see cref="VulkanSwapchain"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The window surface, which the swapchain owns from here on.</param>
    /// <param name="acquired">The fence signalled when a window image is ready.</param>
    private VulkanSwapchain(VulkanContext context, ulong surface, ulong acquired)
    {
        _context = context;
        _surface = surface;
        _acquired = acquired;
        _format = ChooseFormat(context, surface);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        DestroySwapchain();
        NativeMethods.DestroyFence(_context.Device, _acquired, null);
        NativeMethods.DestroySurface(_context.Instance, _surface, null);
    }

    /// <inheritdoc/>
    public void Resize(int width, int height)
    {
        _ = NativeMethods.DeviceWaitIdle(_context.Device);
        var old = _swapchain;
        _swapchain = 0;
        _imageCount = 0;
        _width = width;
        _height = height;
        if (width > 0 && height > 0)
        {
            Create(old);
        }

        if (old != 0)
        {
            NativeMethods.DestroySwapchain(_context.Device, old, null);
        }
    }

    /// <inheritdoc/>
    public void RecordCopy(ulong commandBuffer, VulkanFrameTarget frame)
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
        VulkanCommands.Blit(commandBuffer, frame.Image.Handle, image, new(frame.Width, frame.Height, _width, _height));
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
        byte* info = stackalloc byte[StructSize];
        var writer = new VkWriter(new(info, StructSize));
        writer.U32(VkEnums.PresentInfoType);
        writer.U64(0);
        writer.U32(0);
        writer.U64(0);
        writer.U32(1);
        writer.U64((ulong)&swapchain);
        writer.U64((ulong)&index);
        writer.U64(0);
        var result = NativeMethods.QueuePresent(_context.Queue, info);
        if (result is VkEnums.OutOfDate or VkEnums.Suboptimal)
        {
            // The window changed size since the images were made. The platform layer's resize makes them again, and until then frames are skipped.
            Resize(_width, _height);
        }
    }

    /// <summary>Makes a swapchain for an X11 window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="display">The Xlib display pointer.</param>
    /// <param name="window">The X11 window id.</param>
    /// <returns>The swapchain, or <see langword="null"/> when the GPU cannot present to the window.</returns>
    internal static VulkanSwapchain? TryCreateForXlib(VulkanContext context, nint display, nuint window) =>
        context.CanPresent ? FromSurface(context, CreateXlibSurface(context, display, window)) : null;

    /// <summary>Makes a swapchain for a Windows window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="instance">The module handle of the program that owns the window.</param>
    /// <param name="window">The window handle.</param>
    /// <returns>The swapchain, or <see langword="null"/> when the GPU cannot present to the window.</returns>
    /// <exception cref="EntryPointNotFoundException">The Vulkan loader is not the Windows one.</exception>
    internal static VulkanSwapchain? TryCreateForWin32(VulkanContext context, nint instance, nint window) =>
        context.CanPresent ? FromSurface(context, CreateWin32Surface(context, instance, window)) : null;

    /// <summary>Makes a surface for an X11 window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="display">The Xlib display pointer.</param>
    /// <param name="window">The X11 window id.</param>
    /// <returns>The surface, or 0 when the driver refused.</returns>
    internal static ulong CreateXlibSurface(VulkanContext context, nint display, nuint window)
    {
        byte* info = stackalloc byte[StructSize];
        WriteWindowSurfaceInfo(new(info, StructSize), VkEnums.XlibSurfaceCreateInfoType, (ulong)display, window);
        ulong surface;
        return VkResults.MadeOrNone(NativeMethods.CreateXlibSurface(context.Instance, info, null, &surface), surface);
    }

    /// <summary>
    /// Writes the create info of a window surface. Xlib and Win32 share its layout: the structure type, no next structure, no flags,
    /// then the handle of the connection or program that owns the window, and the window.
    /// </summary>
    /// <param name="info">The buffer to write into.</param>
    /// <param name="type">The structure type.</param>
    /// <param name="owner">The Xlib display or the Win32 module handle.</param>
    /// <param name="window">The window.</param>
    internal static void WriteWindowSurfaceInfo(Span<byte> info, uint type, ulong owner, ulong window)
    {
        var writer = new VkWriter(info);
        writer.U32(type);
        writer.U64(0);
        writer.U32(0);
        writer.U64(owner);
        writer.U64(window);
    }

    /// <summary>Makes a swapchain on a surface, or lets the surface go when the GPU cannot present to it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface, which the swapchain owns from here on, or 0 when the driver refused to make one.</param>
    /// <returns>The swapchain, or <see langword="null"/> when there is no surface or the GPU cannot present to it.</returns>
    internal static VulkanSwapchain? FromSurface(VulkanContext context, ulong surface)
    {
        if (surface == 0)
        {
            return null;
        }

        uint supported;
        var asked = NativeMethods.GetSurfaceSupport(context.PhysicalDevice, context.QueueFamily, surface, &supported);
        return Finish(context, surface, CreateFenceIf(context, IsSupported(asked, supported)));
    }

    /// <summary>Makes the swapchain once its fence exists, or lets the surface go.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface, which the swapchain owns from here on.</param>
    /// <param name="fence">The fence signalled when a window image is ready, or 0 when there is none.</param>
    /// <returns>The swapchain, or <see langword="null"/> when there is no fence.</returns>
    internal static VulkanSwapchain? Finish(VulkanContext context, ulong surface, ulong fence)
    {
        if (fence == 0)
        {
            NativeMethods.DestroySurface(context.Instance, surface, null);
            return null;
        }

        return new(context, surface, fence);
    }

    /// <summary>Makes an unsignalled fence when one is wanted.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="wanted">Whether to make the fence.</param>
    /// <returns>The fence, or 0 when none was wanted or the driver refused.</returns>
    internal static ulong CreateFenceIf(VulkanContext context, bool wanted)
    {
        if (!wanted)
        {
            return 0;
        }

        byte* info = stackalloc byte[StructSize];
        var writer = new VkWriter(new(info, StructSize));
        writer.U32(VkEnums.FenceCreateInfoType);
        writer.U64(0);
        writer.U32(0);
        ulong handle;
        return VkResults.MadeOrNone(NativeMethods.CreateFence(context.Device, info, null, &handle), handle);
    }

    /// <summary>Tells whether the queue can present to a surface.</summary>
    /// <param name="asked">The VkResult of the question.</param>
    /// <param name="supported">The answer, non-zero for yes.</param>
    /// <returns><see langword="true"/> when the question was answered yes.</returns>
    internal static bool IsSupported(int asked, uint supported) => asked == VkConstants.Success && supported != 0;

    /// <summary>Tells whether a window image was handed out.</summary>
    /// <param name="acquired">The VkResult of the request.</param>
    /// <returns><see langword="true"/> when there is an image, including one that no longer matches the window exactly.</returns>
    internal static bool IsImageReady(int acquired) => acquired is VkConstants.Success or VkEnums.Suboptimal;

    /// <summary>Picks the format of the window images: BGRA when the surface has it, otherwise its first format, which the copy converts to.</summary>
    /// <param name="formats">The surface's VkSurfaceFormatKHR list.</param>
    /// <returns>The format, or BGRA when the driver listed nothing.</returns>
    internal static uint ChooseFormat(ReadOnlySpan<byte> formats)
    {
        for (var at = 0; at + SurfaceFormatSize <= formats.Length; at += SurfaceFormatSize)
        {
            if (MemoryMarshal.Read<uint>(formats[at..]) == VkEnums.FormatB8G8R8A8Unorm)
            {
                return VkEnums.FormatB8G8R8A8Unorm;
            }
        }

        return formats.Length < SurfaceFormatSize ? VkEnums.FormatB8G8R8A8Unorm : MemoryMarshal.Read<uint>(formats);
    }

    /// <summary>Picks the number of window images: at least two, as many as the surface needs, and no more than it allows.</summary>
    /// <param name="least">The fewest images the surface needs.</param>
    /// <param name="most">The most images the surface allows, or 0 for no limit.</param>
    /// <returns>The number of images to ask for.</returns>
    internal static uint ImageCount(uint least, uint most)
    {
        var wanted = Math.Max(WantedImages, least);
        return most == 0 ? wanted : Math.Min(wanted, most);
    }

    /// <summary>Reads the images of a swapchain.</summary>
    /// <param name="swapchain">The swapchain, or 0 when the driver refused to make one.</param>
    /// <returns>The number of images read.</returns>
    internal uint ReadImages(ulong swapchain)
    {
        if (swapchain == 0)
        {
            return 0;
        }

        uint count = MaxImages;
        fixed (ulong* images = _images.AsSpan())
        {
            _ = NativeMethods.GetSwapchainImages(_context.Device, swapchain, &count, images);
        }

        return Math.Min(count, MaxImages);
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
        byte* info = stackalloc byte[StructSize];
        WriteWindowSurfaceInfo(new(info, StructSize), VkEnums.Win32SurfaceCreateInfoType, (ulong)instance, (ulong)window);
        ulong surface;
        return VkResults.MadeOrNone(NativeMethods.CreateWin32Surface(context.Instance, info, null, &surface), surface);
    }

    /// <summary>Reads the formats a surface offers and picks one.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns>The format.</returns>
    private static uint ChooseFormat(VulkanContext context, ulong surface)
    {
        uint count = MaxFormats;
        byte* formats = stackalloc byte[MaxFormats * SurfaceFormatSize];
        _ = NativeMethods.GetSurfaceFormats(context.PhysicalDevice, surface, &count, formats);
        return ChooseFormat(new(formats, (int)Math.Min(count, MaxFormats) * SurfaceFormatSize));
    }

    /// <summary>Creates the swapchain and reads its images.</summary>
    /// <param name="old">The swapchain being replaced, or 0.</param>
    private void Create(ulong old)
    {
        byte* capabilities = stackalloc byte[CapabilitiesSize];

        // A window that is gone, or a surface the driver has lost, has no swapchain until the platform layer makes a new one.
        if (NativeMethods.GetSurfaceCapabilities(_context.PhysicalDevice, _surface, capabilities) != VkConstants.Success)
        {
            return;
        }

        byte* info = stackalloc byte[StructSize];
        var writer = new VkWriter(new(info, StructSize));
        writer.U32(VkEnums.SwapchainCreateInfoType);
        writer.U64(0);
        writer.U32(0);
        writer.U64(_surface);
        writer.U32(ImageCount(*(uint*)capabilities, *(uint*)(capabilities + MaxImageCountOffset)));
        writer.U32(_format);
        writer.U32(0);
        writer.U32((uint)_width);
        writer.U32((uint)_height);
        writer.U32(1);
        writer.U32(VkEnums.ImageUsageTransferDestination | VkEnums.ImageUsageColorAttachment);
        writer.U32(0);
        writer.U32(0);
        writer.U64(0);
        writer.U32(*(uint*)(capabilities + CurrentTransformOffset));
        writer.U32(VkEnums.CompositeAlphaOpaque);
        writer.U32(VkEnums.PresentModeFifo);
        writer.U32(1);
        writer.U64(old);
        ulong swapchain;
        _swapchain = VkResults.MadeOrNone(NativeMethods.CreateSwapchain(_context.Device, info, null, &swapchain), swapchain);
        _imageCount = ReadImages(_swapchain);
    }

    /// <summary>Waits for the next window image.</summary>
    /// <returns><see langword="true"/> when an image is ready for this frame.</returns>
    private bool Acquire()
    {
        uint index;
        var fence = _acquired;
        if (!IsImageReady(NativeMethods.AcquireNextImage(_context.Device, _swapchain, VkEnums.FenceTimeout, 0, fence, &index)))
        {
            return false;
        }

        _ = NativeMethods.WaitForFences(_context.Device, 1, &fence, 1, VkEnums.FenceTimeout);
        _ = NativeMethods.ResetFences(_context.Device, 1, &fence);
        _current = index;
        return index < _imageCount;
    }

    /// <summary>Destroys the swapchain, if there is one.</summary>
    private void DestroySwapchain()
    {
        if (_swapchain == 0)
        {
            return;
        }

        _ = NativeMethods.DeviceWaitIdle(_context.Device);
        NativeMethods.DestroySwapchain(_context.Device, _swapchain, null);
        _swapchain = 0;
    }
}
