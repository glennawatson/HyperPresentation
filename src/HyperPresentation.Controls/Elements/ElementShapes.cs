// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and names a <see cref="Shape"/>.</summary>
public static class ElementShapes
{
    /// <summary>Half, the most of a box's short side an outline can take from each edge.</summary>
    private const double Half = 0.5;

    /// <summary>Measures a shape: a square one control high.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    public static ControlSize? Measure(ControlLook look, IElement element) =>
        element is Shape ? new ControlSize(look.Metrics.ControlHeight, look.Metrics.ControlHeight) : null;

    /// <summary>Draws a shape: a rectangle from the cached corners, an ellipse or a line from a picture drawn for its size and colours.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a shape.</returns>
    public static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        if (element is not Shape shape)
        {
            return false;
        }

        var colors = ColorsOf(look, shape, Shades.Has(state, ControlState.Disabled));
        if (shape.Kind is ShapeKind.Ellipse or ShapeKind.Line)
        {
            Picture(pass, look, shape, colors);
        }
        else
        {
            Rectangle(pass, look, shape, colors);
        }

        return true;
    }

    /// <summary>Gets the role of a shape: an image when it has a description, nothing when it is decoration.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    public static AccessibleRole? RoleOf(IElement element) => element is Shape { Description.Length: > 0 } ? AccessibleRole.Image : null;

    /// <summary>Gets the name a reader speaks for a shape: its description.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind or a shape with no description.</returns>
    public static string? NameOf(IElement element) => element is Shape { Description.Length: > 0 } shape ? shape.Description : null;

    /// <summary>Gets the colours a shape is drawn in: its own, else the look's accent and outline, faded when it is disabled.</summary>
    /// <param name="look">The look.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="disabled">Whether the shape is disabled.</param>
    /// <returns>The colours.</returns>
    private static ShapeColors ColorsOf(ControlLook look, Shape shape, bool disabled)
    {
        var fill = shape.Fill == 0 ? look.Palette.Accent : shape.Fill;
        var stroke = shape.Stroke == 0 ? Shades.Button(look, ControlState.None).Outline : shape.Stroke;
        var window = look.Palette.Window.Background;
        return disabled ? new(Shades.Fade(fill, window), Shades.Fade(stroke, window)) : new(fill, stroke);
    }

    /// <summary>Draws a rectangle or rounded rectangle from the cached corners.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="colors">The colours.</param>
    private static void Rectangle(IFramePass pass, ControlLook look, Shape shape, ShapeColors colors)
    {
        var bounds = shape.Bounds;
        var line = (int)Math.Round(Math.Min(shape.StrokeWidth, Math.Max(0, Math.Min(bounds.Width, bounds.Height) * Half)));
        var radius = shape.Kind == ShapeKind.RoundedRectangle ? RadiusOf(look, shape) : 0;
        var border = line > 0 && ShapePainter.Visible(colors.Stroke) ? colors.Stroke : 0;
        ShapePainter.Box(pass, look.Shapes, bounds, radius, ShapePainter.Visible(colors.Fill) ? colors.Fill : 0, border, line);
    }

    /// <summary>Gets a rounded rectangle's radius: its own, else the look's.</summary>
    /// <param name="look">The look.</param>
    /// <param name="shape">The shape.</param>
    /// <returns>The radius, no more than the shape has room for.</returns>
    private static int RadiusOf(ControlLook look, Shape shape)
    {
        var most = Math.Min(shape.Bounds.Width, shape.Bounds.Height) * Half;
        return double.IsNaN(shape.CornerRadius) ? look.Metrics.Radius : (int)Math.Round(Math.Min(shape.CornerRadius, most));
    }

    /// <summary>Shows the picture of an ellipse or a line, drawing it first when its size, settings or colours changed.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="colors">The colours.</param>
    private static void Picture(IFramePass pass, ControlLook look, Shape shape, ShapeColors colors)
    {
        var bounds = shape.Bounds;
        var width = RasterSlot.PixelsOf(bounds.Width);
        var height = RasterSlot.PixelsOf(bounds.Height);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var raster = shape.Raster;
        var surface = raster.Prepare(look.Shapes.Surfaces, width, height, shape.Version, (uint)HashCode.Combine(colors.Fill, colors.Stroke), out var stale);
        if (stale)
        {
            var pen = (float)Math.Min(shape.StrokeWidth, Math.Max(width, height));
            _ = surface.Write(new ShapeInk(shape.Kind, colors.Fill, colors.Stroke, pen, raster.Path, raster.Outline), ShapeRaster.Write);
        }

        pass.DrawSurface(surface, new(bounds.X, bounds.Y, width, height), false);
    }
}
