// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Gives an image its memory and its view.</summary>
internal static class VulkanImageMemory
{
    /// <summary>Allocates device memory for an image and binds it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="image">The image.</param>
    /// <returns>The memory, which the caller frees.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate or bind the memory. The memory is freed when the bind fails.</exception>
    internal static ulong Back(VulkanContext context, ulong image)
    {
        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetImageMemoryRequirements(context.Device, image, requirements);
        var memory = VulkanMemory.Allocate(context, requirements, VkEnums.MemoryDeviceLocal);
        VkResults.CheckOrDispose(NativeMethods.BindImageMemory(context.Device, image, memory), new OwnedImage(context, 0, memory), "The GPU could not bind an image's memory.");
        return memory;
    }

    /// <summary>Creates the view of an image.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="image">The image.</param>
    /// <returns>The view handle.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not create the view.</exception>
    internal static ulong CreateView(VulkanContext context, ulong image)
    {
        Span<byte> info = stackalloc byte[VulkanImage.InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.ImageViewCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U64(image);
        create.U32(VulkanImage.Type2D);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);

        // The four component swizzles stay identity, which is zero.
        create.U32(0);
        create.U32(0);
        create.U32(0);
        create.U32(0);
        create.U32(VkEnums.AspectColor);
        create.U32(0);
        create.U32(1);
        create.U32(0);
        create.U32(1);
        return VkResults.Made(NativeMethods.CreateImageView(context.Device, info, out var view), view, "The GPU could not create an image view.");
    }
}
