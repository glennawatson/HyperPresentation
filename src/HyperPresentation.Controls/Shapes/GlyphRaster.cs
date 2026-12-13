// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Draws a glyph: line segments of round-capped strokes on a unit square, or a dot. The strokes follow the shapes of Breeze's own
/// marks.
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

    /// <summary>The ends of one segment.</summary>
    private const int SegmentEnds = 2;

    /// <summary>The radius of a dot, as a share of the tile.</summary>
    private const float DotRadius = 0.28F;

    /// <summary>The middle of the unit square.</summary>
    private const float Middle = 0.5F;

    /// <summary>The points of a star: five tips and the five corners between them.</summary>
    private const int StarPoints = 10;

    /// <summary>How far a star's tips reach from its centre, as a share of the tile.</summary>
    private const float StarOuter = 0.42F;

    /// <summary>How far the corners between a star's tips sit from its centre, as a share of the tile.</summary>
    private const float StarInner = 0.18F;

    /// <summary>How far down a star's centre sits, as a share of the tile, so its five tips look centred.</summary>
    private const float StarCentre = 0.53F;

    /// <summary>Gets the strokes of every glyph, a run of segments each, as x1, y1, x2, y2 on the unit square.</summary>
    private static float[] Segments { get; } =
    [
        0.20F, 0.52F, 0.42F, 0.74F, 0.42F, 0.74F, 0.80F, 0.30F, // Check
        0.25F, 0.50F, 0.75F, 0.50F, // Dash
        0.25F, 0.38F, 0.50F, 0.63F, 0.50F, 0.63F, 0.75F, 0.38F, // ChevronDown
        0.25F, 0.62F, 0.50F, 0.37F, 0.50F, 0.37F, 0.75F, 0.62F, // ChevronUp
        0.62F, 0.25F, 0.37F, 0.50F, 0.37F, 0.50F, 0.62F, 0.75F, // ChevronLeft
        0.38F, 0.25F, 0.63F, 0.50F, 0.63F, 0.50F, 0.38F, 0.75F, // ChevronRight
        0.28F, 0.28F, 0.72F, 0.72F, 0.72F, 0.28F, 0.28F, 0.72F, // Close
        0.50F, 0.22F, 0.50F, 0.78F, 0.22F, 0.50F, 0.78F, 0.50F, // Plus
        0.22F, 0.50F, 0.78F, 0.50F, // Minus
    ];

    /// <summary>Gets the first segment and the segment count of each glyph, by <see cref="GlyphKind"/>; the dot has none.</summary>
    private static int[] Runs { get; } = [0, 2, 2, 1, 3, 2, 5, 2, 7, 2, 9, 2, 11, 2, 0, 0, 13, 2, 15, 1];

    /// <summary>Writes the glyph.</summary>
    /// <param name="target">The tile, <see cref="GlyphKey.Size"/> pixels square.</param>
    /// <param name="key">The glyph.</param>
    /// <returns><see langword="true"/>, as the tile always holds the glyph.</returns>
    internal static bool Write(RenderTarget target, in GlyphKey key)
    {
        RenderTargetShapes.Clear(target);
        var path = new ImagePath();
        Outline(key.Kind, key.Size, Math.Max(1, key.Stroke), path);

        // The strokes of one glyph overlap where they meet, and the non-zero rule fills the overlap once.
        RenderTargetShapes.Fill(target, path, key.Color, key.Kind == GlyphKind.CircleMask ? ImageFillRule.EvenOdd : ImageFillRule.NonZero);
        return true;
    }

    /// <summary>Adds the outline of a glyph's ink to a path; a kind with no strokes, such as none or an undefined value, adds nothing.</summary>
    /// <param name="kind">The glyph.</param>
    /// <param name="size">The side of the glyph's square in pixels.</param>
    /// <param name="width">The stroke width in pixels.</param>
    /// <param name="path">The path the outline is added to.</param>
    internal static void Outline(GlyphKind kind, float size, float width, ImagePath path)
    {
        if (kind == GlyphKind.Dot)
        {
            _ = path.AddEllipse(new(Middle * size, Middle * size), new(DotRadius * size, DotRadius * size));
            return;
        }

        if (kind is GlyphKind.Star or GlyphKind.StarOutline)
        {
            Star(kind == GlyphKind.Star, size, width, path);
            return;
        }

        if (kind == GlyphKind.CircleMask)
        {
            // The even-odd rule leaves the square's corners outside the circle.
            ReadOnlySpan<Vector2> square = [Vector2.Zero, new(size, 0), new(size, size), new(0, size)];
            _ = path.AddPolygon(square);
            _ = path.AddEllipse(new(Middle * size, Middle * size), new(Middle * size, Middle * size));
            return;
        }

        if (kind is < GlyphKind.Check or > GlyphKind.Minus)
        {
            return;
        }

        var stroke = new ImageStroke(width, ImageLineCap.Round, ImageLineJoin.Round);
        var run = (int)kind * RunNumbers;
        Span<Vector2> ends = stackalloc Vector2[SegmentEnds];
        for (var i = Runs[run]; i < Runs[run] + Runs[run + 1]; i++)
        {
            var s = i * SegmentNumbers;
            ends[0] = new(Segments[s] * size, Segments[s + 1] * size);
            ends[1] = new(Segments[s + EndX] * size, Segments[s + EndY] * size);
            ImageStrokes.Outline(ends, closed: false, stroke, path);
        }
    }

    /// <summary>Adds a five-pointed star, its first tip straight up: filled, or as a closed stroke.</summary>
    /// <param name="filled">Whether the star is filled.</param>
    /// <param name="size">The side of the glyph's square in pixels.</param>
    /// <param name="width">The stroke width in pixels, for an outline.</param>
    /// <param name="path">The path the star is added to.</param>
    internal static void Star(bool filled, float size, float width, ImagePath path)
    {
        Span<Vector2> points = stackalloc Vector2[StarPoints];
        for (var i = 0; i < StarPoints; i++)
        {
            var reach = (i & 1) == 0 ? StarOuter : StarInner;
            var angle = (MathF.Tau * i / StarPoints) - (MathF.PI * Middle);
            points[i] = new((Middle + (reach * MathF.Cos(angle))) * size, (StarCentre + (reach * MathF.Sin(angle))) * size);
        }

        if (filled)
        {
            _ = path.AddPolygon(points);
            return;
        }

        ImageStrokes.Outline(points, closed: true, new(width, ImageLineCap.Round, ImageLineJoin.Round), path);
    }
}
