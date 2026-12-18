// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// The GPU calls a dmabuf chain makes, sent to the driver. Creating, binding and allocating go through the loader's exports, and
/// sharing memory goes through the device's <c>vkGetMemoryFdKHR</c>, which the loader does not export.
/// </summary>
/// <param name="getMemoryFd">The device's <c>vkGetMemoryFdKHR</c>.</param>
[DebuggerDisplay("DmabufCalls")]
public sealed class DmabufCalls(VulkanMemoryFdFunction getMemoryFd) : IDmabufCalls
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CreateImage(VkDevice device, ReadOnlySpan<byte> info, out VkImage image)
    {
        var result = NativeMethods.CreateImage(device.Value, info, out var made);
        image = new(made);
        return result;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VkDeviceMemory Allocate(VulkanContext context, ReadOnlySpan<byte> requirements, nint next) =>
        new(VulkanMemory.Allocate(context, requirements, 0, next));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int BindImageMemory(VkDevice device, VkImage image, VkDeviceMemory memory) => NativeMethods.BindImageMemory(device.Value, image.Value, memory.Value);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetMemoryFd(VkDevice device, ReadOnlySpan<byte> info, out int descriptor) =>
        getMemoryFd.Call(device, info, out descriptor);
}
