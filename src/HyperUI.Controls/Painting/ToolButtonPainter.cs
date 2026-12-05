// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Shapes;
using HyperUI.Core.Layout;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Painting;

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
}
