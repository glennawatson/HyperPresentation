// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the lifetime of a Direct3D 11 tile: it can be disposed on any thread while the render thread makes its texture or reads its
/// pixels, and every GPU object it was given goes to the retired queue once. These touch no GPU, so they run on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DTileSurfaceTests
{
    /// <summary>The side of a tile in pixels.</summary>
    private const int Side = 4;

    /// <summary>A texture handle, which owns nothing and so releases nothing.</summary>
    private static readonly Direct3DObjectHandle Texture = new(0x1000, ownsHandle: false);

    /// <summary>A view handle, which owns nothing and so releases nothing.</summary>
    private static readonly Direct3DObjectHandle View = new(0x2000, ownsHandle: false);

    /// <summary>Verifies that a texture given to a live tile stays with it and nothing is retired.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_LiveTile_KeepsTheObjects()
    {
        var retired = new ConcurrentQueue<Direct3DRetired>();
        using var tile = new Direct3DTileSurface(Side, Side, retired);

        var kept = tile.TryAttach(Texture, View);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsTrue();
            await Assert.That(tile.Texture).IsEqualTo(Texture);
            await Assert.That(tile.View).IsEqualTo(View);
            await Assert.That(retired.IsEmpty).IsTrue();
        }
    }

    /// <summary>Verifies that disposing a tile retires its texture and view once, however many times it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_TileWithObjects_RetiresThemOnce()
    {
        var retired = new ConcurrentQueue<Direct3DRetired>();
        var tile = new Direct3DTileSurface(Side, Side, retired);
        _ = tile.TryAttach(Texture, View);

        tile.Dispose();
        tile.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(retired.ToArray()).IsEquivalentTo([new Direct3DRetired(Texture, View)]);
            await Assert.That(tile.Texture).IsNull();
            await Assert.That(tile.View).IsNull();
            await Assert.That(tile.IsDisposed).IsTrue();
        }
    }

    /// <summary>Verifies that disposing a tile that never had a texture retires nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_TileWithoutObjects_RetiresNothing()
    {
        var retired = new ConcurrentQueue<Direct3DRetired>();
        var tile = new Direct3DTileSurface(Side, Side, retired);

        tile.Dispose();

        await Assert.That(retired.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that a texture made for a tile that was disposed meanwhile is refused and retired, so it is released and not leaked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_DisposedTile_RetiresTheObjects()
    {
        var retired = new ConcurrentQueue<Direct3DRetired>();
        var tile = new Direct3DTileSurface(Side, Side, retired);
        tile.Dispose();

        var kept = tile.TryAttach(Texture, View);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsFalse();
            await Assert.That(retired.ToArray()).IsEquivalentTo([new Direct3DRetired(Texture, View)]);
            await Assert.That(tile.Texture).IsNull();
        }
    }

    /// <summary>Verifies that a lease on a disposed tile is refused, and a write to it is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedTile_RefusesLeasesAndWrites()
    {
        var tile = new Direct3DTileSurface(Side, Side, new());
        tile.Dispose();

        var leased = tile.TryLease(out _);

        await Assert.That(leased).IsFalse();
        await Assert.That(() => tile.Write(0, static (_, in _) => true)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a tile disposed while the render thread holds a lease keeps its pixels until the lease ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhileLeased_KeepsThePixelsUntilTheLeaseEnds()
    {
        var tile = new Direct3DTileSurface(Side, Side, new());

        var intact = LeasedPixelsSurviveDispose(tile);

        using (Assert.Multiple())
        {
            await Assert.That(intact).IsTrue();
            await Assert.That(tile.IsDisposed).IsTrue();
        }
    }

    /// <summary>Verifies that a write marks the tile to be uploaded once and taking the flag clears it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_MarksTheTileForOneUpload()
    {
        using var tile = new Direct3DTileSurface(Side, Side, new());
        var first = tile.TakeDirty();
        var second = tile.TakeDirty();

        var written = tile.Write(0, static (_, in _) => true);
        var afterWrite = tile.TakeDirty();

        using (Assert.Multiple())
        {
            await Assert.That(first).IsTrue();
            await Assert.That(second).IsFalse();
            await Assert.That(written).IsTrue();
            await Assert.That(afterWrite).IsTrue();
            await Assert.That(tile.ByteSize).IsEqualTo((long)tile.Stride * Side);
            await Assert.That(tile.Width).IsEqualTo(Side);
            await Assert.That(tile.Height).IsEqualTo(Side);
        }
    }

    /// <summary>
    /// Verifies that when the render thread gives a tile a texture while another thread disposes the tile, each handle is retired
    /// exactly once in total, whichever thread gets there first.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AttachRacingDispose_RetiresEachObjectOnce()
    {
        var checkedCases = 0;
        Gen.Select(Gen.ULong[1, uint.MaxValue], Gen.ULong[1, uint.MaxValue], Gen.Bool).Sample(
            (texture, view, attachFirst) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var retired = new ConcurrentQueue<Direct3DRetired>();
                var tile = new Direct3DTileSurface(Side, Side, retired);
                var textureHandle = new Direct3DObjectHandle((nint)texture, ownsHandle: false);
                var viewHandle = new Direct3DObjectHandle((nint)view, ownsHandle: false);
                Parallel.Invoke(
                    () => _ = tile.TryAttach(textureHandle, viewHandle),
                    () =>
                    {
                        if (!attachFirst)
                        {
                            _ = Thread.Yield();
                        }

                        tile.Dispose();
                    });
                Direct3DRetired[] entries = [.. retired];
                var textures = entries.Count(entry => ReferenceEquals(entry.Texture, textureHandle));
                var views = entries.Count(entry => ReferenceEquals(entry.View, viewHandle));

                // Whether the texture was attached before the dispose or after it, both handles end up retired once.
                return textures == 1 && views == 1 && tile.Texture is null && tile.View is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Fills a tile, leases its pixels, disposes the tile, makes another tile that could take the array back and checks the leased pixels.</summary>
    /// <param name="tile">The tile, which is disposed.</param>
    /// <returns><see langword="true"/> when the lease was given and the pixels still hold what was written.</returns>
    private static bool LeasedPixelsSurviveDispose(Direct3DTileSurface tile)
    {
        _ = tile.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        if (!tile.TryLease(out var pixels))
        {
            return false;
        }

        tile.Dispose();

        // A new tile starts clear, so it would blank the leased pixels if the pool had handed it their array.
        using var other = new Direct3DTileSurface(Side, Side, new());
        var intact = pixels.IndexOfAnyExcept(byte.MaxValue) < 0 && pixels.Length == tile.Stride * Side;
        tile.EndLease();
        return intact;
    }
}
