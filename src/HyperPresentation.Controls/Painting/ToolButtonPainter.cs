// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws flat tool bar buttons: no frame at rest, so a tool bar reads as one calm row, and a frame once pointed at.</summary>
public static class ToolButtonPainter
{
    /// <summary>Measures a tool button with a label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = Labels.Width(look, text, look.Body) + metrics.Padding + metrics.Padding;
        return new(Math.Max(metrics.ControlHeight, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Measures a tool button with a glyph before its label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label; empty for a glyph alone.</param>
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

        var label = Labels.Width(look, text, look.Body);
        var width = label > 0 ? metrics.Padding + metrics.IconSize + metrics.Spacing + label + metrics.Padding : metrics.ControlHeight;
        return new(Math.Max(metrics.ControlHeight, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Draws a tool button with a label.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        var colors = Shades.ToolButton(look, state);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        Labels.Centered(pass, look, bounds, text, colors.Text, look.Body);
    }

    /// <summary>Draws a tool button with a glyph.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, ControlState state)
    {
        var colors = Shades.ToolButton(look, state);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        ButtonPainter.GlyphIn(pass, look, bounds, glyph, colors.Text);
    }

    /// <summary>Draws a tool button with a glyph before its label.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string text, ControlState state)
    {
        if (string.IsNullOrEmpty(text))
        {
            Draw(pass, look, bounds, glyph, state);
            return;
        }

        var colors = Shades.ToolButton(look, state);
        var metrics = look.Metrics;
        ShapePainter.Box(pass, look.Shapes, bounds, metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var left = bounds.X + metrics.Padding;
        if (glyph != GlyphKind.None)
        {
            var icon = new LayoutRect(left, bounds.Y, metrics.IconSize, bounds.Height);
            ButtonPainter.GlyphIn(pass, look, icon, glyph, colors.Text);
            left = icon.Right + metrics.Spacing;
        }

        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, bounds.Right - left), bounds.Height), text, colors.Text, look.Body);
    }

    /// <summary>Draws the tool button's custom icon or built-in glyph.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="tool">The button.</param>
    /// <param name="state">The button's state.</param>
    internal static void Draw(IFramePass pass, ControlLook look, ToolButton tool, ControlState state)
    {
        var bounds = tool.Bounds;
        var label = tool.VisibleText;
        if (tool.Icon is not { } icon)
        {
            Draw(pass, look, bounds, tool.Glyph, label, state);
            return;
        }

        var colors = Shades.ToolButton(look, state);
        var metrics = look.Metrics;
        ShapePainter.Box(pass, look.Shapes, bounds, metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var size = Math.Min(metrics.IconSize, Math.Min(bounds.Width, bounds.Height));
        var inset = label.Length == 0 ? (bounds.Width - size) * Ink.Half : Math.Min(metrics.Padding, bounds.Width - size);
        var box = new LayoutRect(Math.Round(bounds.X + inset), Math.Round(bounds.Y + ((bounds.Height - size) * Ink.Half)), size, size);
        icon.Paint(pass, box, colors.Text);
        var left = box.Right + metrics.Spacing;
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, bounds.Right - left), bounds.Height), label, colors.Text, look.Body);
    }
}
