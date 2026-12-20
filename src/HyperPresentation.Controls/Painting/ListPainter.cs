// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a list on the view colours: only the rows in view, the chosen one filled with the selection colour and the one under
/// the pointer washed with the accent, and a slim scroll bar when the rows are taller than the list.
/// </summary>
public static class ListPainter
{
    /// <summary>The button widths a list is across, so it fits a few words before its owner gives it a size.</summary>
    public static readonly int ButtonWidthsAcross = 3;

    /// <summary>Measures a list that shows a number of rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="rows">The rows it shows.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, int rows)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        return new(metrics.ButtonMinWidth * ButtonWidthsAcross, (Math.Max(1, rows) * metrics.RowHeight) + metrics.Line + metrics.Line);
    }

    /// <summary>Gets the area the rows are drawn in, inside the list's outline.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The list.</param>
    /// <returns>The area.</returns>
    public static LayoutRect RowArea(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var line = look.Metrics.Line;
        return bounds.Inflate(-line, -line);
    }

    /// <summary>Gets the most a list can be scrolled.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The list.</param>
    /// <param name="count">The rows.</param>
    /// <returns>The scroll in device pixels.</returns>
    public static double MostScroll(ControlLook look, in LayoutRect bounds, int count)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Math.Max(0, (count * look.Metrics.RowHeight) - RowArea(look, bounds).Height);
    }

    /// <summary>Gets the row at a point down the list.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The list.</param>
    /// <param name="scroll">The scroll.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row; may be past the last row.</returns>
    public static int RowAt(ControlLook look, in LayoutRect bounds, double scroll, double y)
    {
        ArgumentNullException.ThrowIfNull(look);
        return (int)Math.Floor((y - RowArea(look, bounds).Y + scroll) / look.Metrics.RowHeight);
    }

    /// <summary>Draws a list.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The list.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="state">The state of the list as a whole.</param>
    /// <param name="clip">The clip in force around the list, which is put back after; empty for none.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in ListContent content, ControlState state, in LayoutRect clip)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var colors = Shades.View(look, state);
        Frames.Draw(pass, look, bounds, colors);
        var area = RowArea(look, bounds);
        pass.SetClip(Clipping.Within(area, clip));
        Rows(pass, look, area, in content, state);
        ScrollBar(pass, look, area, in content);
        Clipping.Restore(pass, in clip);
    }

    /// <summary>Draws the rows in view.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The row area.</param>
    /// <param name="content">What the list shows.</param>
    /// <param name="state">The list's state.</param>
    private static void Rows(IFramePass pass, ControlLook look, in LayoutRect area, in ListContent content, ControlState state)
    {
        var row = look.Metrics.RowHeight;
        var first = Math.Max(0, (int)Math.Floor(content.Scroll / row));
        var last = Math.Min(content.Items.Count - 1, (int)Math.Floor((content.Scroll + area.Height) / row));
        var view = look.Palette.View;
        var selection = look.Palette.Selection;
        var disabled = Shades.Has(state, ControlState.Disabled);
        var padding = look.Metrics.Padding;
        for (var i = first; i <= last; i++)
        {
            var bounds = new LayoutRect(area.X, Math.Round(area.Y + (i * row) - content.Scroll), area.Width, row);
            var ink = disabled ? view.InactiveForeground : view.Foreground;
            if (i == content.Selected)
            {
                pass.FillRect(bounds, disabled ? Shades.Fade(selection.Background, view.Background) : selection.Background);
                ink = selection.Foreground;
            }
            else if (i == content.Hovered && !disabled)
            {
                pass.FillRect(bounds, ColorMath.WithAlpha(look.Palette.Accent, Shades.RowHighlightAlpha));
            }

            var left = bounds.X + padding;
            if (content.Checked is { } checks)
            {
                var mark = checks.Contains(i) ? ControlState.Checked : ControlState.None;
                CheckPainter.CheckBox(pass, look, bounds with { X = left, Width = look.Metrics.CheckSize }, string.Empty, mark | (state & ControlState.Disabled));
                left += look.Metrics.CheckSize + look.Metrics.Spacing;
            }

            Labels.Fitted(pass, look, bounds with { X = left, Width = Math.Max(0, bounds.Right - left - padding) }, content.Items[i], ink, look.Body);
        }
    }

    /// <summary>Draws the scroll bar when the rows are taller than the list.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The row area.</param>
    /// <param name="content">What the list shows.</param>
    private static void ScrollBar(IFramePass pass, ControlLook look, in LayoutRect area, in ListContent content)
    {
        var total = content.Items.Count * (double)look.Metrics.RowHeight;
        var width = look.Metrics.ScrollBarWidth;
        var bar = new LayoutRect(area.Right - width, area.Y, width, area.Height);
        var span = new ScrollSpan(total > 0 ? content.Scroll / total : 0, total > 0 ? area.Height / total : 1, true);
        ScrollPainter.Draw(pass, look, bar, span, content.BarState, content.Bars);
    }
}
