// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the CPU blit, including sources wider than a 16.16 position holds in 32 bits, against plain per-pixel walks.</summary>
public sealed class CpuBlitFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most pixels in a side of a small source.</summary>
    private const int MostPixels = 40;

    /// <summary>The halves of a pixel, for working with pixel centres in whole numbers.</summary>
    private const long Halves = 2;

    /// <summary>The narrowest source whose 16.16 positions walk past what 32 bits hold.</summary>
    private const int WideSource = 1 << 15;

    /// <summary>The widest source tried, about twice the narrowest that walks past 32 bits.</summary>
    private const int WidestSource = 70_000;

    /// <summary>The most rows in a source wider than 32 bit positions hold, which keeps each case small.</summary>
    private const int WideSourceRows = 3;

    /// <summary>The most pixels in a drawn side.</summary>
    private const int MostDrawn = 40;

    /// <summary>The frame's width, wider than any drawn rectangle so some of the frame is never drawn on.</summary>
    private const int FrameWidth = 48;

    /// <summary>How far outside the frame a drawn rectangle may start.</summary>
    private const int Overhang = 8;

    /// <summary>The alpha byte of an opaque pixel.</summary>
    private const uint OpaqueAlpha = 0xFF000000;

    /// <summary>The shift that puts a source row above the column in a labelled pixel, past the widest source's columns.</summary>
    private const int RowShift = 20;

    /// <summary>A frame pixel no draw of an opaque source writes, as its alpha is not opaque.</summary>
    private const uint Untouched = 0x12345678;

    /// <summary>
    /// Gets a draw: half the time a small source, otherwise one wider than 16.16 positions hold in 32 bits, either drawn into a
    /// rectangle of up to 40 pixels a side that may start outside the frame.
    /// </summary>
    private static Gen<DrawRequestCase> DrawCase { get; } =
        from wide in Gen.Bool
        from sourceWidth in wide ? Gen.Int[WideSource, WidestSource] : Gen.Int[1, MostPixels]
        from sourceHeight in Gen.Int[1, wide ? WideSourceRows : MostPixels]
        from targetWidth in Gen.Int[1, MostDrawn]
        from targetHeight in Gen.Int[1, MostDrawn]
        from x in Gen.Int[-Overhang, Overhang]
        from opaque in Gen.Bool
        select new DrawRequestCase(sourceWidth, sourceHeight, targetWidth, targetHeight, x, opaque);

    /// <summary>
    /// Verifies that drawing any source, including ones wider than a 16.16 position holds in 32 bits, picks for each frame pixel the
    /// source pixel a plain 64 bit walk picks, and leaves the frame outside the drawn rectangle alone, blended or not.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DrawNearest_AnySource_PicksThePixelsAPlainWalkPicks()
    {
        var checkedDraws = 0;
        DrawCase.Sample(
            draw =>
            {
                _ = Interlocked.Increment(ref checkedDraws);
                var frame = Draw(draw, Labelled(draw), smooth: false);
                for (var y = 0; y < draw.TargetHeight; y++)
                {
                    for (var x = 0; x < FrameWidth; x++)
                    {
                        var k = x - draw.X;
                        var expected = k < 0 || k >= draw.TargetWidth ? Untouched : Label(Nearest(y, draw.SourceHeight, draw.TargetHeight), Nearest(k, draw.SourceWidth, draw.TargetWidth));
                        if (frame[(y * FrameWidth) + x] != expected)
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations,
            print: static draw => draw.ToString());

        await Assert.That(checkedDraws).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that smoothly drawing a flat source of any size, including one wider than a 16.16 position holds in 32 bits, gives
    /// its colour over the whole drawn rectangle and nothing outside it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DrawSmooth_FlatSource_GivesItsColour()
    {
        var checkedDraws = 0;
        Gen.Select(DrawCase, Gen.UInt).Sample(
            (draw, colour) =>
            {
                _ = Interlocked.Increment(ref checkedDraws);
                var opaque = colour | OpaqueAlpha;
                var frame = Draw(draw, Enumerable.Repeat(opaque, draw.SourceWidth * draw.SourceHeight).ToArray(), smooth: true);
                for (var y = 0; y < draw.TargetHeight; y++)
                {
                    for (var x = 0; x < FrameWidth; x++)
                    {
                        var inside = x >= draw.X && x < draw.X + draw.TargetWidth;
                        if (frame[(y * FrameWidth) + x] != (inside ? opaque : Untouched))
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations,
            print: static fuzz => $"{fuzz.Item1} colour {fuzz.Item2:X8}");

        await Assert.That(checkedDraws).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that a clipped draw writes, inside the clip, exactly what the unclipped draw writes, and leaves every frame pixel
    /// outside the clip alone, for any clip including empty ones and ones reaching past the frame.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnyClip_WritesOnlyInsideIt()
    {
        var checkedDraws = 0;
        var clips = Gen.Select(Gen.Int[-Overhang, FrameWidth], Gen.Int[-Overhang, MostDrawn], Gen.Int[-1, FrameWidth], Gen.Int[-1, MostDrawn]);
        Gen.Select(DrawCase, Gen.Bool, clips).Sample(
            (draw, smooth, clip) =>
            {
                _ = Interlocked.Increment(ref checkedDraws);
                var area = new PixelClip(clip.Item1, clip.Item2, clip.Item1 + clip.Item3, clip.Item2 + clip.Item4);
                var whole = Draw(draw, Labelled(draw), smooth);
                var clipped = Draw(draw, Labelled(draw), smooth, area);
                for (var y = 0; y < draw.TargetHeight; y++)
                {
                    for (var x = 0; x < FrameWidth; x++)
                    {
                        var inside = x >= area.Left && x < area.Right && y >= area.Top && y < area.Bottom;
                        var at = (y * FrameWidth) + x;
                        if (clipped[at] != (inside ? whole[at] : Untouched))
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations,
            print: static fuzz => $"{fuzz.Item1} smooth {fuzz.Item2} clip {fuzz.Item3}");

        await Assert.That(checkedDraws).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Picks the source pixel under the centre of a destination pixel, taking the later one where the centre falls between two.</summary>
    /// <param name="index">The destination pixel, counted from the start of the drawn rectangle.</param>
    /// <param name="sourceLength">The source length.</param>
    /// <param name="targetLength">The drawn length.</param>
    /// <returns>The source pixel.</returns>
    private static int Nearest(int index, int sourceLength, int targetLength) =>
        (int)((((Halves * index) + 1) * sourceLength) / (Halves * targetLength));

    /// <summary>Gives each source pixel an opaque colour that names its row and column.</summary>
    /// <param name="draw">The case.</param>
    /// <returns>The source pixels.</returns>
    private static uint[] Labelled(DrawRequestCase draw)
    {
        var pixels = new uint[draw.SourceWidth * draw.SourceHeight];
        for (var y = 0; y < draw.SourceHeight; y++)
        {
            for (var x = 0; x < draw.SourceWidth; x++)
            {
                pixels[(y * draw.SourceWidth) + x] = Label(y, x);
            }
        }

        return pixels;
    }

    /// <summary>Makes the opaque colour that names a source pixel.</summary>
    /// <param name="row">The source row.</param>
    /// <param name="column">The source column.</param>
    /// <returns>The colour.</returns>
    private static uint Label(int row, int column) => OpaqueAlpha | (uint)(row << RowShift) | (uint)column;

    /// <summary>Draws a case's source into a frame filled with a value the draw never writes.</summary>
    /// <param name="draw">The case.</param>
    /// <param name="pixels">The source pixels.</param>
    /// <param name="smooth">Whether to blend the nearest four pixels.</param>
    /// <param name="clip">The part of the frame that may be written, or <see langword="null"/> for all of it.</param>
    /// <returns>The frame's pixels.</returns>
    private static uint[] Draw(DrawRequestCase draw, uint[] pixels, bool smooth, PixelClip? clip = null)
    {
        var frame = Enumerable.Repeat(Untouched, FrameWidth * draw.TargetHeight).ToArray();
        CpuBlit.Draw(
            MemoryMarshal.AsBytes(frame.AsSpan()),
            new(FrameWidth, draw.TargetHeight, FrameWidth * PixelBytes),
            MemoryMarshal.AsBytes(pixels.AsSpan()),
            new(draw.SourceWidth, draw.SourceHeight, draw.SourceWidth * PixelBytes),
            new(draw.X, 0, draw.TargetWidth, draw.TargetHeight, smooth, draw.Opaque) { Clip = clip });
        return frame;
    }
}
