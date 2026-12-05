// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Painting;
using HyperUI.Core.Input;
using HyperUI.Core.Layout;

namespace HyperUI.Controls.Elements;

/// <summary>Measures, scrolls and drives tree views and tables: their rows, a tree's open and closed items, and a table's headings.</summary>
internal static class ElementRows
{
    /// <summary>The rows a table samples to find how wide its columns need to be.</summary>
    private const int SampleRows = 64;

    /// <summary>Measures a view of rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look, RowView view)
    {
        var metrics = look.Metrics;
        var header = view is Table ? metrics.RowHeight : 0;
        var width = view is Table table ? Math.Max(metrics.ButtonMinWidth, Sum(Natural(look, table))) : metrics.ButtonMinWidth * (1 + 1 + 1);
        return new(Math.Ceiling(width + metrics.Line + metrics.Line), (view.VisibleRows * metrics.RowHeight) + header + metrics.Line + metrics.Line);
    }

    /// <summary>Gets the box the rows scroll in: inside the frame, and under a table's headings.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The box.</returns>
    internal static LayoutRect RowArea(ControlLook look, RowView view)
    {
        var line = look.Metrics.Line;
        var inner = view.Bounds.Inflate(-line, -line);
        var header = view is Table ? look.Metrics.RowHeight : 0;
        return new(inner.X, inner.Y + header, inner.Width, Math.Max(0, inner.Height - header));
    }

    /// <summary>Gets a table's heading row.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <returns>The heading row.</returns>
    internal static LayoutRect HeaderBounds(ControlLook look, Table table)
    {
        var line = look.Metrics.Line;
        var inner = table.Bounds.Inflate(-line, -line);
        return inner with { Height = Math.Min(inner.Height, look.Metrics.RowHeight) };
    }

    /// <summary>Gets a table's column widths for its width now, finding them again when its data or width has changed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <returns>The widths.</returns>
    internal static List<double> Widths(ControlLook look, Table table)
    {
        var natural = Natural(look, table);
        var room = HeaderBounds(look, table).Width;
        var widths = table.Widths;
        if (widths.Count == natural.Count && Math.Abs(table.FittedTo - room) <= double.Epsilon)
        {
            return widths;
        }

        table.FittedTo = room;
        widths.Clear();
        widths.AddRange(natural);
        var total = Sum(natural);
        if (widths.Count == 0 || total <= 0)
        {
            return widths;
        }

        if (total <= room)
        {
            widths[^1] += room - total;
            return widths;
        }

        for (var i = 0; i < widths.Count; i++)
        {
            widths[i] *= room / total;
        }

        return widths;
    }

    /// <summary>Gets the row under a point, or -1.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row.</returns>
    internal static int RowAt(ControlLook look, RowView view, double y)
    {
        var area = RowArea(look, view);
        if (y < area.Y || y >= area.Bottom)
        {
            return -1;
        }

        var row = (int)Math.Floor((y - area.Y + view.Scroll) / look.Metrics.RowHeight);
        return row < view.RowCount ? row : -1;
    }

    /// <summary>Gets the most a view scrolls.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The most scroll.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static double MostScroll(ControlLook look, RowView view) =>
        Math.Max(0, (view.RowCount * (double)look.Metrics.RowHeight) - RowArea(look, view).Height);

    /// <summary>Gets the box of a tree row's open and close chevron.</summary>
    /// <param name="look">The look.</param>
    /// <param name="row">The row's box.</param>
    /// <param name="depth">How deep the row is.</param>
    /// <returns>The chevron's box.</returns>
    internal static LayoutRect ChevronBounds(ControlLook look, in LayoutRect row, int depth)
    {
        var metrics = look.Metrics;
        return new(row.X + metrics.Padding + (depth * metrics.IconSize), row.Y, metrics.IconSize, row.Height);
    }

    /// <summary>Tracks the row, or the table heading, under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when what is lit changed.</returns>
    internal static bool Hover(ElementHost host, RowView view, double x, double y)
    {
        var row = RowAt(host.Look, view, y);
        var column = view is Table table && HeaderBounds(host.Look, table).Contains(x, y) ? ColumnAt(host.Look, table, x) : -1;
        var changed = row != view.HoverRow || (view is Table { HoverColumn: var lit } && lit != column);
        if (!changed)
        {
            return false;
        }

        view.HoverRow = row;
        if (view is Table hovered)
        {
            hovered.HoverColumn = column;
        }

        view.Invalidate(false);
        return true;
    }

    /// <summary>Puts out what is lit in a view the pointer left.</summary>
    /// <param name="view">The view.</param>
    internal static void Leave(RowView view)
    {
        view.HoverRow = -1;
        if (view is Table table)
        {
            table.HoverColumn = -1;
        }
    }

    /// <summary>Acts on a press in a view: a heading asks for its order, a chevron opens or closes its item, and a row becomes current.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    internal static void Press(ElementHost host, RowView view, double x, double y)
    {
        var look = host.Look;
        if (view is Table table && HeaderBounds(look, table).Contains(x, y))
        {
            table.SortBy(ColumnAt(look, table, x));
            return;
        }

        var row = RowAt(look, view, y);
        if (row < 0)
        {
            return;
        }

        view.ChooseRow(row);
        if (view is not TreeView tree)
        {
            return;
        }

        var shown = tree.Rows[row];
        var box = new LayoutRect(view.Bounds.X, y, view.Bounds.Width, 1);
        if (ChevronBounds(look, box, shown.Depth).Contains(x, y))
        {
            tree.Expand(shown.Node, !tree.IsExpanded(shown.Node));
        }
    }

    /// <summary>Lets a view use a key: the arrows, page keys, Home and End move the current row, Enter opens it, and a tree's Left and Right close and open.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, RowView view, Key key)
    {
        if (key == Core.Input.Key.Enter)
        {
            view.ActivateRow();
            return view.CurrentRow >= 0;
        }

        if (view is TreeView tree && TreeKey(tree, key))
        {
            RowIntoView(host, view);
            return true;
        }

        var current = view.CurrentRow;
        var page = Math.Max(1, (int)(RowArea(host.Look, view).Height / host.Look.Metrics.RowHeight) - 1);
        var row = key switch
        {
            Core.Input.Key.Down => current + 1,
            Core.Input.Key.Up => Math.Max(0, current - 1),
            Core.Input.Key.PageDown => current + page,
            Core.Input.Key.PageUp => current - page,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => view.RowCount - 1,
            _ => int.MinValue,
        };

        if (row == int.MinValue || view.RowCount == 0)
        {
            return false;
        }

        view.ChooseRow(Math.Clamp(row, 0, view.RowCount - 1));
        RowIntoView(host, view);
        return true;
    }

    /// <summary>Scrolls a view by the wheel.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="by">How far down; negative scrolls up.</param>
    /// <returns>The new scroll, which may be the old one at an end.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static double ScrollBy(ElementHost host, RowView view, double by) => Math.Clamp(view.Scroll + by, 0, MostScroll(host.Look, view));

    /// <summary>Scrolls a view so its current row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    internal static void RowIntoView(ElementHost host, RowView view)
    {
        var row = host.Look.Metrics.RowHeight;
        var height = RowArea(host.Look, view).Height;
        var top = view.CurrentRow * (double)row;
        view.Scroll = Math.Clamp(Math.Clamp(view.Scroll, top + row - height, top), 0, MostScroll(host.Look, view));
        view.Invalidate(false);
    }

    /// <summary>Handles a tree's own keys: Right opens an item or steps into it, Left closes one or steps out to its parent, Space turns one over.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool TreeKey(TreeView tree, Key key)
    {
        var current = tree.CurrentRow;
        if (current < 0 || key is not (Core.Input.Key.Left or Core.Input.Key.Right or Core.Input.Key.Space))
        {
            return false;
        }

        var shown = tree.Rows[current];
        var open = tree.IsExpanded(shown.Node);
        if (Turns(shown.Node, open, key))
        {
            tree.Expand(shown.Node, !open);
            return true;
        }

        var to = Step(shown, open, current, key);
        if (to < 0)
        {
            return false;
        }

        tree.ChooseRow(to);
        return true;
    }

    /// <summary>Gets whether a key opens or closes a tree item: Space always, Right a closed item with children, Left an open one.</summary>
    /// <param name="node">The item.</param>
    /// <param name="open">Whether it is open.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key turns the item over.</returns>
    private static bool Turns(TreeNode node, bool open, Key key) =>
        key == Core.Input.Key.Space || (key == Core.Input.Key.Right && node.Children.Count > 0 && !open) || (key == Core.Input.Key.Left && open);

    /// <summary>Gets the row a key steps to from an item it does not turn over: Right into an open item's first child, Left out to the parent.</summary>
    /// <param name="shown">The item's row.</param>
    /// <param name="open">Whether it is open.</param>
    /// <param name="current">The item's row index.</param>
    /// <param name="key">The key.</param>
    /// <returns>The row, or -1.</returns>
    private static int Step(TreeRow shown, bool open, int current, Key key)
    {
        if (key != Core.Input.Key.Right)
        {
            return shown.Parent;
        }

        return open ? current + 1 : -1;
    }

    /// <summary>Gets the column under an x, or -1.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="x">The x.</param>
    /// <returns>The column.</returns>
    private static int ColumnAt(ControlLook look, Table table, double x)
    {
        var widths = Widths(look, table);
        var at = HeaderBounds(look, table).X;
        for (var i = 0; i < widths.Count; i++)
        {
            at += widths[i];
            if (x < at)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets how wide a table's columns need to be: their headings, with room for the order arrow, and the first rows' cells.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <returns>The widths, kept until the columns or rows change.</returns>
    private static List<double> Natural(ControlLook look, Table table)
    {
        var natural = table.Natural;
        if (ReferenceEquals(table.NaturalColumns, table.Columns) && ReferenceEquals(table.NaturalRows, table.Rows))
        {
            return natural;
        }

        table.NaturalColumns = table.Columns;
        table.NaturalRows = table.Rows;
        table.FittedTo = -1;
        natural.Clear();
        var metrics = look.Metrics;
        var edges = metrics.Padding + metrics.Padding;
        for (var column = 0; column < table.Columns.Count; column++)
        {
            var widest = Labels.Width(look, table.Columns[column], look.Strong) + metrics.IconSize;
            var rows = Math.Min(table.Rows.Count, SampleRows);
            for (var row = 0; row < rows; row++)
            {
                var cells = table.Rows[row];
                widest = column < cells.Count ? Math.Max(widest, Labels.Width(look, cells[column], look.Body)) : widest;
            }

            natural.Add(Math.Ceiling(widest + edges));
        }

        return natural;
    }

    /// <summary>Adds up widths.</summary>
    /// <param name="widths">The widths.</param>
    /// <returns>The sum.</returns>
    private static double Sum(List<double> widths)
    {
        var sum = 0.0;
        for (var i = 0; i < widths.Count; i++)
        {
            sum += widths[i];
        }

        return sum;
    }
}
