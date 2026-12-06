// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the CPU backend treats resizes to the same or an empty size, and what it does once disposed.</summary>
public sealed class CpuRenderBackendLifetimeTests
{
    /// <summary>The width and height of the frame.</summary>
    private const int Side = 8;

    /// <summary>Verifies that resizing to the same size keeps the frame buffer, and an empty size gives an empty frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_SameSizeKeepsTheBuffer_AndEmptySizeEmptiesIt()
    {
        using var backend = NewBackend();
        backend.Resize(new(Side, Side));
        var buffer = backend.FrameBuffer;

        backend.Resize(new(Side, Side));
        var same = backend.FrameBuffer;
        backend.Resize(new(0, Side));

        await Assert.That(same).IsEqualTo(buffer);
        await Assert.That(backend.FrameBuffer).IsEqualTo(buffer + 1);
        await Assert.That(backend.FramePixels.Length).IsEqualTo(0);
    }

    /// <summary>Verifies that a disposed backend refuses to resize or start a frame, and shows no unchanged frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ADisposedBackend_RefusesWork()
    {
        var backend = NewBackend();
        backend.Resize(new(Side, Side));
        backend.Dispose();

        backend.PresentUnchanged();

        await Assert.That(() => backend.Resize(new(Side + 1, Side))).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.BeginFrame()).Throws<ObjectDisposedException>();
        await Assert.That(backend.UnchangedFrames).IsEqualTo(0);
    }

    /// <summary>Makes a backend that shows nowhere.</summary>
    /// <returns>The backend.</returns>
    private static CpuRenderBackend NewBackend() => new(static (_, _, _) => { });
}
