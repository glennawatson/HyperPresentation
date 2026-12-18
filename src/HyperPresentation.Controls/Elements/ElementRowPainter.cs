// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws tree views and tables: the frame, a table's headings, the rows in view and the scroll bar.</summary>
public static class ElementRowPainter
{
    /// <summary>Draws a view of rows.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, IRowView view, ControlState state)
    {
        var look = host.Look;
        var colors = Shades.View(look, state);
        Frames.Draw(pass, look, view.Bounds, colors);
        view.RowViewState.Scroll = Math.Clamp(view.RowViewState.Scroll, 0, ElementRows.MostScroll(look, view));
        var clip = host.Clip;
        if (view is Table table)
        {
            DrawHeadings(pass, look, table, clip);
        }

        var area = ElementRows.RowArea(look, view);
        var inside = Clipping.Within(area, clip);
        pass.SetClip(inside);
        DrawRows(pass, look, view, area, inside, state);
        if (view is TileView shown)
        {
            ElementTilePainter.LetGo(shown);
        }

        DrawScrollBar(pass, look, view, area);
        Clipping.Restore(pass, in clip);
    }

    /// <summary>Draws the rows in view, lighting the current row and the one under the pointer.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="area">The rows' box.</param>
    /// <param name="clip">The clip the rows are drawn in.</param>
    /// <param name="state">The view's state.</param>
    private static void DrawRows(IFramePass pass, ControlLook look, IRowView view, in LayoutRect area, in LayoutRect clip, ControlState state)
    {
        var height = ElementRows.RowHeight(look, view);
        var first = Math.Max(0, (int)Math.Floor(view.RowViewState.Scroll / height));
        var last = Math.Min(view.RowCount - 1, (int)Math.Floor((view.RowViewState.Scroll + area.Height) / height));
        var disabled = Shades.Has(state, ControlState.Disabled);
        var palette = look.Palette;
        var current = view.CurrentRow;
        for (var i = first; i <= last; i++)
        {
            var row = new LayoutRect(area.X, Math.Round(area.Y + (i * height) - view.RowViewState.Scroll), area.Width, height);
            var ink = disabled ? palette.View.InactiveForeground : palette.View.Foreground;
            if (view is TileView tiles)
            {
                ElementTilePainter.DrawRow(pass, look, tiles, i, row, ink);
                continue;
            }

            if (i == current)
            {
                pass.FillRect(row, disabled ? Shades.Fade(palette.Selection.Background, palette.View.Background) : palette.Selection.Background);
                ink = palette.Selection.Foreground;
            }
            else if (i == view.RowViewState.HoverRow && !disabled)
            {
                pass.FillRect(row, ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha));
            }

            if (view is TreeView tree)
            {
                DrawTreeRow(pass, look, tree, i, row, ink);
            }
            else
            {
                DrawTableRow(pass, look, (Table)view, i, row, ink, clip);
            }
        }
    }

    /// <summary>Draws a tree row: indented by its depth, a chevron for an item with children, then its text.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="index">The row.</param>
    /// <param name="row">The row's box.</param>
    /// <param name="ink">The text colour.</param>
    private static void DrawTreeRow(IFramePass pass, ControlLook look, TreeView tree, int index, in LayoutRect row, uint ink)
    {
        var shown = tree.Rows[index];
        var chevron = ElementRows.ChevronBounds(look, row, shown.Depth);
        if (shown.Node.Children.Count > 0)
        {
            ButtonPainter.GlyphIn(pass, look, chevron, tree.IsExpanded(shown.Node) ? GlyphKind.ChevronDown : GlyphKind.ChevronRight, ink);
        }

        var left = chevron.Right + look.Metrics.Spacing;
        Labels.Leading(pass, look, new(left, row.Y, Math.Max(0, row.Right - left - look.Metrics.Padding), row.Height), shown.Node.Text, ink, look.Body);
    }

    /// <summary>Draws a table row's cells, each held inside its column.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="index">The row.</param>
    /// <param name="row">The row's box.</param>
    /// <param name="ink">The text colour.</param>
    /// <param name="clip">The clip the rows are drawn in, put back after a cell that needed its own.</param>
    private static void DrawTableRow(IFramePass pass, ControlLook look, Table table, int index, in LayoutRect row, uint ink, in LayoutRect clip)
    {
        var cells = table.Rows[index];
        var widths = ElementRows.Widths(look, table);
        var x = row.X;
        for (var column = 0; column < widths.Count && column < cells.Count; column++)
        {
            Cell(pass, look, new(x, row.Y, widths[column], row.Height), cells[column], ink, look.Body, clip);
            x += widths[column];
        }
    }

    /// <summary>Draws a table's headings: strong text, a line under them, and an arrow on the column the rows are ordered by.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="clip">The clip in force.</param>
    private static void DrawHeadings(IFramePass pass, ControlLook look, Table table, in LayoutRect clip)
    {
        var header = ElementRows.HeaderBounds(look, table);
        var palette = look.Palette;
        var widths = ElementRows.Widths(look, table);
        var x = header.X;
        var line = look.Metrics.Line;
        for (var column = 0; column < widths.Count; column++)
        {
            var cell = new LayoutRect(x, header.Y, widths[column], header.Height);
            if (column == table.HoverColumn)
            {
                pass.FillRect(cell, ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha));
            }

            var room = column == table.SortColumn ? look.Metrics.IconSize : 0;
            Cell(pass, look, cell with { Width = Math.Max(0, cell.Width - room) }, table.Columns[column], palette.View.Foreground, look.Strong, clip);
            if (room > 0)
            {
                var arrow = new LayoutRect(cell.Right - room - look.Metrics.Padding, cell.Y, room, cell.Height);
                ButtonPainter.GlyphIn(pass, look, arrow, table.SortDescending ? GlyphKind.ChevronDown : GlyphKind.ChevronUp, palette.View.InactiveForeground);
            }

            x += widths[column];
        }

        pass.FillRect(new(header.X, header.Bottom - line, header.Width, line), Shades.Separator(palette.View));
    }

    /// <summary>Draws one cell's text at its start, clipped to the cell only when it would run over.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="text">The text.</param>
    /// <param name="ink">The colour.</param>
    /// <param name="style">The text style.</param>
    /// <param name="clip">The clip in force, put back after.</param>
    private static void Cell(IFramePass pass, ControlLook look, in LayoutRect cell, string text, uint ink, in TextStyle style, in LayoutRect clip)
    {
        var padding = look.Metrics.Padding;
        var inner = new LayoutRect(cell.X + padding, cell.Y, Math.Max(0, cell.Width - padding - padding), cell.Height);
        if (Labels.Width(look, text, style) <= inner.Width)
        {
            Labels.Leading(pass, look, inner, text, ink, style);
            return;
        }

        pass.SetClip(Clipping.Within(inner, clip));
        Labels.Leading(pass, look, inner, text, ink, style);
        Clipping.Restore(pass, in clip);
    }

    /// <summary>Draws the scroll bar when the rows run past the view.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="area">The rows' box.</param>
    private static void DrawScrollBar(IFramePass pass, ControlLook look, IRowView view, in LayoutRect area)
    {
        var total = view.RowCount * ElementRows.RowHeight(look, view);
        var width = look.Metrics.ScrollBarWidth;
        var bar = new LayoutRect(area.Right - width, area.Y, width, area.Height);
        var state = view.RowViewState;
        var span = new ScrollSpan(total > 0 ? state.Scroll / total : 0, total > 0 ? area.Height / total : 1, true);
        ScrollPainter.Draw(pass, look, bar, span, ControlState.None, new(state.BarVisibility, state.ThumbSize));
    }
}
