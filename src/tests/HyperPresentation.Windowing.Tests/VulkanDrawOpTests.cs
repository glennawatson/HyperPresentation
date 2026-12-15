// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that two draw steps are equal only when every part of them matches, so a kept frame is reused only when nothing could differ.</summary>
public sealed class VulkanDrawOpTests
{
    /// <summary>The side of the tiles the steps draw, in pixels.</summary>
    private const int TileSide = 4;

    /// <summary>Verifies that every part of a draw step counts towards equality, and that equal steps hash alike.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Equality_CountsEveryPart()
    {
        var retired = new ConcurrentQueue<VulkanRetired>();
        VulkanTileSurface first = new(TileSide, TileSide, retired);
        VulkanTileSurface second = new(TileSide, TileSide, retired);
        VulkanTileSurface?[] choices = [null, first, second];
        var tiles = Gen.OneOf(choices);
        var colors = Gen.Select(Gen.Float, Gen.Float, Gen.Float, Gen.Float, static (red, green, blue, alpha) => new VulkanColor(red, green, blue, alpha));
        var steps = Gen.Select(
            Gen.Enum<VulkanDrawKind>(),
            tiles,
            Gen.Float,
            Gen.Float,
            Gen.Float,
            Gen.Float,
            colors,
            Gen.Bool,
            static (kind, tile, x, y, width, height, color, smooth) => new VulkanDrawOp(kind, tile, x, y, width, height, color, smooth));

        await Assert.That(() => steps.Equality(fields => fields
            .Compared(static (step, value) => step with { Kind = value }, Gen.Enum<VulkanDrawKind>())
            .Compared(static (step, value) => step with { Tile = value }, tiles)
            .Compared(static (step, value) => step with { X = value }, Gen.Float)
            .Compared(static (step, value) => step with { Y = value }, Gen.Float)
            .Compared(static (step, value) => step with { Width = value }, Gen.Float)
            .Compared(static (step, value) => step with { Height = value }, Gen.Float)
            .Compared(static (step, value) => step with { Color = value }, colors)
            .Compared(static (step, value) => step with { Smooth = value }, Gen.Bool))).ThrowsNothing();
    }

    /// <summary>Verifies a tile reports the bytes its pixels take.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tile_ReportsItsByteSize()
    {
        VulkanTileSurface tile = new(TileSide, TileSide, new());

        await Assert.That(tile.ByteSize).IsEqualTo(TileSide * TileSide * sizeof(uint));
    }
}
