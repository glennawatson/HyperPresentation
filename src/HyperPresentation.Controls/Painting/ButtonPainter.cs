// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws push buttons as Breeze does: a rounded frame on the button colours, its outline lit by the pointer and the keyboard.</summary>
public static class ButtonPainter
{
    /// <summary>Measures a text button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size: never narrower than Breeze's narrowest button.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = Labels.Width(look, text, look.Body) + metrics.Padding + metrics.Padding;
        return new(Math.Max(metrics.ButtonMinWidth, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Measures a button with a glyph: square for the glyph alone, or the glyph before the label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label; empty for the glyph alone.</param>
    /// <param name="glyph">Whether it has a glyph.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text, bool glyph)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        if (!glyph)
        {
            return Measure(look, text);
        }

        if (string.IsNullOrEmpty(text))
        {
            return new(metrics.ControlHeight, metrics.ControlHeight);
        }

        var width = metrics.Padding + metrics.IconSize + metrics.Spacing + Labels.Width(look, text, look.Body) + metrics.Padding;
        return new(Math.Max(metrics.ButtonMinWidth, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Draws a button with a glyph before its label, the two centred together, or either alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph, or <see cref="GlyphKind.None"/>.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string text, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (glyph == GlyphKind.None || string.IsNullOrEmpty(text))
        {
            DrawEither(pass, look, bounds, glyph, text, state);
            return;
        }

        var colors = Shades.Button(look, state);
        var metrics = look.Metrics;
        ShapePainter.Box(pass, look.Shapes, bounds, metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var content = metrics.IconSize + metrics.Spacing + Labels.Width(look, text, look.Body);
        var left = Math.Round(bounds.X + Math.Max(metrics.Padding, (bounds.Width - content) * Ink.Half));
        GlyphIn(pass, look, new(left, bounds.Y, metrics.IconSize, bounds.Height), glyph, colors.Text);
        var start = left + metrics.IconSize + metrics.Spacing;
        Labels.Leading(pass, look, new(start, bounds.Y, Math.Max(0, bounds.Right - start), bounds.Height), text, colors.Text, look.Body);
    }

    /// <summary>Draws a text button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        var colors = Shades.Button(look, state);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        Labels.Centered(pass, look, bounds, text, colors.Text, look.Body);
    }

    /// <summary>Draws a button that shows a glyph, such as a window's close button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, ControlState state)
    {
        var colors = Shades.Button(look, state);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        GlyphIn(pass, look, bounds, glyph, colors.Text);
    }

    /// <summary>Draws a glyph of icon size in the middle of an area.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="argb">The colour.</param>
    internal static void GlyphIn(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, uint argb)
    {
        var size = look.Metrics.IconSize;
        var area = new LayoutRect(bounds.X + ((bounds.Width - size) * Ink.Half), bounds.Y + ((bounds.Height - size) * Ink.Half), size, size);
        ShapePainter.Glyph(pass, look.Shapes, glyph, area, argb);
    }

    /// <summary>Draws a button of a glyph alone or a label alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph, or <see cref="GlyphKind.None"/>.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    private static void DrawEither(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string text, ControlState state)
    {
        if (glyph == GlyphKind.None)
        {
            Draw(pass, look, bounds, text, state);
            return;
        }

        Draw(pass, look, bounds, glyph, state);
    }
}
