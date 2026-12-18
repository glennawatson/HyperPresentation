// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The GPU calls of a dmabuf chain, sent to the driver except for one step, which refuses.</summary>
/// <param name="inner">The calls that go to the driver.</param>
/// <param name="refused">The step that refuses.</param>
internal sealed class RefusingDmabufCalls(DmabufCalls inner, RefusedStep refused) : IDmabufCalls
{
    /// <summary>VK_ERROR_OUT_OF_DEVICE_MEMORY, the result each refusal gives.</summary>
    private const int OutOfDeviceMemory = -2;

    /// <inheritdoc/>
    public int CreateImage(VkDevice device, ReadOnlySpan<byte> info, out VkImage image)
    {
        if (refused != RefusedStep.CreateImage)
        {
            return inner.CreateImage(device, info, out image);
        }

        image = default;
        return OutOfDeviceMemory;
    }

    /// <inheritdoc/>
    public VkDeviceMemory Allocate(VulkanContext context, ReadOnlySpan<byte> requirements, nint next) =>
        refused == RefusedStep.Allocate ? throw new InvalidOperationException("The stand-in GPU has no memory.") : inner.Allocate(context, requirements, next);

    /// <inheritdoc/>
    public int BindImageMemory(VkDevice device, VkImage image, VkDeviceMemory memory) =>
        refused == RefusedStep.BindImageMemory ? OutOfDeviceMemory : inner.BindImageMemory(device, image, memory);

    /// <inheritdoc/>
    public int GetMemoryFd(VkDevice device, ReadOnlySpan<byte> info, out int descriptor)
    {
        if (refused != RefusedStep.GetMemoryFd)
        {
            return inner.GetMemoryFd(device, info, out descriptor);
        }

        descriptor = -1;
        return OutOfDeviceMemory;
    }
}
