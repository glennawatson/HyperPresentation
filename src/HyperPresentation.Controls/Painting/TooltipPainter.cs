// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a tool tip on the tool tip colours, rounded and over a soft shadow.</summary>
public static class TooltipPainter
{
    /// <summary>Divides a space into the halves above and below.</summary>
    private const double Halves = 2;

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

    /// <summary>Measures a tool tip of several lines: the rows its lines take, with the space one line has above and below.</summary>
    /// <param name="look">The look.</param>
    /// <param name="wrapped">The lines.</param>
    /// <param name="widest">The width of its widest line.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, WrappedText wrapped, double widest)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(wrapped);
        var metrics = look.Metrics;
        var more = Math.Max(0, wrapped.Lines.Length - 1) * look.Text.LineHeight(look.Body);
        return new(widest + metrics.Padding + metrics.Padding, metrics.RowHeight + more);
    }

    /// <summary>Draws a tool tip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tip.</param>
    /// <param name="text">The text.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text)
    {
        Box(pass, look, bounds);
        Labels.Centered(pass, look, bounds, text, look.Palette.Tooltip.Foreground, look.Body);
    }

    /// <summary>Draws a tool tip of several lines, each from the same edge so they read as a paragraph.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tip.</param>
    /// <param name="wrapped">The lines.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, WrappedText wrapped)
    {
        ArgumentNullException.ThrowIfNull(wrapped);
        Box(pass, look, bounds);
        var padding = look.Metrics.Padding;
        var height = look.Text.LineHeight(look.Body);
        var top = bounds.Y + ((look.Metrics.RowHeight - height) / Halves);
        for (var i = 0; i < wrapped.Lines.Length; i++)
        {
            var row = new LayoutRect(bounds.X + padding, top + (i * height), Math.Max(0, bounds.Width - padding - padding), height);
            Labels.Leading(pass, look, row, wrapped.Lines[i], look.Palette.Tooltip.Foreground, look.Body);
        }
    }

    /// <summary>Draws the box a tip stands in, over its shadow.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tip.</param>
    private static void Box(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var tip = look.Palette.Tooltip;
        var radius = look.Metrics.Radius;
        ShapePainter.Shadow(pass, look.Shapes, bounds, radius, look.Metrics.ShadowSize, Shades.Shadow(look.Palette));
        ShapePainter.Box(pass, look.Shapes, bounds, radius, tip.Background, Shades.Separator(tip), look.Metrics.Line);
    }
}
