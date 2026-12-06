// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws the up and down arrows at the end of a number box, one over the other, parted from the text by a line.</summary>
public static class StepperPainter
{
    /// <summary>The parts of the control height the stepper is wide.</summary>
    private const double WidthShare = 0.8;

    /// <summary>Gets the stepper's width.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The width in device pixels.</returns>
    public static double Width(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Math.Round(look.Metrics.ControlHeight * WidthShare);
    }

    /// <summary>Gets the stepper's box at the end of a box.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The number box.</param>
    /// <returns>The stepper.</returns>
    public static LayoutRect Bounds(ControlLook look, in LayoutRect bounds)
    {
        var width = Width(look);
        return new(bounds.Right - width, bounds.Y, width, bounds.Height);
    }

    /// <summary>Gets which arrow a point is on: 1 for up, -1 for down, 0 off the stepper.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The number box.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The direction.</returns>
    public static int DirectionAt(ControlLook look, in LayoutRect bounds, double x, double y)
    {
        var stepper = Bounds(look, bounds);
        if (!stepper.Contains(x, y))
        {
            return 0;
        }

        return y < stepper.Y + (stepper.Height * Ink.Half) ? 1 : -1;
    }

    /// <summary>Draws the stepper.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The number box.</param>
    /// <param name="state">The box's state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var stepper = Bounds(look, bounds);
        var view = look.Palette.View;
        var ink = Shades.Has(state, ControlState.Disabled) ? view.InactiveForeground : view.Foreground;
        var line = look.Metrics.Line;
        pass.FillRect(new(stepper.X, stepper.Y + line, line, Math.Max(0, stepper.Height - line - line)), Shades.Separator(view));
        var half = stepper.Height * Ink.Half;
        var glyph = Math.Min(look.Metrics.IconSize, half);
        ShapePainter.Glyph(pass, look.Shapes, GlyphKind.ChevronUp, Centred(stepper.X, stepper.Y, stepper.Width, half, glyph), ink);
        ShapePainter.Glyph(pass, look.Shapes, GlyphKind.ChevronDown, Centred(stepper.X, stepper.Y + half, stepper.Width, half, glyph), ink);
    }

    /// <summary>Gets a square centred in an area.</summary>
    /// <param name="x">The area's left.</param>
    /// <param name="y">The area's top.</param>
    /// <param name="width">The area's width.</param>
    /// <param name="height">The area's height.</param>
    /// <param name="side">The square's side.</param>
    /// <returns>The square.</returns>
    private static LayoutRect Centred(double x, double y, double width, double height, double side) =>
        new(Math.Round(x + ((width - side) * Ink.Half)), Math.Round(y + ((height - side) * Ink.Half)), side, side);
}
