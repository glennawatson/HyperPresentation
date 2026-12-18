// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Makes, backs and binds real linear images through <see cref="DmabufCalls"/>, without asking the GPU to export them, and hands
/// out a pipe's end where a dmabuf descriptor would be. This runs the chain on a GPU that cannot share frames.
/// </summary>
/// <param name="refused">The step that fails, or <see langword="null"/> when every step succeeds.</param>
internal sealed class StandInDmabufCalls(RefusedStep? refused) : IDmabufCalls
{
    /// <summary>The VkResult for no device memory.</summary>
    private const int OutOfDeviceMemory = -2;

    /// <summary>Where a structure's next pointer starts.</summary>
    private const int NextOffset = 8;

    /// <summary>The bytes of a pointer.</summary>
    private const int PointerBytes = 8;

    /// <summary>The bytes of a VkImageCreateInfo.</summary>
    private const int InfoBytes = 96;

    /// <summary>The real calls, without an export function.</summary>
    private readonly DmabufCalls _inner = new(default);

    /// <inheritdoc/>
    public int CreateImage(VkDevice device, ReadOnlySpan<byte> info, out VkImage image)
    {
        if (refused == RefusedStep.CreateImage)
        {
            image = default;
            return OutOfDeviceMemory;
        }

        Span<byte> plain = stackalloc byte[InfoBytes];
        info[..InfoBytes].CopyTo(plain);
        plain.Slice(NextOffset, PointerBytes).Clear();
        return _inner.CreateImage(device, plain, out image);
    }

    /// <inheritdoc/>
    public VkDeviceMemory Allocate(VulkanContext context, ReadOnlySpan<byte> requirements, nint next) =>
        refused == RefusedStep.Allocate ? throw new InvalidOperationException("The stand-in GPU has no memory.") : _inner.Allocate(context, requirements, 0);

    /// <inheritdoc/>
    public int BindImageMemory(VkDevice device, VkImage image, VkDeviceMemory memory) =>
        refused == RefusedStep.BindImageMemory ? OutOfDeviceMemory : _inner.BindImageMemory(device, image, memory);

    /// <inheritdoc/>
    public int GetMemoryFd(VkDevice device, ReadOnlySpan<byte> info, out int descriptor)
    {
        if (refused == RefusedStep.GetMemoryFd)
        {
            descriptor = -1;
            return OutOfDeviceMemory;
        }

        var pipe = DmabufStandIns.OpenPipe();
        _ = WaylandNative.Close(pipe.Write);
        descriptor = pipe.Read;
        return VkConstants.Success;
    }
}
