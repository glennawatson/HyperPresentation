// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Stand-ins for the GPU calls a dmabuf chain makes, each refusing, and a pipe whose descriptors stand in for dmabufs.</summary>
internal static unsafe class DmabufStandIns
{
    /// <summary>VK_ERROR_OUT_OF_DEVICE_MEMORY, the result each refusal gives.</summary>
    private const int OutOfDeviceMemory = -2;

    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>Makes the GPU calls with one step replaced by a refusal.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="step">The step to refuse.</param>
    /// <returns>The calls.</returns>
    internal static DmabufCalls Refusing(VulkanContext context, RefusedStep step)
    {
        delegate* unmanaged<ulong, byte*, int*, int> getMemoryFd;
        fixed (byte* name = "vkGetMemoryFdKHR\0"u8)
        {
            getMemoryFd = (delegate* unmanaged<ulong, byte*, int*, int>)VulkanNative.GetDeviceProcAddr(context.Device, name);
        }

        return new(
            step == RefusedStep.CreateImage ? &RefuseImage : &VulkanNative.CreateImage,
            step == RefusedStep.Allocate ? &RefuseMemory : &VulkanMemory.Allocate,
            step == RefusedStep.BindImageMemory ? &RefuseBinding : &VulkanNative.BindImageMemory,
            step == RefusedStep.GetMemoryFd ? &RefuseDescriptor : getMemoryFd);
    }

    /// <summary>Opens a pipe.</summary>
    /// <returns>The read and write descriptors, or -1 for both when the pipe could not be made.</returns>
    internal static (int Read, int Write) OpenPipe()
    {
        var ends = stackalloc int[PipeEnds];
        return WaylandNative.Pipe(ends, 0) == 0 ? (ends[0], ends[1]) : (-1, -1);
    }

    /// <summary>Tells whether a pipe's read end is closed, by writing to its write end, which fails once nothing can read it.</summary>
    /// <param name="write">The pipe's write descriptor, still open.</param>
    /// <returns><see langword="true"/> when the write failed.</returns>
    /// <remarks>The runtime ignores SIGPIPE, so the write fails with EPIPE rather than ending the process.</remarks>
    internal static bool ReadEndClosed(int write)
    {
        byte one = 1;
        return WaylandNative.Write(write, &one, 1) < 0;
    }

    /// <summary>Tells whether a pipe's write end is closed, by reading its read end, which reaches the end at once when nothing can write to it.</summary>
    /// <param name="read">The pipe's read descriptor, still open, with nothing written to the pipe.</param>
    /// <returns><see langword="true"/> when the read reached the end.</returns>
    internal static bool WriteEndClosed(int read)
    {
        byte one;
        return WaylandNative.Read(read, &one, 1) == 0;
    }

    /// <summary>Refuses to create an image.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="allocator">The allocator.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>The refusal.</returns>
    private static int RefuseImage(ulong device, byte* info, void* allocator, ulong* image) => OutOfDeviceMemory;

    /// <summary>Refuses to allocate memory.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="requirements">The memory requirements.</param>
    /// <param name="properties">The wanted memory properties.</param>
    /// <param name="next">The chained structure.</param>
    /// <returns>Nothing; it always throws.</returns>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static ulong RefuseMemory(VulkanContext context, byte* requirements, uint properties, byte* next) =>
        throw new InvalidOperationException("The stand-in GPU has no memory.");

    /// <summary>Refuses to back an image with memory.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset into the memory.</param>
    /// <returns>The refusal.</returns>
    private static int RefuseBinding(ulong device, ulong image, ulong memory, ulong offset) => OutOfDeviceMemory;

    /// <summary>Refuses to share memory as a descriptor.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryGetFdInfoKHR.</param>
    /// <param name="descriptor">Receives the descriptor.</param>
    /// <returns>The refusal.</returns>
    [UnmanagedCallersOnly]
    private static int RefuseDescriptor(ulong device, byte* info, int* descriptor) => OutOfDeviceMemory;
}
