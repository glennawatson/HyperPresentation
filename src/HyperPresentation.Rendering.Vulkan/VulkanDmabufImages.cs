// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Asks a GPU whether it can share images with the compositor, and makes the images.</summary>
internal static class VulkanDmabufImages
{
    /// <summary>The size of VkImageFormatProperties2 and the structure chained to it.</summary>
    private const int FormatPropertiesSize = 64;

    /// <summary>The image type 2D.</summary>
    private const uint Type2D = 1;

    /// <summary>The DRM format modifier of lines laid out one after another.</summary>
    private const ulong LinearModifier = 0;

    /// <summary>The structure type of VkPhysicalDeviceImageDrmFormatModifierInfoEXT.</summary>
    private const uint ImageDrmFormatModifierInfoType = 1_000_158_002;

    /// <summary>The structure type of VkImageDrmFormatModifierListCreateInfoEXT.</summary>
    private const uint ImageDrmFormatModifierListType = 1_000_158_003;

    /// <summary>The structure type of VkExternalMemoryImageCreateInfo.</summary>
    private const uint ExternalMemoryImageType = 1_000_072_001;

    /// <summary>The structure type of VkPhysicalDeviceImageFormatInfo2.</summary>
    private const uint ImageFormatInfoType = 1_000_059_004;

    /// <summary>The structure type of VkImageFormatProperties2.</summary>
    private const uint ImageFormatPropertiesType = 1_000_059_003;

    /// <summary>The structure type of VkPhysicalDeviceExternalImageFormatInfo.</summary>
    private const uint ExternalImageFormatInfoType = 1_000_071_000;

    /// <summary>The structure type of VkExternalImageFormatProperties.</summary>
    private const uint ExternalImageFormatPropertiesType = 1_000_071_001;

    /// <summary>Makes a trial image only when the GPU says images can be exported.</summary>
    /// <param name="exportable">Whether it says so.</param>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="calls">The device calls that make and share the image.</param>
    /// <returns><see langword="true"/> when both hold.</returns>
    /// <remarks>Internal so the tests can reach SharesWhenExportable on a GPU that cannot export.</remarks>
    internal static bool SharesWhenExportable(bool exportable, VulkanContext context, IDmabufCalls calls) => exportable && VulkanDmabufSharing.TrialShare(context, calls);

    /// <summary>Asks a GPU whether a linear image can be exported as a dmabuf.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="apiVersion">The Vulkan version in use.</param>
    /// <param name="drmFormatModifier">Whether the image is made linear through a DRM format modifier, which more drivers can export than linear tiling.</param>
    /// <returns><see langword="true"/> when the version has the query and the driver says yes.</returns>
    /// <remarks>Internal: it takes a raw native pointer.</remarks>
    internal static bool QueryExport(nint physicalDevice, uint apiVersion, bool drmFormatModifier)
    {
        if (apiVersion < VkConstants.ApiVersion11)
        {
            return false;
        }

        // A query for a modifier tiling has to say which modifier.
        Span<byte> modifier = stackalloc byte[VulkanDmabufChain.InfoSize];
        var modifierWriter = new VkWriter(modifier);
        modifierWriter.U32(ImageDrmFormatModifierInfoType);
        modifierWriter.Pointer(0);
        modifierWriter.U64(LinearModifier);
        modifierWriter.U32(0);
        modifierWriter.U32(0);
        modifierWriter.Pointer(0);

        Span<byte> external = stackalloc byte[VulkanDmabufChain.ChainedSize];
        var externalWriter = new VkWriter(external);
        externalWriter.U32(ExternalImageFormatInfoType);
        externalWriter.Pointer(VulkanDmabufSharing.ModifierChain(drmFormatModifier, modifier));
        externalWriter.U32(VulkanDmabufChain.DmabufHandle);

        Span<byte> info = stackalloc byte[VulkanDmabufChain.InfoSize];
        var infoWriter = new VkWriter(info);
        infoWriter.U32(ImageFormatInfoType);
        infoWriter.Pointer(VkWriter.AddressOf(external));
        infoWriter.U32(VkEnums.FormatB8G8R8A8Unorm);
        infoWriter.U32(Type2D);
        infoWriter.U32(VulkanDmabufSharing.Tiling(drmFormatModifier));
        infoWriter.U32(VkEnums.ImageUsageTransferDestination);
        infoWriter.U32(0);

        Span<byte> externalProperties = stackalloc byte[VulkanDmabufChain.ChainedSize];
        var externalPropertiesWriter = new VkWriter(externalProperties);
        externalPropertiesWriter.U32(ExternalImageFormatPropertiesType);

        Span<byte> properties = stackalloc byte[FormatPropertiesSize];
        var propertiesWriter = new VkWriter(properties);
        propertiesWriter.U32(ImageFormatPropertiesType);
        propertiesWriter.Pointer(VkWriter.AddressOf(externalProperties));
        return VulkanDmabufChain.Exportable(NativeMethods.GetPhysicalDeviceImageFormatProperties2(physicalDevice, info, properties), externalProperties);
    }

    /// <summary>Makes one shared image and its dmabuf.</summary>
    /// <param name="request">The GPU, the calls and the size.</param>
    /// <param name="image">Receives the image, which the caller frees even when this fails.</param>
    /// <param name="memory">Receives the image's memory, which the caller frees even when this fails.</param>
    /// <param name="frame">Receives what the window system needs to read the image.</param>
    /// <returns><see langword="true"/> when the image was made and shared.</returns>
    internal static bool TryCreateImage(in DmabufRequest request, ref ulong image, ref ulong memory, out DmabufFrame frame)
    {
        frame = default;
        var drmFormatModifier = request.Context.UsesDrmFormatModifier;
        var linear = LinearModifier;
        Span<byte> modifiers = stackalloc byte[VulkanDmabufChain.ChainedSize];
        var list = new VkWriter(modifiers);
        list.U32(ImageDrmFormatModifierListType);
        list.Pointer(0);
        list.U32(1);
        list.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in linear)));

        Span<byte> external = stackalloc byte[VulkanDmabufChain.ChainedSize];
        var chained = new VkWriter(external);
        chained.U32(ExternalMemoryImageType);
        chained.Pointer(VulkanDmabufSharing.ModifierChain(drmFormatModifier, modifiers));
        chained.U32(VulkanDmabufChain.DmabufHandle);

        Span<byte> info = stackalloc byte[VulkanDmabufChain.InfoSize];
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
        create.U32(VulkanDmabufSharing.Tiling(drmFormatModifier));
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
        return VulkanDmabufSharing.TryShare(request, image, ref memory, out frame);
    }
}
