// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The GPU calls a dmabuf chain makes to create and share its images. Each is passed in, so tests can replace one with a call that fails.</summary>
/// <param name="createImage">Works as vkCreateImage.</param>
/// <param name="allocate">Works as <see cref="VulkanMemory.Allocate(VulkanContext, byte*, uint, byte*)"/>.</param>
/// <param name="bindImageMemory">Works as vkBindImageMemory.</param>
/// <param name="getMemoryFd">Works as the device's vkGetMemoryFdKHR.</param>
[DebuggerDisplay("DmabufCalls")]
internal sealed unsafe class DmabufCalls(
    delegate*<ulong, byte*, void*, ulong*, int> createImage,
    delegate*<VulkanContext, byte*, uint, byte*, ulong> allocate,
    delegate*<ulong, ulong, ulong, ulong, int> bindImageMemory,
    delegate* unmanaged<ulong, byte*, int*, int> getMemoryFd)
{
    /// <summary>Gets the calls that go to the GPU.</summary>
    /// <param name="getMemoryFd">The device's vkGetMemoryFdKHR.</param>
    /// <returns>The calls.</returns>
    internal static DmabufCalls Native(delegate* unmanaged<ulong, byte*, int*, int> getMemoryFd) =>
        new(&NativeMethods.CreateImage, &VulkanMemory.Allocate, &NativeMethods.BindImageMemory, getMemoryFd);

    /// <summary>Creates an image.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>The VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int CreateImage(ulong device, byte* info, ulong* image) => createImage(device, info, null, image);

    /// <summary>Allocates memory for an image.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="requirements">The image's VkMemoryRequirements.</param>
    /// <param name="next">The structure chained to the allocation.</param>
    /// <returns>The memory.</returns>
    /// <exception cref="InvalidOperationException">No memory could be allocated.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong Allocate(VulkanContext context, byte* requirements, byte* next) => allocate(context, requirements, 0, next);

    /// <summary>Backs an image with memory.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>The VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int BindImageMemory(ulong device, ulong image, ulong memory) => bindImageMemory(device, image, memory, 0);

    /// <summary>Gets a descriptor for memory.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryGetFdInfoKHR.</param>
    /// <param name="descriptor">Receives the descriptor.</param>
    /// <returns>The VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int GetMemoryFd(ulong device, byte* info, int* descriptor) => getMemoryFd(device, info, descriptor);
}
