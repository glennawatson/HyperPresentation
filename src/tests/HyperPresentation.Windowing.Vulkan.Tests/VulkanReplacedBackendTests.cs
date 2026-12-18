// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Verifies that surfaces from a backend's factory still draw after another backend takes its place, as when a window finds
/// its display server again. An app's own page renderer keeps the factory and the tiles it made.
/// </summary>
public sealed class VulkanReplacedBackendTests
{
    /// <summary>The width and height of the frames and the tiles.</summary>
    private const int Side = 4;

    /// <summary>The value every byte of the first tile's pixels holds: opaque white.</summary>
    private const byte White = byte.MaxValue;

    /// <summary>The colour the frame is cleared to, which the tile covers.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Verifies a tile drawn by the first backend, and one its factory makes afterwards, both draw on the second.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TilesOfAReplacedBackend_DrawOnTheNewOne()
    {
        if (VulkanContext.TryCreate() is not { } firstContext || VulkanContext.TryCreate() is not { } secondContext)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        var first = new VulkanRenderBackend(firstContext);
        using var second = new VulkanRenderBackend(secondContext);
        first.Resize(new(Side, Side));
        second.Resize(new(Side, Side));
        var factory = first.Surfaces;
        using var drawnBefore = Filled(factory);
        _ = Drawn(first, drawnBefore);
        var firstImage = ((VulkanTileSurface)drawnBefore).Image;

        var whileBothLive = Drawn(second, drawnBefore);
        var secondImage = ((VulkanTileSurface)drawnBefore).Image;
        first.Dispose();
        var afterwards = Drawn(second, drawnBefore);
        using (var madeAfterwards = Filled(factory))
        {
            var fromOldFactory = Drawn(second, madeAfterwards);
            await Assert.That(fromOldFactory.AsSpan().ContainsAnyExcept(White)).IsFalse();
        }

        await Assert.That(secondImage).IsNotSameReferenceAs(firstImage);
        await Assert.That(whileBothLive.AsSpan().ContainsAnyExcept(White)).IsFalse();
        await Assert.That(afterwards.AsSpan().ContainsAnyExcept(White)).IsFalse();
        await Assert.That(second.IsAlive).IsTrue();
    }

    /// <summary>Makes an opaque white tile.</summary>
    /// <param name="factory">What makes it.</param>
    /// <returns>The tile.</returns>
    private static IRenderSurface Filled(IRenderSurfaceFactory factory)
    {
        var tile = factory.Create(Side, Side);
        _ = tile.Write(White, static (target, in value) =>
        {
            target.Pixels.Fill(value);
            return true;
        });
        return tile;
    }

    /// <summary>Draws a tile over the whole frame.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    /// <returns>The frame's pixels.</returns>
    private static byte[] Drawn(VulkanRenderBackend backend, IRenderSurface tile)
    {
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Black);
            pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
        }

        var pixels = new byte[Side * Side * 1 * sizeof(uint)];
        backend.ReadPixels(pixels);
        return pixels;
    }
}
