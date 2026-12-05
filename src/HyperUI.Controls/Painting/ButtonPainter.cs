// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Shapes;
using HyperUI.Core.Layout;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Painting;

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
}
