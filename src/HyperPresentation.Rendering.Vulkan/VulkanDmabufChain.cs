// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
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
public sealed unsafe class VulkanDmabufChain(VulkanContext gpu, IDmabufWindow window, DmabufCalls calls) : IVulkanFrameOutput
{
    /// <summary>The images in the chain: one on screen, one waiting and one to draw into.</summary>
    private const int ImageCount = 3;

    /// <summary>A size that holds any structure built here.</summary>
    private const int InfoSize = 96;

    /// <summary>The size of the small structures chained to a request.</summary>
    private const int ChainedSize = 24;

    /// <summary>The size of a VkSubresourceLayout.</summary>
    private const int LayoutSize = 40;

    /// <summary>The offset of the row pitch in a VkSubresourceLayout.</summary>
    private const int RowPitchOffset = 16;

    /// <summary>The image type 2D.</summary>
    private const uint Type2D = 1;

    /// <summary>The tiling whose lines are laid out one after another, which any consumer of the dmabuf can read.</summary>
    private const uint TilingLinear = 1;

    /// <summary>The structure type of VkExternalMemoryImageCreateInfo.</summary>
    private const uint ExternalMemoryImageType = 1_000_072_001;

    /// <summary>The structure type of VkExportMemoryAllocateInfo.</summary>
    private const uint ExportMemoryAllocateType = 1_000_072_002;

    /// <summary>The structure type of VkMemoryGetFdInfoKHR.</summary>
    private const uint MemoryGetFdType = 1_000_074_002;

    /// <summary>The external memory handle type of a dmabuf.</summary>
    private const uint DmabufHandle = 0x200;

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
    private readonly DmabufCalls _calls = calls;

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

    /// <summary>Gets a value indicating whether the images exist and the window system accepted them.</summary>
    public bool IsUsable => _usable;

    /// <summary>Makes a chain when the GPU can share images as dmabufs.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="window">The window that shows the images.</param>
    /// <param name="canExport">Whether the GPU has the extensions that share memory as dmabufs.</param>
    /// <returns>The chain, with no images yet, or <see langword="null"/> when the GPU cannot share images.</returns>
    public static VulkanDmabufChain? TryCreate(VulkanContext context, IDmabufWindow window, bool canExport)
    {
        if (!canExport)
        {
            return null;
        }

        fixed (byte* name = "vkGetMemoryFdKHR\0"u8)
        {
            return WithGetMemoryFd(context, window, NativeMethods.GetDeviceProcAddr(context.Device, name));
        }
    }

    /// <summary>Makes a chain once the device's vkGetMemoryFdKHR is known.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="window">The window that shows the images.</param>
    /// <param name="getMemoryFd">The device's vkGetMemoryFdKHR, or 0 when the driver does not have it.</param>
    /// <returns>The chain, or <see langword="null"/> when there is no vkGetMemoryFdKHR.</returns>
    public static VulkanDmabufChain? WithGetMemoryFd(VulkanContext context, IDmabufWindow window, nint getMemoryFd) =>
        getMemoryFd == 0 ? null : new(context, window, DmabufCalls.Native((delegate* unmanaged<ulong, byte*, int*, int>)getMemoryFd));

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
    public static bool Shares(VulkanContext context)
    {
        fixed (byte* name = "vkGetMemoryFdKHR\0"u8)
        {
            return SharesThrough(context, NativeMethods.GetDeviceProcAddr(context.Device, name));
        }
    }

    /// <summary>Makes one small shared image through the given calls and frees it again.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The GPU calls that create and share the image.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    public static bool Shares(VulkanContext context, DmabufCalls calls)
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
    public void RecordCopy(ulong commandBuffer, VulkanFrameTarget frame)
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

    /// <summary>Learns whether a GPU that offers the sharing extensions really shares images.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="offered">Whether the GPU lists the extensions.</param>
    /// <returns><see langword="true"/> when it lists them and a trial image was shared.</returns>
    internal static bool SharesWhenOffered(VulkanContext context, bool offered) => offered && Shares(context);

    /// <summary>Makes one small shared image through the device's function that exports memory, when it has one.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="getMemoryFd">The address of <c>vkGetMemoryFdKHR</c>, or 0 when the device does not have it.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    internal static bool SharesThrough(VulkanContext context, nint getMemoryFd) =>
        getMemoryFd != 0 && Shares(context, DmabufCalls.Native((delegate* unmanaged<ulong, byte*, int*, int>)getMemoryFd));

    /// <summary>Makes one shared image and its dmabuf.</summary>
    /// <param name="request">The GPU, the calls and the size.</param>
    /// <param name="image">Receives the image, which the caller frees even when this fails.</param>
    /// <param name="memory">Receives the image's memory, which the caller frees even when this fails.</param>
    /// <param name="frame">Receives what the window system needs to read the image.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    private static bool TryCreate(in DmabufRequest request, ref ulong image, ref ulong memory, out DmabufFrame frame)
    {
        frame = default;
        byte* external = stackalloc byte[ChainedSize];
        var chained = new VkWriter(new(external, ChainedSize));
        chained.U32(ExternalMemoryImageType);
        chained.U64(0);
        chained.U32(DmabufHandle);

        byte* info = stackalloc byte[InfoSize];
        var create = new VkWriter(new(info, InfoSize));
        create.U32(VkEnums.ImageCreateInfoType);
        create.U64((ulong)external);
        create.U32(0);
        create.U32(Type2D);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);
        create.U32((uint)request.Width);
        create.U32((uint)request.Height);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(TilingLinear);
        create.U32(VkEnums.ImageUsageTransferDestination);
        create.U32(0);
        create.U32(0);
        create.U64(0);
        create.U32(VkEnums.LayoutUndefined);
        ulong made;
        if (request.Calls.CreateImage(request.Context.Device, info, &made) != VkConstants.Success)
        {
            return false;
        }

        image = made;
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
        byte* export = stackalloc byte[ChainedSize];
        var chained = new VkWriter(new(export, ChainedSize));
        chained.U32(ExportMemoryAllocateType);
        chained.U64(0);
        chained.U32(DmabufHandle);
        byte* requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetImageMemoryRequirements(device, image, requirements);
        try
        {
            memory = request.Calls.Allocate(request.Context, requirements, export);
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        if (request.Calls.BindImageMemory(device, image, memory) != VkConstants.Success)
        {
            return false;
        }

        byte* get = stackalloc byte[InfoSize];
        var writer = new VkWriter(new(get, InfoSize));
        writer.U32(MemoryGetFdType);
        writer.U64(0);
        writer.U64(memory);
        writer.U32(DmabufHandle);
        int descriptor;
        if (request.Calls.GetMemoryFd(device, get, &descriptor) != VkConstants.Success)
        {
            return false;
        }

        // A linear image has one plane; the driver says where its first line starts and how far apart its lines are.
        byte* subresource = stackalloc byte[ChainedSize];
        var which = new VkWriter(new(subresource, ChainedSize));
        which.U32(VkEnums.AspectColor);
        byte* layout = stackalloc byte[LayoutSize];
        NativeMethods.GetImageSubresourceLayout(device, image, subresource, layout);
        frame = new(descriptor, request.Width, request.Height, (int)*(ulong*)(layout + RowPitchOffset), (int)*(ulong*)layout);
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
            NativeMethods.DestroyImage(context.Device, image, null);
            image = 0;
        }

        if (memory == 0)
        {
            return;
        }

        NativeMethods.FreeMemory(context.Device, memory, null);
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
