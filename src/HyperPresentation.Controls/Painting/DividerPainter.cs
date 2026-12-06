// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a split view's divider: a hairline in the middle of a wider grab area, which turns to the focus colour and thickens when pointed at, held or focused.</summary>
public static class DividerPainter
{
    /// <summary>Gets how thick the grab area is across.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The thickness.</returns>
    public static double Thickness(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Metrics.Spacing;
    }

    /// <summary>Draws a divider.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The grab area.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var lit = Shades.Has(state, ControlState.Hovered) || Shades.Has(state, ControlState.Pressed) || Shades.Has(state, ControlState.Focused);
        var line = lit ? look.Metrics.FocusLine : look.Metrics.Line;
        var color = lit ? look.Palette.Window.FocusDecoration : Shades.Separator(look.Palette.Window);
        var rect = bounds.Width <= bounds.Height
            ? new LayoutRect(Math.Round(bounds.X + ((bounds.Width - line) * Ink.Half)), bounds.Y, line, bounds.Height)
            : new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - line) * Ink.Half)), bounds.Width, line);
        pass.FillRect(rect, color);
    }
}
