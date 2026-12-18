// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a <see cref="Shape"/>'s ellipse or line into the pixels of a surface.</summary>
public static class ShapeRaster
{
    /// <summary>The least a radius is, so a very thin ellipse still shows.</summary>
    private const float LeastRadius = 0.5F;

    /// <summary>Half, for finding middles and half-widths.</summary>
    private const float Half = 0.5F;

    /// <summary>Writes an ellipse or a line into a surface's pixels.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <returns><see langword="true"/> once written.</returns>
    public static bool Write(RenderTarget target, in ShapeInk ink)
    {
        ArgumentNullException.ThrowIfNull(ink.Path);
        ArgumentNullException.ThrowIfNull(ink.Outline);
        RenderTargetShapes.Clear(target);
        var size = new Vector2(target.Width, target.Height);
        var outline = ShapePainter.Visible(ink.Stroke) && ink.Width > 0;
        if (ink.Kind == ShapeKind.Line)
        {
            Line(target, ink, size);
            return true;
        }

        var inset = outline ? ink.Width * Half : 0F;
        var centre = size * Half;
        var radii = new Vector2(MathF.Max((size.X * Half) - inset, LeastRadius), MathF.Max((size.Y * Half) - inset, LeastRadius));
        ink.Path.Clear();
        _ = ink.Path.AddEllipse(centre, radii);
        if (ShapePainter.Visible(ink.Fill))
        {
            RenderTargetShapes.Fill(target, ink.Path, ink.Fill, ImageFillRule.NonZero);
        }

        if (outline)
        {
            ink.Outline.Clear();
            var pen = new ImageStroke(ink.Width, ImageLineCap.Round, ImageLineJoin.Round);
            ImageStrokes.Outline(ink.Path, pen, ink.Outline);
            RenderTargetShapes.Fill(target, ink.Outline, ink.Stroke, ImageFillRule.NonZero);
        }

        return true;
    }

    /// <summary>Draws a line from the top left corner to the bottom right, drawn at least one pixel thick.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <param name="size">The surface's width and height.</param>
    private static void Line(RenderTarget target, in ShapeInk ink, Vector2 size)
    {
        if (!ShapePainter.Visible(ink.Stroke))
        {
            return;
        }

        var width = MathF.Max(ink.Width, 1);
        var inset = new Vector2(width * Half);
        ReadOnlySpan<Vector2> ends = [inset, Vector2.Max(size - inset, inset)];
        ink.Path.Clear();
        ImageStrokes.Outline(ends, closed: false, new(width, ImageLineCap.Round, ImageLineJoin.Round), ink.Path);
        RenderTargetShapes.Fill(target, ink.Path, ink.Stroke, ImageFillRule.NonZero);
    }
}
