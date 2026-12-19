// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Tries sharing an image with the compositor, and lists the layouts both sides take.</summary>
internal static class VulkanDmabufSharing
{
    /// <summary>The size of a VkSubresourceLayout.</summary>
    private const int LayoutSize = 40;

    /// <summary>The offset of the row pitch in a VkSubresourceLayout.</summary>
    private const int RowPitchOffset = 16;

    /// <summary>The tiling whose lines are laid out one after another, which any consumer of the dmabuf can read.</summary>
    private const uint TilingLinear = 1;

    /// <summary>The tiling whose layout a DRM format modifier names.</summary>
    private const uint TilingDrmFormatModifier = 1_000_158_000;

    /// <summary>The image aspect that names the first memory plane of an image laid out by a DRM format modifier.</summary>
    private const uint AspectMemoryPlane0 = 0x80;

    /// <summary>The structure type of VkExportMemoryAllocateInfo.</summary>
    private const uint ExportMemoryAllocateType = 1_000_072_002;

    /// <summary>The structure type of VkMemoryDedicatedAllocateInfo.</summary>
    private const uint MemoryDedicatedAllocateType = 1_000_127_001;

    /// <summary>The structure type of VkMemoryGetFdInfoKHR.</summary>
    private const uint MemoryGetFdType = 1_000_074_002;

    /// <summary>Makes, exports and frees one image, to learn whether sharing works.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The device calls that make and share the image.</param>
    /// <returns><see langword="true"/> when every step succeeded.</returns>
    internal static bool TrialShare(VulkanContext context, IDmabufCalls calls)
    {
        ulong image = 0;
        ulong memory = 0;
        var shared = VulkanDmabufImages.TryCreateImage(new(context, calls, 1, 1), ref image, ref memory, out var frame);
        if (shared)
        {
            VulkanDmabufChain.CloseAll([frame]);
        }

        Free(context, ref image, ref memory);
        return shared;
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

    /// <summary>Backs an image with memory that can be shared and gets its dmabuf.</summary>
    /// <param name="request">The GPU, the calls and the size.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">Receives the image's memory, which the caller frees even when this fails.</param>
    /// <param name="frame">Receives what the window system needs to read the image.</param>
    /// <returns><see langword="true"/> when the memory was made and shared.</returns>
    internal static bool TryShare(in DmabufRequest request, ulong image, ref ulong memory, out DmabufFrame frame)
    {
        frame = default;
        var device = request.Context.Device;
        Span<byte> export = stackalloc byte[VulkanDmabufChain.ChainedSize];
        var chained = new VkWriter(export);
        chained.U32(ExportMemoryAllocateType);
        chained.Pointer(0);
        chained.U32(VulkanDmabufChain.DmabufHandle);

        // A dmabuf export can need memory of its own for the image. Giving every image its own is always allowed and never costs more,
        // because each one is a full frame.
        Span<byte> dedicated = stackalloc byte[VulkanDmabufChain.ChainedSize];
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

        Span<byte> get = stackalloc byte[VulkanDmabufChain.InfoSize];
        var writer = new VkWriter(get);
        writer.U32(MemoryGetFdType);
        writer.Pointer(0);
        writer.U64(memory);
        writer.U32(VulkanDmabufChain.DmabufHandle);
        if (request.Calls.GetMemoryFd(request.Context.LogicalDevice, get, out var descriptor) != VkConstants.Success)
        {
            return false;
        }

        // A linear image has one plane; the driver says where its first line starts and how far apart its lines are.
        Span<byte> subresource = stackalloc byte[VulkanDmabufChain.ChainedSize];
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
    internal static void Free(VulkanContext context, ref ulong image, ref ulong memory)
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
}
