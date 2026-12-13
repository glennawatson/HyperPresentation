// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names an <see cref="InkPad"/>.</summary>
public static class ElementInk
{
    /// <summary>How many of the narrowest button's widths a pad is wide.</summary>
    private const int WidthInButtons = 4;

    /// <summary>How many control heights a pad is high.</summary>
    private const int HeightInControls = 3;

    /// <summary>The longest side of the ink's surface in pixels; ink past it on a larger pad is not drawn.</summary>
    private const int LargestSide = 4096;

    /// <summary>Measures a pad: wide and tall enough to sign in.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(look.Metrics.ButtonMinWidth * WidthInButtons, look.Metrics.ControlHeight * HeightInControls);
    }

    /// <summary>Starts a stroke where the pointer went down.</summary>
    /// <param name="pad">The pad.</param>
    /// <param name="x">The pointer's x in the window.</param>
    /// <param name="y">The pointer's y in the window.</param>
    public static void Press(InkPad pad, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(pad);
        pad.Begin(x - pad.Bounds.X, y - pad.Bounds.Y);
    }

    /// <summary>Carries the stroke on to where the pointer moved.</summary>
    /// <param name="pad">The pad.</param>
    /// <param name="x">The pointer's x in the window.</param>
    /// <param name="y">The pointer's y in the window.</param>
    public static void Drag(InkPad pad, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(pad);
        pad.Extend(Math.Clamp(x - pad.Bounds.X, 0, pad.Bounds.Width), Math.Clamp(y - pad.Bounds.Y, 0, pad.Bounds.Height));
    }

    /// <summary>Draws a pad: a field's frame and the ink inside it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="pad">The pad.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ControlLook look, InkPad pad, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(pad);
        var colors = Shades.View(look, state);
        Frames.Draw(pass, look, pad.Bounds, colors);
        var width = (int)Math.Min(Math.Floor(pad.Bounds.Width), LargestSide);
        var height = (int)Math.Min(Math.Floor(pad.Bounds.Height), LargestSide);
        if (width <= 0 || height <= 0 || (pad.Strokes.Count == 0 && pad.Drawing.IsEmpty))
        {
            return;
        }

        var surface = SurfaceOf(look.Shapes.Surfaces, pad, width, height, colors.Text);
        pass.DrawSurface(surface, new(pad.Bounds.X, pad.Bounds.Y, width, height), false);
    }

    /// <summary>Adds the outline of every stroke, and of the one being drawn, to a path.</summary>
    /// <param name="pad">The pad.</param>
    /// <param name="path">The path, cleared first.</param>
    public static void Outline(InkPad pad, ImagePath path)
    {
        ArgumentNullException.ThrowIfNull(pad);
        ArgumentNullException.ThrowIfNull(path);
        path.Clear();
        var pen = new ImageStroke((float)pad.InkWidth, ImageLineCap.Round, ImageLineJoin.Round);
        foreach (var stroke in pad.Strokes)
        {
            Add(stroke.Points, pen, path);
        }

        Add(pad.Drawing, pen, path);
    }

    /// <summary>Gets the role screen readers give a pad.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    public static AccessibleRole? RoleOf(IElement element) => element is InkPad ? AccessibleRole.Image : null;

    /// <summary>Gets the name screen readers give a pad.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind.</returns>
    public static string? NameOf(IElement element) => element is InkPad pad ? pad.Text : null;

    /// <summary>Adds one stroke's outline to a path: a dot for a tap, a line through the points otherwise.</summary>
    /// <param name="points">The stroke's points.</param>
    /// <param name="pen">The ink.</param>
    /// <param name="path">The path.</param>
    private static void Add(ReadOnlySpan<Vector2> points, ImageStroke pen, ImagePath path)
    {
        if (points.Length == 1)
        {
            var radius = (float)(pen.Width * Ink.Half);
            _ = path.AddEllipse(points[0], new(radius, radius));
            return;
        }

        if (points.Length > 1)
        {
            ImageStrokes.Outline(points, closed: false, pen, path);
        }
    }

    /// <summary>Gets the surface holding the pad's ink, drawing it again when the ink, its colour, the size or the backend changed.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="pad">The pad.</param>
    /// <param name="width">The ink's width in pixels.</param>
    /// <param name="height">The ink's height in pixels.</param>
    /// <param name="color">The ink colour, as 0xAARRGGBB.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface SurfaceOf(IRenderSurfaceFactory maker, InkPad pad, int width, int height, uint color)
    {
        var surface = pad.Surface;
        if (surface is null || !ReferenceEquals(pad.SurfaceMaker, maker) || surface.Width != width || surface.Height != height)
        {
            surface?.Dispose();
            surface = maker.Create(width, height);
            pad.Surface = surface;
            pad.SurfaceMaker = maker;
            pad.SurfaceVersion = -1;
        }

        if (pad.SurfaceVersion != pad.InkVersion || pad.SurfaceColor != color)
        {
            Outline(pad, pad.InkPath);
            _ = surface.Write(new InkFill(pad.InkPath, color), static (target, in fill) => Fill(target, fill));
            pad.SurfaceVersion = pad.InkVersion;
            pad.SurfaceColor = color;
        }

        return surface;
    }

    /// <summary>Fills a surface's pixels with the ink.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="fill">The ink's outline and colour.</param>
    /// <returns><see langword="true"/> once written.</returns>
    private static bool Fill(RenderTarget target, InkFill fill)
    {
        RenderTargetShapes.Clear(target);

        // Where strokes cross, the non-zero rule fills the overlap once.
        RenderTargetShapes.Fill(target, fill.Path, fill.Color, ImageFillRule.NonZero);
        return true;
    }
}
