// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the CPU surface once it has been disposed, or written with nothing to write it.</summary>
public sealed class CpuPixelSurfaceTests
{
    /// <summary>The width and height of the surface.</summary>
    private const int Side = 4;

    /// <summary>Verifies that a disposed surface refuses to be read or written, and disposing twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ADisposedSurface_RefusesAccess()
    {
        var surface = new CpuPixelSurface(Side, Side);
        var version = surface.Version;

        surface.Dispose();
        var gone = surface.IsGone;
        surface.Dispose();

        await Assert.That(gone).IsTrue();
        await Assert.That(surface.Version).IsEqualTo(version + 1);
        await Assert.That(() => surface.Pixels.Length).Throws<ObjectDisposedException>();
        await Assert.That(() => surface.Write(0, static (_, in _) => true)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a missing writer is refused and a surface that is written again works out its opacity again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_RefusesAMissingWriter_AndOpacityFollowsTheWrite()
    {
        using var surface = new CpuPixelSurface(Side, Side);

        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        var opaque = surface.IsOpaque;
        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Clear();
            return true;
        });

        await Assert.That(() => surface.Write(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(opaque).IsTrue();
        await Assert.That(surface.IsOpaque).IsFalse();
    }
}
