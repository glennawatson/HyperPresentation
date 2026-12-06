// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws an expander's heading: a chevron that points right when closed and down when open, then the heading in strong text, flat until pointed at.</summary>
public static class ExpanderPainter
{
    /// <summary>Measures the heading.</summary>
    /// <param name="look">The look.</param>
    /// <param name="header">The heading.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string header)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = Indent(look) + Labels.Width(look, header, look.Strong) + metrics.Padding;
        return new(Math.Ceiling(width), metrics.ControlHeight);
    }

    /// <summary>Gets how far the controls under the heading are indented, so they line up with the heading's text.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The indent.</returns>
    public static double Indent(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        return metrics.Padding + metrics.IconSize + metrics.Spacing;
    }

    /// <summary>Gets the heading's box at the top of an expander.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The expander.</param>
    /// <returns>The heading.</returns>
    public static LayoutRect HeaderBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        return bounds with { Height = Math.Min(bounds.Height, look.Metrics.ControlHeight) };
    }

    /// <summary>Draws the heading.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="header">The heading's box.</param>
    /// <param name="text">The heading.</param>
    /// <param name="expanded">Whether the expander is open.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect header, string text, bool expanded, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var colors = Shades.ToolButton(look, state);
        var metrics = look.Metrics;
        ShapePainter.Box(pass, look.Shapes, header, metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var icon = new LayoutRect(header.X + metrics.Padding, header.Y, metrics.IconSize, header.Height);
        ButtonPainter.GlyphIn(pass, look, icon, expanded ? GlyphKind.ChevronDown : GlyphKind.ChevronRight, colors.Text);
        var left = header.X + Indent(look);
        Labels.Leading(pass, look, new(left, header.Y, Math.Max(0, header.Right - metrics.Padding - left), header.Height), text, colors.Text, look.Strong);
    }
}
