// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws check boxes and radio buttons as Breeze does: an outlined box or circle on the view colours that fills with the
/// accent when checked and carries a tick, a bar for a mixed state, or a dot, with the label after it.
/// </summary>
public static class CheckPainter
{
    /// <summary>The parts of the box's side the mark inside is inset by.</summary>
    private const int MarkInsetParts = 6;

    /// <summary>Measures a check box or radio button with its label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var label = Labels.Width(look, text, look.Body);
        return new(metrics.CheckSize + (label > 0 ? metrics.Spacing + Math.Ceiling(label) : 0), Math.Max(metrics.CheckSize, metrics.RowHeight));
    }

    /// <summary>Gets the box of the mark, at the start of the control and centred down it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <returns>The box.</returns>
    public static LayoutRect MarkBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.CheckSize;
        return new(Math.Round(bounds.X), Math.Round(bounds.Y + ((bounds.Height - size) * Ink.Half)), size, size);
    }

    /// <summary>Draws a check box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control, label included.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> ticks it and <see cref="ControlState.Mixed"/> bars it.</param>
    public static void CheckBox(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        var mark = MarkBounds(look, bounds);
        var colors = Shades.Check(look, state);
        ShapePainter.Box(pass, look.Shapes, mark, look.Metrics.SmallRadius, colors.Fill, colors.Outline, colors.Line);
        if (Shades.Has(state, ControlState.Mixed) || Shades.Has(state, ControlState.Checked))
        {
            var glyph = Shades.Has(state, ControlState.Mixed) ? GlyphKind.Dash : GlyphKind.Check;
            ShapePainter.Glyph(pass, look.Shapes, glyph, Inset(mark), colors.Text, Math.Max(look.Metrics.Line, look.Metrics.FocusLine));
        }

        Label(pass, look, bounds, mark, text, state);
    }

    /// <summary>Draws a radio button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control, label included.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> chooses it.</param>
    public static void Radio(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        var mark = MarkBounds(look, bounds);
        var colors = Shades.Check(look, state & ~ControlState.Mixed);
        ShapePainter.Box(pass, look.Shapes, mark, look.Metrics.CheckSize >> 1, colors.Fill, colors.Outline, colors.Line);
        if (Shades.Has(state, ControlState.Checked))
        {
            ShapePainter.Glyph(pass, look.Shapes, GlyphKind.Dot, mark, colors.Text);
        }

        Label(pass, look, bounds, mark, text, state);
    }

    /// <summary>Draws the label after the mark, in the window's text colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <param name="mark">The mark's box.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    private static void Label(IFramePass pass, ControlLook look, in LayoutRect bounds, in LayoutRect mark, string text, ControlState state)
    {
        var window = look.Palette.Window;
        var ink = Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.Foreground;
        var left = mark.Right + look.Metrics.Spacing;
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, bounds.Right - left), bounds.Height), text, ink, look.Body);
    }

    /// <summary>Insets the mark's box for the glyph inside it.</summary>
    /// <param name="mark">The box.</param>
    /// <returns>The glyph's area.</returns>
    private static LayoutRect Inset(in LayoutRect mark)
    {
        var inset = Math.Max(1, Math.Round(mark.Width / MarkInsetParts));
        return mark.Inflate(-inset, -inset);
    }
}
