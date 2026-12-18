// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the frame recorder, frame resources, pass, tiles and surface factory over any operations, disposed tiles and lost devices.
/// </summary>
public sealed class VulkanRecorderFuzzTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of a frame or tile.</summary>
    private const int MostSide = 32;

    /// <summary>The most operations of a frame.</summary>
    private const int MostOps = 12;

    /// <summary>The copies and presents of a frame shown twice.</summary>
    private const int ShownTwice = 2;

    /// <summary>The tiles a frame may draw.</summary>
    private const int Tiles = 3;

    /// <summary>The most bytes a staging buffer is asked for, past its smallest size.</summary>
    private const int MostStaging = 1 << 21;

    /// <summary>Gets any operations, a frame size and whether one tile is disposed.</summary>
    private static Gen<(uint[] Draws, int Width, int Height, bool Gone)> Operations =>
        Gen.Select(Gen.UInt.Array[0, MostOps], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Bool);

    /// <summary>Verifies that a frame drawn again unchanged is kept, and shown without being drawn again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameDrawnTwice_IsKeptTheSecondTime()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        Operations.Sample(
            (draws, width, height, gone) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var retired = new ConcurrentQueue<VulkanRetired>();
                var factory = new VulkanSurfaceFactory(retired);
                var tiles = new VulkanTileSurface[Tiles];
                for (var i = 0; i < Tiles; i++)
                {
                    tiles[i] = (VulkanTileSurface)factory.Create(i + 1, i + 1);
                }

                using var frame = new VulkanFrameResources(context);
                frame.Resize(width, height);
                if (gone)
                {
                    tiles[0].Dispose();
                }

                var ops = Build(draws, tiles);
                var output = new RecordingFrameOutput();
                IVulkanFrameOutput shown = output;
                var uploads = new List<VulkanTileSurface>();
                var first = VulkanFrameRecorder.Render(frame, ops, null, uploads, shown);
                var second = VulkanFrameRecorder.Render(frame, ops, [.. ops], uploads, output);
                var third = VulkanFrameRecorder.Render(frame, ops, [.. ops], uploads, null);
                Array.ForEach(tiles, static tile => tile.Dispose());
                frame.ReleaseRetired(retired);
                return !first && second && third && output is { Copies: ShownTwice, Presents: ShownTwice } && retired.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a lost device draws nothing and nothing is presented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameOnALostDevice_IsDropped()
    {
        if (VulkanContext.TryCreate() is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        var checkedCases = 0;
        Operations.Sample(
            (draws, width, height, unused) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var context = VulkanContext.TryCreate()!;
                using var frame = new VulkanFrameResources(context);
                var lost = context.NoteResult(VkResultNames.DeviceLost);
                frame.Resize(width, height);
                var output = new RecordingFrameOutput();
                var drawn = VulkanFrameRecorder.Render(frame, Build(draws, new VulkanTileSurface?[Tiles]), null, [], output);
                return lost && !drawn && output is { Copies: 0, Presents: 0 } && !frame.Commands.Begin() && !frame.Commands.SubmitAndWait();
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the staging buffer always holds what was asked and the layer is made once for each size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStagingAndSizes_AreHeldByTheFrame()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var owner = context;
        var checkedCases = 0;
        var side = Gen.Int[-2, MostSide];
        Gen.Select(side, side, Gen.Int[1, MostStaging], Gen.Int[1, MostStaging]).Sample(
            (width, height, first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new VulkanFrameResources(context);
                frame.Resize(width, height);
                var small = frame.EnsureStaging(first);
                var next = frame.EnsureStaging(second);
                var held = next.Size >= second && ReferenceEquals(next, frame.Staging) && ReferenceEquals(next, small) == (small.Size >= second);
                if (width <= 0 || height <= 0)
                {
                    return held && frame.TargetOrNull is null && Refuses(frame);
                }

                var layer = frame.EnsureLayer();
                return held && ReferenceEquals(layer, frame.EnsureLayer()) && ReferenceEquals(layer, frame.LayerOrNull) && frame.Target.Width == width
                    && ReferenceEquals(frame.Context, context);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether a frame with no size refuses to give its target.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>Whether it refuses.</returns>
    private static bool Refuses(VulkanFrameResources frame)
    {
        try
        {
            _ = frame.Target;
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Builds operations from numbers, keeping layers paired.</summary>
    /// <param name="draws">A number for each operation.</param>
    /// <param name="tiles">The tiles; a missing one leaves a solid fill.</param>
    /// <returns>The operations.</returns>
    private static List<VulkanDrawOp> Build(uint[] draws, VulkanTileSurface?[] tiles)
    {
        var ops = new List<VulkanDrawOp>();
        foreach (var draw in draws)
        {
            var tile = tiles[(int)(draw % Tiles)];
            var color = VulkanColor.FromArgb(draw);
            var x = (float)(draw % MostSide);
            var kind = (VulkanDrawKind)(draw % ((uint)VulkanDrawKind.EndLayer + 1));
            if (kind is VulkanDrawKind.BeginLayer or VulkanDrawKind.EndLayer)
            {
                ops.Add(new(VulkanDrawKind.BeginLayer, null, 0, 0, 0, 0, default, false));
                ops.Add(new(VulkanDrawKind.Fill, null, x, x, x, x, color, false));
                ops.Add(new(VulkanDrawKind.EndLayer, null, 0, 0, 0, 0, color, false));
                continue;
            }

            if (kind == VulkanDrawKind.Tile)
            {
                if (tile is not null)
                {
                    ops.Add(new(kind, tile, x, x, tile.Width, tile.Height, color, draw > int.MaxValue));
                    ops.Add(new(kind, tile, 0, 0, tile.Width, tile.Height, color, draw <= int.MaxValue));
                }

                continue;
            }

            ops.Add(new(kind, null, x, x, x + 1, x + 1, color, false));
        }

        return ops;
    }
}
