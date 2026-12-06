// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Makes a file descriptor that cannot be read from, for tests of code that must cope with a file that fails.</summary>
internal static class UnreadableFile
{
    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>Makes the write end of a pipe, which cannot be read, and closes the read end.</summary>
    /// <returns>The descriptor, which the caller must close or hand to code that will.</returns>
    internal static unsafe int Create()
    {
        int* ends = stackalloc int[PipeEnds];
        _ = WaylandNative.Pipe(ends, 0);
        _ = WaylandNative.Close(ends[0]);
        return ends[1];
    }
}
