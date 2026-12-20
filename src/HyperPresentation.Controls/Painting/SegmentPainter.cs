// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a segmented control: one rounded frame of equal segments parted by lines, the chosen one filled with the accent.</summary>
public static class SegmentPainter
{
    /// <summary>How much of the accent fills the chosen segment.</summary>
    private const double ChosenMix = 0.25;

    /// <summary>Measures a segmented control: every segment as wide as the widest.</summary>
    /// <param name="look">The look.</param>
    /// <param name="items">The segments.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        return new(SegmentWidth(look, items) * Math.Max(1, items.Count), look.Metrics.ControlHeight);
    }

    /// <summary>Gets the segment at a point across the control.</summary>
    /// <param name="bounds">The control.</param>
    /// <param name="count">The segments.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The segment, or -1 outside.</returns>
    public static int SegmentAt(in LayoutRect bounds, int count, double x)
    {
        var outside = count <= 0 || x < bounds.X || x >= bounds.Right;
        return outside ? -1 : Math.Min(count - 1, (int)((x - bounds.X) / (bounds.Width / count)));
    }

    /// <summary>Draws a segmented control.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <param name="items">The segments.</param>
    /// <param name="selected">The chosen segment.</param>
    /// <param name="hovered">The segment under the pointer, or -1.</param>
    /// <param name="state">The control's state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, IReadOnlyList<string> items, int selected, int hovered, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        var colors = Shades.Button(look, state & (ControlState.Disabled | ControlState.Focused));
        var radius = look.Metrics.Radius;
        ShapePainter.Box(pass, look.Shapes, bounds, radius, colors.Fill, colors.Outline, colors.Line);
        var count = Math.Max(1, items.Count);
        var width = bounds.Width / count;
        var line = look.Metrics.Line;
        var button = look.Palette.Button;
        for (var i = 0; i < items.Count; i++)
        {
            var segment = new LayoutRect(Math.Round(bounds.X + (i * width)), bounds.Y, Math.Round(width), bounds.Height);
            if (i == selected || i == hovered)
            {
                var tint = i == selected ? ChosenMix : Shades.HoverMix;
                ShapePainter.Fill(pass, look.Shapes, segment.Inflate(-colors.Line, -colors.Line), Math.Max(0, radius - colors.Line), ColorMath.Mix(button.Background, look.Palette.Accent, tint));
            }

            if (i > 0)
            {
                pass.FillRect(new(segment.X, bounds.Y + line, line, Math.Max(0, bounds.Height - line - line)), colors.Outline);
            }

            Labels.Centered(pass, look, segment, items[i], colors.Text, i == selected ? look.Strong : look.Body);
        }
    }

    /// <summary>Gets the width of every segment: the widest label with padding.</summary>
    /// <param name="look">The look.</param>
    /// <param name="items">The segments.</param>
    /// <returns>The width.</returns>
    private static double SegmentWidth(ControlLook look, IReadOnlyList<string> items)
    {
        var widest = 0.0;
        for (var i = 0; i < items.Count; i++)
        {
            widest = Math.Max(widest, Labels.Width(look, items[i], look.Strong));
        }

        return Math.Ceiling(widest) + look.Metrics.Padding + look.Metrics.Padding;
    }
}
