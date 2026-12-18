// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The GPU calls a dmabuf chain makes to create and share its images. A test can replace one with a call that fails.</summary>
public interface IDmabufCalls
{
    /// <summary>Creates an image.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="image">Receives the image, or the null handle when the call fails.</param>
    /// <returns>The VkResult.</returns>
    int CreateImage(VkDevice device, ReadOnlySpan<byte> info, out VkImage image);

    /// <summary>Allocates memory for an image.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="requirements">The image's VkMemoryRequirements.</param>
    /// <param name="next">The address of the structure chained to the allocation, which must stay valid until the call returns.</param>
    /// <returns>The memory.</returns>
    /// <exception cref="InvalidOperationException">No memory could be allocated.</exception>
    VkDeviceMemory Allocate(VulkanContext context, ReadOnlySpan<byte> requirements, nint next);

    /// <summary>Backs an image with memory.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>The VkResult.</returns>
    int BindImageMemory(VkDevice device, VkImage image, VkDeviceMemory memory);

    /// <summary>Gets a file descriptor for memory.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryGetFdInfoKHR.</param>
    /// <param name="descriptor">Receives the descriptor, or -1 when the call fails.</param>
    /// <returns>The VkResult.</returns>
    int GetMemoryFd(VkDevice device, ReadOnlySpan<byte> info, out int descriptor);
}
