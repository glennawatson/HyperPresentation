// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Draws a glyph: line segments of round-capped strokes on a unit square, or a dot, anti-aliased by each pixel's distance from the
/// nearest stroke. The strokes follow the shapes of Breeze's own marks.
/// </summary>
internal static class GlyphRaster
{
    /// <summary>The numbers of one segment: two points.</summary>
    private const int SegmentNumbers = 4;

    /// <summary>The place of the end point's x in a segment.</summary>
    private const int EndX = 2;

    /// <summary>The place of the end point's y in a segment.</summary>
    private const int EndY = 3;

    /// <summary>The numbers of one run: the first segment and the count.</summary>
    private const int RunNumbers = 2;

    /// <summary>The radius of a dot, as a share of the tile.</summary>
    private const double DotRadius = 0.28;

    /// <summary>The middle of the unit square.</summary>
    private const double Middle = 0.5;

    /// <summary>Gets the strokes of every glyph, a run of segments each, as x1, y1, x2, y2 on the unit square.</summary>
    private static double[] Segments { get; } =
    [
        0.20, 0.52, 0.42, 0.74, 0.42, 0.74, 0.80, 0.30, // Check
        0.25, 0.50, 0.75, 0.50, // Dash
        0.25, 0.38, 0.50, 0.63, 0.50, 0.63, 0.75, 0.38, // ChevronDown
        0.25, 0.62, 0.50, 0.37, 0.50, 0.37, 0.75, 0.62, // ChevronUp
        0.62, 0.25, 0.37, 0.50, 0.37, 0.50, 0.62, 0.75, // ChevronLeft
        0.38, 0.25, 0.63, 0.50, 0.63, 0.50, 0.38, 0.75, // ChevronRight
        0.28, 0.28, 0.72, 0.72, 0.72, 0.28, 0.28, 0.72, // Close
        0.50, 0.22, 0.50, 0.78, 0.22, 0.50, 0.78, 0.50, // Plus
        0.22, 0.50, 0.78, 0.50, // Minus
    ];

    /// <summary>Gets the first segment and the segment count of each glyph, by <see cref="GlyphKind"/>; the dot has none.</summary>
    private static int[] Runs { get; } = [0, 2, 2, 1, 3, 2, 5, 2, 7, 2, 9, 2, 11, 2, 0, 0, 13, 2, 15, 1];

    /// <summary>Writes the glyph.</summary>
    /// <param name="target">The tile, <see cref="GlyphKey.Size"/> pixels square.</param>
    /// <param name="key">The glyph.</param>
    /// <returns><see langword="true"/>, as the tile always holds the glyph.</returns>
    internal static bool Write(RenderTarget target, in GlyphKey key)
    {
        var size = (double)key.Size;
        var half = Math.Max(1, key.Stroke) * Ink.Half;
        for (var y = 0; y < target.Height; y++)
        {
            var row = target.Pixels.Slice(y * target.Stride, target.Width * Ink.PixelBytes);
            for (var x = 0; x < target.Width; x++)
            {
                var inside = Inside(key.Kind, (x + Ink.Half) / size, (y + Ink.Half) / size, half / size) * size;
                Ink.Put(row.Slice(x * Ink.PixelBytes, Ink.PixelBytes), key.Color, Ink.Coverage(inside));
            }
        }

        return true;
    }

    /// <summary>Gets how far a point lies inside a glyph's ink, negative outside; a kind with no strokes, such as none or an undefined value, has no ink.</summary>
    /// <param name="kind">The glyph.</param>
    /// <param name="x">The point's x on the unit square.</param>
    /// <param name="y">The point's y on the unit square.</param>
    /// <param name="half">Half the stroke width on the unit square.</param>
    /// <returns>The signed distance on the unit square.</returns>
    internal static double Inside(GlyphKind kind, double x, double y, double half) => kind switch
    {
        GlyphKind.Dot => DotRadius - Distance(x, y, Middle, Middle),
        >= GlyphKind.Check and <= GlyphKind.Minus => half - NearestStroke(kind, x, y),
        _ => -1,
    };

    /// <summary>Gets the distance from a point to the nearest stroke of a glyph.</summary>
    /// <param name="kind">The glyph.</param>
    /// <param name="x">The point's x on the unit square.</param>
    /// <param name="y">The point's y on the unit square.</param>
    /// <returns>The distance on the unit square.</returns>
    private static double NearestStroke(GlyphKind kind, double x, double y)
    {
        var run = (int)kind * RunNumbers;
        var first = Runs[run];
        var count = Runs[run + 1];
        var nearest = double.MaxValue;
        for (var i = first; i < first + count; i++)
        {
            var s = i * SegmentNumbers;
            nearest = Math.Min(nearest, ToSegment(x, y, Segments[s], Segments[s + 1], Segments[s + EndX], Segments[s + EndY]));
        }

        return nearest;
    }

    /// <summary>Gets the distance from a point to a segment.</summary>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <param name="x1">The segment's start x.</param>
    /// <param name="y1">The segment's start y.</param>
    /// <param name="x2">The segment's end x.</param>
    /// <param name="y2">The segment's end y.</param>
    /// <returns>The distance.</returns>
    private static double ToSegment(double x, double y, double x1, double y1, double x2, double y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;

        // Every stroke in the table has two different ends, so its squared length is never zero.
        var t = Math.Clamp((((x - x1) * dx) + ((y - y1) * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
        return Distance(x, y, x1 + (t * dx), y1 + (t * dy));
    }

    /// <summary>Gets the distance between two points.</summary>
    /// <param name="x1">The first x.</param>
    /// <param name="y1">The first y.</param>
    /// <param name="x2">The second x.</param>
    /// <param name="y2">The second y.</param>
    /// <returns>The distance.</returns>
    private static double Distance(double x1, double y1, double x2, double y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
