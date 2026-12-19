// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Allocates and maps a buffer's memory.</summary>
internal static class VulkanBufferMemory
{
    /// <summary>Allocates a buffer's memory.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The memory.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate the memory.</exception>
    internal static ulong Allocate(OwnedBuffer buffer)
    {
        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetBufferMemoryRequirements(buffer.Context.Device, buffer.Handle, requirements);
        return VulkanMemory.Allocate(buffer.Context, requirements, VkEnums.MemoryHostVisible | VkEnums.MemoryHostCoherent);
    }

    /// <summary>Binds memory to a buffer and maps it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="size">The number of bytes to map.</param>
    /// <returns>The address of the first mapped byte.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not bind or map the memory.</exception>
    internal static nint BindAndMap(VulkanContext context, ulong buffer, ulong memory, int size)
    {
        VkResults.Check(NativeMethods.BindBufferMemory(context.Device, buffer, memory), "The GPU could not bind a buffer's memory.");
        return VkResults.Made(NativeMethods.MapMemory(context.Device, memory, (ulong)size, out var mapped), mapped, "The GPU could not map a buffer's memory.");
    }
}
