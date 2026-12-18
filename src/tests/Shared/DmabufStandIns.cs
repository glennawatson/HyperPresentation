// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Stand-ins for the GPU calls a dmabuf chain makes, each refusing, and a pipe whose descriptors stand in for dmabufs.</summary>
internal static class DmabufStandIns
{
    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>Makes the GPU calls with one step replaced by a refusal.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="step">The step to refuse.</param>
    /// <returns>The calls.</returns>
    internal static IDmabufCalls Refusing(VulkanContext context, RefusedStep step) =>
        new RefusingDmabufCalls(new(VulkanMemoryFdFunction.Find(context)), step);

    /// <summary>Opens a pipe.</summary>
    /// <returns>The read and write descriptors, or -1 for both when the pipe could not be made.</returns>
    internal static (int Read, int Write) OpenPipe()
    {
        Span<int> ends = stackalloc int[PipeEnds];
        return WaylandNative.Pipe(ends, 0) == 0 ? (ends[0], ends[1]) : (-1, -1);
    }

    /// <summary>Tells whether a pipe's read end is closed, by writing to its write end, which fails once nothing can read it.</summary>
    /// <param name="write">The pipe's write descriptor, still open.</param>
    /// <returns><see langword="true"/> when the write failed.</returns>
    /// <remarks>The runtime ignores SIGPIPE, so the write fails with EPIPE rather than ending the process.</remarks>
    internal static bool ReadEndClosed(int write)
    {
        ReadOnlySpan<byte> one = [1];
        return WaylandNative.Write(write, one, 1) < 0;
    }

    /// <summary>Tells whether a pipe's write end is closed, by reading its read end, which reaches the end at once when nothing can write to it.</summary>
    /// <param name="read">The pipe's read descriptor, still open, with nothing written to the pipe.</param>
    /// <returns><see langword="true"/> when the read reached the end.</returns>
    internal static bool WriteEndClosed(int read)
    {
        Span<byte> one = stackalloc byte[1];
        return WaylandNative.Read(read, one, 1) == 0;
    }
}
