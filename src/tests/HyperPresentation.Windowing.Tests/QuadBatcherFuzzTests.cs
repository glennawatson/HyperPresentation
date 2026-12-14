// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the quad batcher against a list of the clears and quads added, over any run of clips, opacities, clears, quads and frame
/// starts: the runs, read in order, give back every clear and quad with its tile, sampler and clip; each quad has the six corners of
/// its area with its colour faded by the opacity; and two runs next to each other never share a tile, sampler and clip.
/// </summary>
public sealed class QuadBatcherFuzzTests
{
    /// <summary>The vertices of one quad.</summary>
    private const int QuadVertices = 6;

    /// <summary>The most steps in one run, past the first vertex array's size now and then.</summary>
    private const int MostSteps = 120;

    /// <summary>The largest channel value.</summary>
    private const int ChannelMax = 255;

    /// <summary>The quads of a frame that grows the vertex array past its first size.</summary>
    private const int ManyQuads = 700;

    /// <summary>What a step does.</summary>
    private enum BatchAction
    {
        /// <summary>Adds a quad.</summary>
        Quad = 0,

        /// <summary>Adds a clear.</summary>
        Clear = 1,

        /// <summary>Sets the clip.</summary>
        Clip = 2,

        /// <summary>Lets quads reach the whole frame again.</summary>
        Unclip = 3,

        /// <summary>Sets the opacity.</summary>
        Opacity = 4,

        /// <summary>Starts a new frame.</summary>
        Reset = 5,
    }

    /// <summary>Gets the tiles a quad may show, few so runs join.</summary>
    private static string?[] Tiles { get; } = [null, new('a', 1), new('b', 1)];

    /// <summary>Gets one step.</summary>
    private static Gen<BatchStep> Steps { get; } = Gen.Select(
        Gen.Frequency((QuadVertices, Gen.Const(BatchAction.Quad)), (1, Gen.Enum<BatchAction>())),
        Gen.Int[0, Tiles.Length - 1],
        Gen.Bool,
        Gen.Select(Gen.Int[-10, 50], Gen.Int[-10, 50], Gen.Int[-5, 40], Gen.Int[-5, 40], static (x, y, width, height) => new LayoutRect(x, y, width, height)),
        Gen.UInt,
        Gen.Frequency((FuzzCounts.Common, Gen.Double[-0.5, 1.5]), (FuzzCounts.Rare, Gen.OneOf(double.NaN, 0D, 1D, double.PositiveInfinity))),
        static (action, tile, smooth, area, argb, opacity) => new BatchStep(action, Tiles[tile], smooth, area, argb, opacity));

    /// <summary>Gets runs of steps: short ones of any steps, and now and then long frames with no new frame between their quads.</summary>
    private static Gen<BatchStep[]> Sequences { get; } = Gen.Frequency(
        (FuzzCounts.Common, Steps.Array[0, MostSteps]),
        (FuzzCounts.Rare, Steps.Where(static step => step.Action != BatchAction.Reset).Array[ManyQuads + MostSteps, ManyQuads + ManyQuads]));

    /// <summary>Verifies the batcher's runs and vertices match the model after any run of steps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_GiveBackWhatWasAdded()
    {
        var checkedCases = 0;
        Sequences.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var batcher = new QuadBatcher<string>();
                var added = new List<Added>();
                LayoutRect? clip = null;
                var opacity = ChannelMax;
                foreach (var step in steps)
                {
                    Apply(batcher, step);
                    switch (step.Action)
                    {
                        case BatchAction.Quad:
                        {
                            added.Add(new(false, step.Tile, step.Smooth, clip, step.Area, VertexColour(step.Argb, opacity)));
                            break;
                        }

                        case BatchAction.Clear:
                        {
                            added.Add(new(true, null, false, null, default, step.Argb));
                            break;
                        }

                        case BatchAction.Clip:
                        {
                            clip = step.Area;
                            break;
                        }

                        case BatchAction.Unclip:
                        {
                            clip = null;
                            break;
                        }

                        case BatchAction.Opacity:
                        {
                            opacity = double.IsNaN(step.Opacity) ? 0 : (int)Math.Round(Math.Clamp(step.Opacity, 0, 1) * ChannelMax);
                            break;
                        }

                        default:
                        {
                            added.Clear();
                            clip = null;
                            opacity = ChannelMax;
                            break;
                        }
                    }
                }

                return Matches(batcher, added);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs one step on the batcher.</summary>
    /// <param name="batcher">The batcher.</param>
    /// <param name="step">The step.</param>
    private static void Apply(QuadBatcher<string> batcher, in BatchStep step)
    {
        switch (step.Action)
        {
            case BatchAction.Quad:
            {
                batcher.AddQuad(step.Tile, step.Smooth, step.Area, step.Argb);
                break;
            }

            case BatchAction.Clear:
            {
                batcher.AddClear(step.Argb);
                break;
            }

            case BatchAction.Clip:
            {
                batcher.SetClip(step.Area);
                break;
            }

            case BatchAction.Unclip:
            {
                batcher.ClearClip();
                break;
            }

            case BatchAction.Opacity:
            {
                batcher.SetOpacity(step.Opacity);
                break;
            }

            default:
            {
                batcher.Reset();
                break;
            }
        }
    }

    /// <summary>Reads the batcher's runs back into clears and quads and compares them with what was added.</summary>
    /// <param name="batcher">The batcher.</param>
    /// <param name="added">What was added, in order.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Matches(QuadBatcher<string> batcher, List<Added> added)
    {
        var vertices = batcher.Vertices;
        var batches = batcher.Batches;
        var next = 0;
        var vertex = 0;
        for (var index = 0; index < batches.Length; index++)
        {
            var batch = batches[index];
            var joinsTheOneBefore = index > 0 && !batch.IsClear && !batches[index - 1].IsClear && Joinable(batches[index - 1], batch);
            if (batch.First != vertex || joinsTheOneBefore || !Reads(batch, vertices, added, ref next, ref vertex))
            {
                return false;
            }
        }

        return next == added.Count && vertex == vertices.Length;
    }

    /// <summary>Reads one run's clear or quads, checking each against what was added next.</summary>
    /// <param name="batch">The run.</param>
    /// <param name="vertices">Every vertex of the frame.</param>
    /// <param name="added">What was added, in order.</param>
    /// <param name="next">The next thing added to read, moved past what the run holds.</param>
    /// <param name="vertex">The next vertex to read, moved past the run's.</param>
    /// <returns><see langword="true"/> when the run holds what was added.</returns>
    private static bool Reads(in QuadBatch<string> batch, ReadOnlySpan<QuadVertex> vertices, List<Added> added, ref int next, ref int vertex)
    {
        if (batch.IsClear)
        {
            var clear = batch.Count == 0 && next < added.Count && added[next] == new Added(true, null, false, null, default, batch.Color);
            next++;
            return clear;
        }

        for (var quad = 0; quad < batch.Count / QuadVertices; quad++)
        {
            if (next >= added.Count || !SameQuad(added[next], batch, vertices.Slice(vertex, QuadVertices)))
            {
                return false;
            }

            next++;
            vertex += QuadVertices;
        }

        return true;
    }

    /// <summary>Tells whether two runs could have been one.</summary>
    /// <param name="before">The earlier run.</param>
    /// <param name="after">The later run.</param>
    /// <returns><see langword="true"/> when they share a tile, sampler and clip.</returns>
    private static bool Joinable(in QuadBatch<string> before, in QuadBatch<string> after) =>
        ReferenceEquals(before.Tile, after.Tile) && before.Smooth == after.Smooth && before.Clip == after.Clip;

    /// <summary>Tells whether a run's quad is the one added.</summary>
    /// <param name="added">The quad added.</param>
    /// <param name="batch">The run it is in.</param>
    /// <param name="corners">Its six vertices.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool SameQuad(in Added added, in QuadBatch<string> batch, ReadOnlySpan<QuadVertex> corners)
    {
        var left = (float)added.Area.X;
        var top = (float)added.Area.Y;
        var right = (float)(added.Area.X + added.Area.Width);
        var bottom = (float)(added.Area.Y + added.Area.Height);
        ReadOnlySpan<QuadVertex> expected =
        [
            new(left, top, 0, 0, added.Colour), new(right, top, 1, 0, added.Colour), new(left, bottom, 0, 1, added.Colour),
            new(right, top, 1, 0, added.Colour), new(right, bottom, 1, 1, added.Colour), new(left, bottom, 0, 1, added.Colour),
        ];
        return !added.IsClear && ReferenceEquals(added.Tile, batch.Tile) && added.Smooth == batch.Smooth && added.Clip == batch.Clip && corners.SequenceEqual(expected);
    }

    /// <summary>Works out a quad's vertex colour the plain way: alpha scaled by the opacity, premultiplied, with red and blue swapped.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="opacity">The opacity out of 255.</param>
    /// <returns>The vertex colour.</returns>
    private static uint VertexColour(uint argb, int opacity)
    {
        var alpha = (int)Math.Round((int)(argb >> 24) * opacity / (double)ChannelMax);
        var red = (int)Math.Round((int)((argb >> 16) & ChannelMax) * alpha / (double)ChannelMax);
        var green = (int)Math.Round((int)((argb >> 8) & ChannelMax) * alpha / (double)ChannelMax);
        var blue = (int)Math.Round((int)(argb & ChannelMax) * alpha / (double)ChannelMax);
        return ((uint)alpha << 24) | ((uint)blue << 16) | ((uint)green << 8) | (uint)red;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What it does.</param>
    /// <param name="Tile">The tile a quad shows, or <see langword="null"/> for a fill.</param>
    /// <param name="Smooth">Whether the tile is sampled smoothly.</param>
    /// <param name="Area">Where a quad goes, or the clip.</param>
    /// <param name="Argb">The colour.</param>
    /// <param name="Opacity">The opacity.</param>
    private readonly record struct BatchStep(BatchAction Action, string? Tile, bool Smooth, LayoutRect Area, uint Argb, double Opacity);

    /// <summary>A clear or quad as the model holds it.</summary>
    /// <param name="IsClear">Whether it is a clear.</param>
    /// <param name="Tile">The tile, or <see langword="null"/>.</param>
    /// <param name="Smooth">Whether the tile is sampled smoothly.</param>
    /// <param name="Clip">The clip in force, or <see langword="null"/>.</param>
    /// <param name="Area">Where the quad goes.</param>
    /// <param name="Colour">The quad's vertex colour, or the clear's colour.</param>
    private readonly record struct Added(bool IsClear, string? Tile, bool Smooth, LayoutRect? Clip, LayoutRect Area, uint Colour);
}
