// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Text;

namespace HyperPresentation.BrowserRun;

/// <summary>Checks that the page fills outlines as the program's own fill does, since text in a page is filled by the page.</summary>
internal static class OutlineChecks
{
    /// <summary>The side of the coverage the square is filled into.</summary>
    private const int Side = 8;

    /// <summary>Where the square starts, each way.</summary>
    private const float From = 2;

    /// <summary>Where the square ends, each way.</summary>
    private const float To = 6;

    /// <summary>The first column and row the square covers.</summary>
    private const int First = 2;

    /// <summary>A column and row inside the square.</summary>
    private const int Inside = 3;

    /// <summary>The first column and row past the square, which it covers once it is moved by a pixel.</summary>
    private const int Past = 6;

    /// <summary>Half coverage.</summary>
    private const int HalfLevel = byte.MaxValue / 2;

    /// <summary>The pixels the square covers whole.</summary>
    private const int Covered = 16;

    /// <summary>A side larger than the canvas the page starts with, so the page has to make a larger one.</summary>
    private const int Large = 100;

    /// <summary>How far a pixel that is half covered may be from half, since browsers round differently.</summary>
    private const int HalfTolerance = 3;

    /// <summary>The text size the label is drawn at.</summary>
    private const int TextSize = 16;

    /// <summary>The share by which the ink of the page's fill may differ from the ink of the program's.</summary>
    private const double InkTolerance = 0.04;

    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The square's four edges, clockwise.</summary>
    private static readonly float[] Square = [From, From, To, From, To, From, To, To, To, To, From, To, From, To, From, From];

    /// <summary>Fills a square whole, moved, on half pixels and large, then draws a label with the page's fill and the program's.</summary>
    /// <returns>A task that completes when the checks have run.</returns>
    internal static Task FillsOutlinesAsync()
    {
        using var filler = new PageCoverageFiller();
        var coverage = new byte[Side * Side];
        Expect.That(filler.TryFill(Square, 0, 0, Side, Side, coverage), "The page should fill an outline.");
        Expect.That(Sum(coverage) == Covered * byte.MaxValue, $"A square of {Covered} pixels should be covered whole, but the coverage adds up to {Sum(coverage)}.");
        Expect.That(coverage[0] == 0 && coverage[At(Inside, Inside)] == byte.MaxValue, "The square should be covered inside and clear outside.");

        _ = filler.TryFill(Square, 1, 1, Side, Side, coverage);
        Expect.That(coverage[At(First, First)] == 0 && coverage[At(Past, Past)] == byte.MaxValue, "A shift should move the square down and right.");

        const float HalfPixel = 0.5F;
        _ = filler.TryFill(Square, HalfPixel, 0, Side, Side, coverage);
        var half = coverage[At(First, Inside)];
        Expect.That(Math.Abs(half - HalfLevel) <= HalfTolerance, $"A pixel half covered should be near half, but is {half}.");

        var large = new byte[Large * Large];
        _ = filler.TryFill(Square, Large - Side, Large - Side, Large, Large, large);
        Expect.That(Sum(large) == Covered * byte.MaxValue, "A fill larger than the page's first canvas should still be whole.");

        var page = InkOf(new WebSurfaceFactory(filler));
        var managed = InkOf(new WebSurfaceFactory());
        Expect.That(managed > 0, "The program's own fill should draw the label.");
        Expect.That(Math.Abs(page - managed) <= managed * InkTolerance, $"The page's fill should ink a label as the program's does, but they ink {page} and {managed}.");
        return Task.CompletedTask;
    }

    /// <summary>Draws a label with the surfaces of a factory and adds up its ink.</summary>
    /// <param name="surfaces">The factory, which fills the label's glyphs when it can.</param>
    /// <returns>The sum of every pixel's alpha.</returns>
    private static long InkOf(IRenderSurfaceFactory surfaces)
    {
        using var runs = new TextRuns(surfaces);
        var run = runs.Get("Save changes", new(TextSize, TextWeight.Normal), Black);
        var ink = 0L;
        _ = run.Surface!.Write(0, (target, in _) =>
        {
            const int PixelBytes = 4;
            for (var at = PixelBytes - 1; at < target.Pixels.Length; at += PixelBytes)
            {
                ink += target.Pixels[at];
            }

            return true;
        });
        return ink;
    }

    /// <summary>Adds up coverage.</summary>
    /// <param name="coverage">The coverage.</param>
    /// <returns>The sum.</returns>
    private static long Sum(ReadOnlySpan<byte> coverage)
    {
        var sum = 0L;
        foreach (var level in coverage)
        {
            sum += level;
        }

        return sum;
    }

    /// <summary>Gets where a pixel is in the small coverage.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The index.</returns>
    private static int At(int x, int y) => (y * Side) + x;
}
