// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a breadcrumb trail: each place as a link, a chevron between, and the place the user is in plain and strong at the end.</summary>
public static class BreadcrumbPainter
{
    /// <summary>Measures a trail.</summary>
    /// <param name="look">The look.</param>
    /// <param name="items">The places, outermost first.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        var width = 0.0;
        for (var i = 0; i < items.Count; i++)
        {
            width += CrumbWidth(look, items, i) + (i > 0 ? GapWidth(look) : 0);
        }

        return new(Math.Ceiling(width), look.Metrics.ControlHeight);
    }

    /// <summary>Gets a place's box in a trail.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The trail.</param>
    /// <param name="items">The places.</param>
    /// <param name="index">The place.</param>
    /// <returns>The box.</returns>
    public static LayoutRect CrumbBounds(ControlLook look, in LayoutRect bounds, IReadOnlyList<string> items, int index)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        var x = bounds.X;
        for (var i = 0; i < index; i++)
        {
            x += CrumbWidth(look, items, i) + GapWidth(look);
        }

        return new(x, bounds.Y, CrumbWidth(look, items, index), bounds.Height);
    }

    /// <summary>Gets the place under a point of a trail.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The trail.</param>
    /// <param name="items">The places.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The place, or -1 between them.</returns>
    public static int CrumbAt(ControlLook look, in LayoutRect bounds, IReadOnlyList<string> items, double x)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        var left = bounds.X;
        for (var i = 0; i < items.Count; i++)
        {
            var width = CrumbWidth(look, items, i);
            if (x >= left && x < left + width)
            {
                return i;
            }

            left += width + GapWidth(look);
        }

        return -1;
    }

    /// <summary>Draws a trail.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The trail.</param>
    /// <param name="items">The places.</param>
    /// <param name="lit">The place under the pointer, or -1.</param>
    /// <param name="focus">The place the keyboard is on, ringed while the trail has the keyboard, or -1.</param>
    /// <param name="state">The trail's state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, IReadOnlyList<string> items, int lit, int focus, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(items);
        var window = look.Palette.Window;
        var x = bounds.X;
        var gap = GapWidth(look);
        var disabled = state & ControlState.Disabled;
        for (var i = 0; i < items.Count; i++)
        {
            var crumb = new LayoutRect(x, bounds.Y, CrumbWidth(look, items, i), bounds.Height);
            if (i == items.Count - 1)
            {
                Labels.Leading(pass, look, crumb, items[i], disabled != 0 ? window.InactiveForeground : window.Foreground, look.Strong);
            }
            else
            {
                var crumbState = disabled | (i == lit ? ControlState.Hovered : ControlState.None) | (i == focus ? state & ControlState.Focused : ControlState.None);
                LinkPainter.Draw(pass, look, crumb, items[i], crumbState);
                var side = look.Metrics.IconSize;
                var chevron = new LayoutRect(crumb.Right + look.Metrics.Spacing, Math.Round(bounds.Y + ((bounds.Height - side) * Ink.Half)), side, side);
                ShapePainter.Glyph(pass, look.Shapes, GlyphKind.ChevronRight, chevron, window.InactiveForeground);
            }

            x += crumb.Width + gap;
        }
    }

    /// <summary>Gets a place's width: the current place in strong text, the others as links.</summary>
    /// <param name="look">The look.</param>
    /// <param name="items">The places.</param>
    /// <param name="index">The place.</param>
    /// <returns>The width.</returns>
    private static double CrumbWidth(ControlLook look, IReadOnlyList<string> items, int index) =>
        index == items.Count - 1 ? Math.Ceiling(Labels.Width(look, items[index], look.Strong)) : LinkPainter.Measure(look, items[index]).Width;

    /// <summary>Gets the width between two places, which holds the chevron.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The width.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static double GapWidth(ControlLook look) => look.Metrics.IconSize + look.Metrics.Spacing + look.Metrics.Spacing;
}
