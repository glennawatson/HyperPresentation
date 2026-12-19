// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the memory file behind a Wayland frame pool.</summary>
public sealed class WaylandShmFileTests
{
    /// <summary>The <c>O_CLOEXEC</c> bit as the kernel prints a file's flags, in octal.</summary>
    private const int CloseOnExec = 0x80000;

    /// <summary>The base the kernel prints a file's flags in.</summary>
    private const int FlagsBase = 8;

    /// <summary>Verifies that the memory file is closed in any program this one starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MemoryFile_IsClosedOnExec()
    {
        var descriptor = SharedMemoryFiles.CreateMemoryFile();
        using var file = new SafeFileHandle(descriptor, ownsHandle: true);
        var lines = await File.ReadAllLinesAsync($"/proc/self/fdinfo/{descriptor}", CancellationToken.None);
        var flags = lines.Single(static line => line.StartsWith("flags:", StringComparison.Ordinal)).Split(':')[1].Trim();

        await Assert.That(Convert.ToInt32(flags, FlagsBase) & CloseOnExec).IsEqualTo(CloseOnExec);
    }
}
