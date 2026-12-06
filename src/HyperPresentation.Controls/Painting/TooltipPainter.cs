// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a tool tip on the tool tip colours, rounded and over a soft shadow.</summary>
public static class TooltipPainter
{
    /// <summary>Measures a tool tip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        return new(Math.Ceiling(Labels.Width(look, text, look.Body)) + metrics.Padding + metrics.Padding, metrics.RowHeight);
    }

    /// <summary>Draws a tool tip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tip.</param>
    /// <param name="text">The text.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var tip = look.Palette.Tooltip;
        var radius = look.Metrics.Radius;
        ShapePainter.Shadow(pass, look.Shapes, bounds, radius, look.Metrics.ShadowSize, Shades.Shadow(look.Palette));
        ShapePainter.Box(pass, look.Shapes, bounds, radius, tip.Background, Shades.Separator(tip), look.Metrics.Line);
        Labels.Centered(pass, look, bounds, text, tip.Foreground, look.Body);
    }
}
