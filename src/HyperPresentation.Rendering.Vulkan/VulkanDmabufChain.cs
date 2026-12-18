// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// A few GPU images shared with the window system as dmabufs. Each finished frame is copied into one the window system is not using, on
/// the GPU, and the window then shows that image. No pixel passes through the CPU.
/// </summary>
/// <param name="gpu">The Vulkan context, which the chain uses and does not own.</param>
/// <param name="window">The window that shows the images.</param>
/// <param name="calls">The GPU calls that create and share the images.</param>
[DebuggerDisplay("VulkanDmabufChain: {_width}x{_height}, usable {_usable}")]
public sealed class VulkanDmabufChain(VulkanContext gpu, IDmabufWindow window, IDmabufCalls calls) : IVulkanFrameOutput
{
    /// <summary>The images in the chain: one on screen, one waiting and one to draw into.</summary>
    private const int ImageCount = 3;

    /// <summary>A size that holds any structure built here.</summary>
    private const int InfoSize = 96;

    /// <summary>The size of the small structures chained to a request.</summary>
    private const int ChainedSize = 32;

    /// <summary>The size of a VkSubresourceLayout.</summary>
    private const int LayoutSize = 40;

    /// <summary>The offset of the row pitch in a VkSubresourceLayout.</summary>
    private const int RowPitchOffset = 16;

    /// <summary>The size of VkImageFormatProperties2 and the structure chained to it.</summary>
    private const int FormatPropertiesSize = 64;

    /// <summary>The offset of the external memory features in VkExternalImageFormatProperties.</summary>
    private const int ExternalFeaturesOffset = 16;

    /// <summary>The image type 2D.</summary>
    private const uint Type2D = 1;

    /// <summary>The tiling whose lines are laid out one after another, which any consumer of the dmabuf can read.</summary>
    private const uint TilingLinear = 1;

    /// <summary>The tiling whose layout a DRM format modifier names.</summary>
    private const uint TilingDrmFormatModifier = 1_000_158_000;

    /// <summary>The DRM format modifier of lines laid out one after another.</summary>
    private const ulong LinearModifier = 0;

    /// <summary>The structure type of VkPhysicalDeviceImageDrmFormatModifierInfoEXT.</summary>
    private const uint ImageDrmFormatModifierInfoType = 1_000_158_002;

    /// <summary>The structure type of VkImageDrmFormatModifierListCreateInfoEXT.</summary>
    private const uint ImageDrmFormatModifierListType = 1_000_158_003;

    /// <summary>The image aspect that names the first memory plane of an image laid out by a DRM format modifier.</summary>
    private const uint AspectMemoryPlane0 = 0x80;

    /// <summary>The structure type of VkExternalMemoryImageCreateInfo.</summary>
    private const uint ExternalMemoryImageType = 1_000_072_001;

    /// <summary>The structure type of VkExportMemoryAllocateInfo.</summary>
    private const uint ExportMemoryAllocateType = 1_000_072_002;

    /// <summary>The structure type of VkMemoryDedicatedAllocateInfo.</summary>
    private const uint MemoryDedicatedAllocateType = 1_000_127_001;

    /// <summary>The structure type of VkPhysicalDeviceImageFormatInfo2.</summary>
    private const uint ImageFormatInfoType = 1_000_059_004;

    /// <summary>The structure type of VkImageFormatProperties2.</summary>
    private const uint ImageFormatPropertiesType = 1_000_059_003;

    /// <summary>The structure type of VkPhysicalDeviceExternalImageFormatInfo.</summary>
    private const uint ExternalImageFormatInfoType = 1_000_071_000;

    /// <summary>The structure type of VkExternalImageFormatProperties.</summary>
    private const uint ExternalImageFormatPropertiesType = 1_000_071_001;

    /// <summary>The structure type of VkMemoryGetFdInfoKHR.</summary>
    private const uint MemoryGetFdType = 1_000_074_002;

    /// <summary>The external memory handle type of a dmabuf.</summary>
    private const uint DmabufHandle = 0x200;

    /// <summary>The external memory feature bit that says memory of the type can be exported.</summary>
    private const uint FeatureExportable = 2;

    /// <summary>The image transition of a shared image before the frame is copied into it. Its old contents are not kept.</summary>
    private static readonly ImageTransition ToCopyTarget = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutTransferDestination,
        0,
        VkEnums.AccessTransferWrite,
        VkEnums.StageTopOfPipe,
        VkEnums.StageTransfer);

    /// <summary>The window that shows the images.</summary>
    private readonly IDmabufWindow _window = window;

    /// <summary>The GPU calls that create and share the images.</summary>
    private readonly IDmabufCalls _calls = calls;

    /// <summary>The image handles, 0 where none is made.</summary>
    private readonly ulong[] _images = new ulong[ImageCount];

    /// <summary>The memory handles of the images.</summary>
    private readonly ulong[] _memories = new ulong[ImageCount];

    /// <summary>The width of the images.</summary>
    private int _width;

    /// <summary>The height of the images.</summary>
    private int _height;

    /// <summary>Whether the images exist and the window system accepted them.</summary>
    private bool _usable;

    /// <summary>The image the current frame was copied into, or -1 when the frame was skipped.</summary>
    private int _current = -1;

    /// <inheritdoc/>
    public VulkanSubmitSync Sync => default;

    /// <summary>Gets a value indicating whether the images exist and the window system accepted them.</summary>
    public bool IsUsable => _usable;

    /// <summary>Makes a chain when the GPU can share images as dmabufs.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="window">The window that shows the images.</param>
    /// <param name="canExport">Whether the GPU has the extensions that share memory as dmabufs.</param>
    /// <returns>The chain, with no images yet, or <see langword="null"/> when the GPU cannot share images.</returns>
    public static VulkanDmabufChain? TryCreate(VulkanContext context, IDmabufWindow window, bool canExport) =>
        canExport ? WithGetMemoryFd(context, window, VulkanMemoryFdFunction.Find(context)) : null;

    /// <summary>Makes a chain once the device's vkGetMemoryFdKHR is known.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="window">The window that shows the images.</param>
    /// <param name="getMemoryFd">The device's vkGetMemoryFdKHR, which is not available when the driver does not have it.</param>
    /// <returns>The chain, or <see langword="null"/> when there is no vkGetMemoryFdKHR.</returns>
    public static VulkanDmabufChain? WithGetMemoryFd(VulkanContext context, IDmabufWindow window, VulkanMemoryFdFunction getMemoryFd) =>
        getMemoryFd.IsAvailable ? new(context, window, new DmabufCalls(getMemoryFd)) : null;

    /// <summary>Closes the descriptors of images the window never took.</summary>
    /// <param name="frames">The images.</param>
    public static void CloseAll(ReadOnlySpan<DmabufFrame> frames)
    {
        foreach (var frame in frames)
        {
            using var owned = new Microsoft.Win32.SafeHandles.SafeFileHandle(frame.Descriptor, true);
        }
    }

    /// <summary>
    /// Makes one small shared image and frees it again, to learn whether the GPU really shares images. A driver can list the
    /// extensions and still fail, as llvmpipe does on a system with no render node.
    /// </summary>
    /// <param name="context">The Vulkan context, whose GPU has the extensions.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Shares(VulkanContext context) =>
        SharesThrough(context, VulkanMemoryFdFunction.Find(context));

    /// <summary>Makes one small shared image through the given calls and frees it again.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The GPU calls that create and share the image.</param>
    /// <returns><see langword="true"/> when the GPU says images can be exported, and one was made and shared.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Shares(VulkanContext context, IDmabufCalls calls) => Shares(CanExportImages(context), context, calls);

    /// <summary>Asks the driver whether a linear image can be exported as a dmabuf, which the specification requires before such an image is made.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <returns><see langword="true"/> when Vulkan 1.1 is in use, which has the query, and the driver says the image can be exported.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool CanExportImages(VulkanContext context) =>
        CanExportImages(context.PhysicalDevice, context.ApiVersion, context.UsesDrmFormatModifier);

    /// <summary>Tells whether the driver's answer to the external image format query allows export.</summary>
    /// <param name="result">The VkResult of the query.</param>
    /// <param name="externalProperties">The VkExternalImageFormatProperties the query filled in.</param>
    /// <returns><see langword="true"/> when the query worked and its features include export.</returns>
    public static bool Exportable(int result, ReadOnlySpan<byte> externalProperties) =>
        result == VkConstants.Success && (MemoryMarshal.Read<uint>(externalProperties[ExternalFeaturesOffset..]) & FeatureExportable) != 0;

    /// <summary>Gives the barrier that hands a shared image to the window system's own queue once the frame is in it.</summary>
    /// <param name="queueFamily">The queue family that wrote the image.</param>
    /// <param name="foreignQueue">Whether the device has the extension for a foreign queue. When it does not, the image goes to the external queue family, which every shared image supports.</param>
    /// <returns>The transition, a queue family release.</returns>
    public static ImageTransition ReleaseToWindowSystem(uint queueFamily, bool foreignQueue) => new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutTransferDestination,
        VkEnums.AccessTransferWrite,
        0,
        VkEnums.StageTransfer,
        VkEnums.StageBottomOfPipe,
        queueFamily,
        foreignQueue ? VkEnums.QueueFamilyForeign : VkEnums.QueueFamilyExternal);

    /// <summary>Learns whether a GPU that offers the sharing extensions really shares images.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="offered">Whether the GPU lists the extensions.</param>
    /// <returns><see langword="true"/> when it lists them and a trial image was shared.</returns>
    public static bool SharesWhenOffered(VulkanContext context, bool offered) => offered && Shares(context);

    /// <summary>Makes one small shared image through the device's function that exports memory, when it has one.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="getMemoryFd">The device's <c>vkGetMemoryFdKHR</c>, which is not available when the device does not have it.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    public static bool SharesThrough(VulkanContext context, VulkanMemoryFdFunction getMemoryFd) =>
        getMemoryFd.IsAvailable && Shares(context, new DmabufCalls(getMemoryFd));

    /// <inheritdoc/>
    public void Dispose()
    {
        _ = NativeMethods.DeviceWaitIdle(gpu.Device);
        Release();
    }

    /// <inheritdoc/>
    public void Resize(int width, int height)
    {
        _ = NativeMethods.DeviceWaitIdle(gpu.Device);
        Release();
        _width = width;
        _height = height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        Span<DmabufFrame> frames = stackalloc DmabufFrame[ImageCount];
        for (var i = 0; i < ImageCount; i++)
        {
            if (TryCreate(new(gpu, _calls, width, height), ref _images[i], ref _memories[i], out frames[i]))
            {
                continue;
            }

            // The descriptors made so far have no other owner.
            CloseAll(frames[..i]);
            Release();
            return;
        }

        _usable = _window.SetFrames(frames);
    }

    /// <inheritdoc/>
    public void RecordCopy(VulkanCommandBuffer commandBuffer, VulkanFrameTarget frame)
    {
        _current = -1;
        if (!_usable || frame.Width != _width || frame.Height != _height)
        {
            return;
        }

        var index = _window.TakeFreeFrame();
        if ((uint)index >= ImageCount)
        {
            return;
        }

        _current = index;
        VulkanCommands.Barrier(commandBuffer, frame.Image.Handle, ReadTransitions.ToRead);
        VulkanCommands.Barrier(commandBuffer, _images[index], ToCopyTarget);
        VulkanCommands.CopyImage(commandBuffer, frame.Image.Handle, _images[index], _width, _height);
        VulkanCommands.Barrier(commandBuffer, _images[index], ReleaseToWindowSystem(gpu.QueueFamily, gpu.HasForeignQueue));
        VulkanCommands.Barrier(commandBuffer, frame.Image.Handle, ReadTransitions.ToDraw);
    }

    /// <inheritdoc/>
    public void Present()
    {
        if (_current < 0)
        {
            return;
        }

        var index = _current;
        _current = -1;
        _window.ShowFrame(index);
    }

    /// <summary>Makes a trial image only when the GPU says images can be exported.</summary>
    /// <param name="exportable">Whether it says so.</param>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The device calls that make and share the image.</param>
    /// <returns><see langword="true"/> when both hold.</returns>
    /// <remarks>Internal so the tests can reach Shares on a GPU that cannot export.</remarks>
    internal static bool Shares(bool exportable, VulkanContext context, IDmabufCalls calls) => exportable && TrialShare(context, calls);

    /// <summary>Makes, exports and frees one image, to learn whether sharing works.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The device calls that make and share the image.</param>
    /// <returns><see langword="true"/> when every step succeeded.</returns>
    internal static bool TrialShare(VulkanContext context, IDmabufCalls calls)
    {
        ulong image = 0;
        ulong memory = 0;
        var shared = TryCreate(new(context, calls, 1, 1), ref image, ref memory, out var frame);
        if (shared)
        {
            CloseAll([frame]);
        }

        Free(context, ref image, ref memory);
        return shared;
    }

    /// <summary>Asks a GPU whether a linear image can be exported as a dmabuf.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="apiVersion">The Vulkan version in use.</param>
    /// <returns><see langword="true"/> when the version has the query and the driver says yes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool CanExportImages(nint physicalDevice, uint apiVersion) => CanExportImages(physicalDevice, apiVersion, drmFormatModifier: false);

    /// <summary>Asks a GPU whether a linear image can be exported as a dmabuf.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="apiVersion">The Vulkan version in use.</param>
    /// <param name="drmFormatModifier">Whether the image is made linear through a DRM format modifier, which more drivers can export than linear tiling.</param>
    /// <returns><see langword="true"/> when the version has the query and the driver says yes.</returns>
    /// <remarks>Internal: it takes a raw native pointer.</remarks>
    internal static bool CanExportImages(nint physicalDevice, uint apiVersion, bool drmFormatModifier)
    {
        if (apiVersion < VkConstants.ApiVersion11)
        {
            return false;
        }

        // A query for a modifier tiling has to say which modifier.
        Span<byte> modifier = stackalloc byte[InfoSize];
        var modifierWriter = new VkWriter(modifier);
        modifierWriter.U32(ImageDrmFormatModifierInfoType);
        modifierWriter.Pointer(0);
        modifierWriter.U64(LinearModifier);
        modifierWriter.U32(0);
        modifierWriter.U32(0);
        modifierWriter.Pointer(0);

        Span<byte> external = stackalloc byte[ChainedSize];
        var externalWriter = new VkWriter(external);
        externalWriter.U32(ExternalImageFormatInfoType);
        externalWriter.Pointer(ModifierChain(drmFormatModifier, modifier));
        externalWriter.U32(DmabufHandle);

        Span<byte> info = stackalloc byte[InfoSize];
        var infoWriter = new VkWriter(info);
        infoWriter.U32(ImageFormatInfoType);
        infoWriter.Pointer(VkWriter.AddressOf(external));
        infoWriter.U32(VkEnums.FormatB8G8R8A8Unorm);
        infoWriter.U32(Type2D);
        infoWriter.U32(Tiling(drmFormatModifier));
        infoWriter.U32(VkEnums.ImageUsageTransferDestination);
        infoWriter.U32(0);

        Span<byte> externalProperties = stackalloc byte[ChainedSize];
        var externalPropertiesWriter = new VkWriter(externalProperties);
        externalPropertiesWriter.U32(ExternalImageFormatPropertiesType);

        Span<byte> properties = stackalloc byte[FormatPropertiesSize];
        var propertiesWriter = new VkWriter(properties);
        propertiesWriter.U32(ImageFormatPropertiesType);
        propertiesWriter.Pointer(VkWriter.AddressOf(externalProperties));
        return Exportable(NativeMethods.GetPhysicalDeviceImageFormatProperties2(physicalDevice, info, properties), externalProperties);
    }

    /// <summary>Gives the address of the list of modifiers an image may use, or none when the image is not laid out by a modifier.</summary>
    /// <param name="drmFormatModifier">Whether the image is laid out by a DRM format modifier.</param>
    /// <param name="modifiers">The list's structure.</param>
    /// <returns>The address of the list, or 0.</returns>
    /// <remarks>Internal: it returns a raw native pointer.</remarks>
    internal static nint ModifierChain(bool drmFormatModifier, ReadOnlySpan<byte> modifiers) => drmFormatModifier ? VkWriter.AddressOf(modifiers) : 0;

    /// <summary>Gives the tiling of a shared image.</summary>
    /// <param name="drmFormatModifier">Whether the image is laid out by a DRM format modifier.</param>
    /// <returns>The VkImageTiling.</returns>
    /// <remarks>Internal: it is a Vulkan constant that outside code has no use for.</remarks>
    internal static uint Tiling(bool drmFormatModifier) => drmFormatModifier ? TilingDrmFormatModifier : TilingLinear;

    /// <summary>Gives the aspect whose layout is read to tell where the pixels of an exported image start.</summary>
    /// <param name="drmFormatModifier">Whether the image is laid out by a DRM format modifier.</param>
    /// <returns>The VkImageAspectFlagBits.</returns>
    /// <remarks>Internal: it is a Vulkan constant that outside code has no use for.</remarks>
    internal static uint ExportedAspect(bool drmFormatModifier) => drmFormatModifier ? AspectMemoryPlane0 : VkEnums.AspectColor;

    /// <summary>Makes one shared image and its dmabuf.</summary>
    /// <param name="request">The GPU, the calls and the size.</param>
    /// <param name="image">Receives the image, which the caller frees even when this fails.</param>
    /// <param name="memory">Receives the image's memory, which the caller frees even when this fails.</param>
    /// <param name="frame">Receives what the window system needs to read the image.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    private static bool TryCreate(in DmabufRequest request, ref ulong image, ref ulong memory, out DmabufFrame frame)
    {
        frame = default;
        var drmFormatModifier = request.Context.UsesDrmFormatModifier;
        var linear = LinearModifier;
        Span<byte> modifiers = stackalloc byte[ChainedSize];
        var list = new VkWriter(modifiers);
        list.U32(ImageDrmFormatModifierListType);
        list.Pointer(0);
        list.U32(1);
        list.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in linear)));

        Span<byte> external = stackalloc byte[ChainedSize];
        var chained = new VkWriter(external);
        chained.U32(ExternalMemoryImageType);
        chained.Pointer(ModifierChain(drmFormatModifier, modifiers));
        chained.U32(DmabufHandle);

        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.ImageCreateInfoType);
        create.Pointer(VkWriter.AddressOf(external));
        create.U32(0);
        create.U32(Type2D);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);
        create.U32((uint)request.Width);
        create.U32((uint)request.Height);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(Tiling(drmFormatModifier));
        create.U32(VkEnums.ImageUsageTransferDestination);
        create.U32(0);
        create.U32(0);
        create.Pointer(0);
        create.U32(VkEnums.LayoutUndefined);
        if (request.Calls.CreateImage(request.Context.LogicalDevice, info, out var made) != VkConstants.Success)
        {
            return false;
        }

        image = made.Value;
        return TryShare(request, image, ref memory, out frame);
    }

    /// <summary>Backs an image with memory that can be shared and gets its dmabuf.</summary>
    /// <param name="request">The GPU, the calls and the size.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">Receives the image's memory, which the caller frees even when this fails.</param>
    /// <param name="frame">Receives what the window system needs to read the image.</param>
    /// <returns><see langword="true"/> when the memory was made and shared.</returns>
    private static bool TryShare(in DmabufRequest request, ulong image, ref ulong memory, out DmabufFrame frame)
    {
        frame = default;
        var device = request.Context.Device;
        Span<byte> export = stackalloc byte[ChainedSize];
        var chained = new VkWriter(export);
        chained.U32(ExportMemoryAllocateType);
        chained.Pointer(0);
        chained.U32(DmabufHandle);

        // A dmabuf export can need memory of its own for the image. Giving every image its own is always allowed and never costs more,
        // because each one is a full frame.
        Span<byte> dedicated = stackalloc byte[ChainedSize];
        var dedicatedWriter = new VkWriter(dedicated);
        dedicatedWriter.U32(MemoryDedicatedAllocateType);
        dedicatedWriter.Pointer(VkWriter.AddressOf(export));
        dedicatedWriter.U64(image);
        dedicatedWriter.U64(0);

        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetImageMemoryRequirements(device, image, requirements);
        try
        {
            memory = request.Calls.Allocate(request.Context, requirements, VkWriter.AddressOf(dedicated)).Value;
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        if (request.Calls.BindImageMemory(request.Context.LogicalDevice, new(image), new(memory)) != VkConstants.Success)
        {
            return false;
        }

        Span<byte> get = stackalloc byte[InfoSize];
        var writer = new VkWriter(get);
        writer.U32(MemoryGetFdType);
        writer.Pointer(0);
        writer.U64(memory);
        writer.U32(DmabufHandle);
        if (request.Calls.GetMemoryFd(request.Context.LogicalDevice, get, out var descriptor) != VkConstants.Success)
        {
            return false;
        }

        // A linear image has one plane; the driver says where its first line starts and how far apart its lines are.
        Span<byte> subresource = stackalloc byte[ChainedSize];
        var which = new VkWriter(subresource);
        which.U32(ExportedAspect(request.Context.UsesDrmFormatModifier));
        Span<byte> layout = stackalloc byte[LayoutSize];
        NativeMethods.GetImageSubresourceLayout(device, image, subresource, layout);
        frame = new(descriptor, request.Width, request.Height, (int)MemoryMarshal.Read<ulong>(layout[RowPitchOffset..]), (int)MemoryMarshal.Read<ulong>(layout));
        return true;
    }

    /// <summary>Destroys an image and frees its memory, each where it was made.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="image">The image, or 0; set to 0.</param>
    /// <param name="memory">The memory, or 0; set to 0.</param>
    private static void Free(VulkanContext context, ref ulong image, ref ulong memory)
    {
        if (image != 0)
        {
            NativeMethods.DestroyImage(context.Device, image);
            image = 0;
        }

        if (memory == 0)
        {
            return;
        }

        NativeMethods.FreeMemory(context.Device, memory);
        memory = 0;
    }

    /// <summary>Destroys the images and frees their memory.</summary>
    private void Release()
    {
        _usable = false;
        _current = -1;
        for (var i = 0; i < ImageCount; i++)
        {
            Free(gpu, ref _images[i], ref _memories[i]);
        }
    }
}
