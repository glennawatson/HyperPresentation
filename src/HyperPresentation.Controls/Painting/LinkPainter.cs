// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a link: text in the link colour, underlined, the line thicker under the pointer.</summary>
public static class LinkPainter
{
    /// <summary>Measures a link.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(Math.Ceiling(Labels.Width(look, text, look.Body)) + look.Metrics.Line + look.Metrics.Line, look.Metrics.RowHeight);
    }

    /// <summary>Draws a link.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The link.</param>
    /// <param name="text">The text.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        var ink = Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.LinkForeground;
        ink = Shades.Has(state, ControlState.Pressed) ? window.ActiveForeground : ink;
        var line = look.Metrics.Line;
        var area = new LayoutRect(bounds.X + line, bounds.Y, Math.Max(0, bounds.Width - line - line), bounds.Height);
        Labels.Leading(pass, look, area, text, ink, look.Body);
        var top = Labels.TopOf(look, area, look.Body);
        var thickness = Shades.Has(state, ControlState.Hovered) ? look.Metrics.FocusLine : line;
        var under = top + look.Text.LineHeight(look.Body) - line - thickness;
        pass.FillRect(new(area.X, under, Math.Ceiling(Labels.Width(look, text, look.Body)), thickness), ink);
        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, bounds, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
        }
    }
}
