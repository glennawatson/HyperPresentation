// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, scrolls and drives tree views and tables: their rows, a tree's open and closed items, and a table's headings.</summary>
public static class ElementRows
{
    /// <summary>The tiles across a tile view asks room for.</summary>
    private const int AskedColumns = 4;

    /// <summary>The rows a table samples to find how wide its columns need to be.</summary>
    private const int SampleRows = 64;

    /// <summary>Measures a view of rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, IRowView view)
    {
        var metrics = look.Metrics;
        var header = view is Table ? metrics.RowHeight : 0;
        var width = view switch
        {
            Table table => Math.Max(metrics.ButtonMinWidth, Sum(Natural(look, table))),
            TileView tiles => CellWidth(look, tiles) * AskedColumns,
            _ => metrics.ButtonMinWidth * ListPainter.ButtonWidthsAcross,
        };
        return new(Math.Ceiling(width + metrics.Line + metrics.Line), (view.VisibleRows * RowHeight(look, view)) + header + metrics.Line + metrics.Line);
    }

    /// <summary>Gets the box the rows scroll in: inside the frame, and under a table's headings.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The box.</returns>
    public static LayoutRect RowArea(ControlLook look, IRowView view)
    {
        var line = look.Metrics.Line;
        var inner = view.Bounds.Inflate(-line, -line);
        var header = view is Table ? look.Metrics.RowHeight : 0;
        if (view is TileView tiles)
        {
            // A tile view's rows hold as many tiles as fit across, which every other measure here follows.
            tiles.Columns = Math.Max(1, (int)(inner.Width / CellWidth(look, tiles)));
        }

        return new(inner.X, inner.Y + header, inner.Width, Math.Max(0, inner.Height - header));
    }

    /// <summary>Gets a view's row height: a line for trees and tables, a picture and its caption for tiles.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The height.</returns>
    public static double RowHeight(ControlLook look, IRowView view)
    {
        var metrics = look.Metrics;
        return view is TileView tiles ? tiles.TileSize + metrics.Padding + metrics.Padding + metrics.RowHeight : metrics.RowHeight;
    }

    /// <summary>Gets a tile's width: its picture with padding either side.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <returns>The width.</returns>
    public static double CellWidth(ControlLook look, TileView tiles) => tiles.TileSize + look.Metrics.Padding + look.Metrics.Padding;

    /// <summary>Gets the tile under a point, or -1.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The tile.</returns>
    public static int TileAt(ControlLook look, TileView tiles, double x, double y)
    {
        var row = RowAt(look, tiles, y);
        var column = (int)((x - RowArea(look, tiles).X) / CellWidth(look, tiles));
        var index = (row * tiles.Columns) + column;
        return row >= 0 && column >= 0 && column < tiles.Columns && index < tiles.Tiles.Count ? index : -1;
    }

    /// <summary>Gets a tile's box: the room its picture and caption are drawn in.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="index">The tile, which need not be in view.</param>
    /// <returns>The box.</returns>
    public static LayoutRect TileBounds(ControlLook look, TileView tiles, int index)
    {
        var area = RowArea(look, tiles);
        var width = CellWidth(look, tiles);
        var row = index / tiles.Columns;
        var height = RowHeight(look, tiles);
        return new(Math.Round(area.X + ((index - (row * tiles.Columns)) * width)), area.Y + (row * height) - tiles.RowViewState.Scroll, Math.Floor(width), height);
    }

    /// <summary>Gets the box of a tile's check box, in the corner of its picture.</summary>
    /// <param name="look">The look.</param>
    /// <param name="cell">The tile's box.</param>
    /// <returns>The check box's box.</returns>
    public static LayoutRect CheckBoxBounds(ControlLook look, in LayoutRect cell)
    {
        var metrics = look.Metrics;
        return new(cell.X + metrics.Padding, cell.Y + metrics.Padding, metrics.CheckSize, metrics.CheckSize);
    }

    /// <summary>Gets a table's heading row.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <returns>The heading row.</returns>
    public static LayoutRect HeaderBounds(ControlLook look, Table table)
    {
        var line = look.Metrics.Line;
        var inner = table.Bounds.Inflate(-line, -line);
        return inner with { Height = Math.Min(inner.Height, look.Metrics.RowHeight) };
    }

    /// <summary>Gets a table's column widths for its width now, finding them again when its data or width has changed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <returns>The widths.</returns>
    public static List<double> Widths(ControlLook look, Table table)
    {
        var natural = Natural(look, table);
        var room = HeaderBounds(look, table).Width;
        var widths = table.Widths;
        if (widths.Count == natural.Count && Math.Abs(table.FittedTo - room) <= double.Epsilon)
        {
            return widths;
        }

        if (table.UserSized && widths.Count == natural.Count && widths.Count > 0)
        {
            Scale(widths, room / Math.Max(1, Sum(widths)));
            table.FittedTo = room;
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

        Scale(widths, room / total);
        return widths;
    }

    /// <summary>Starts resizing a table's column when a press is on the edge between two headings.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/> when the press is on an edge.</returns>
    public static bool StartResize(ControlLook look, Table table, double x, double y)
    {
        var edge = EdgeAt(look, table, x, y);
        if (edge < 0)
        {
            return false;
        }

        var widths = Widths(look, table);
        table.Resizing = edge;
        table.ResizeFrom = x;
        table.ResizeLeft = widths[edge];
        table.ResizeRight = widths[edge + 1];
        return true;
    }

    /// <summary>Follows a column resize: the column grows or shrinks and the one after it gives or takes the room, neither narrower than a button's half.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="x">The pointer's x.</param>
    public static void Resize(ControlLook look, Table table, double x)
    {
        var widths = Widths(look, table);
        var column = table.Resizing;
        if (column < 0 || column + 1 >= widths.Count)
        {
            return;
        }

        var least = look.Metrics.ButtonMinWidth >> 1;
        var both = table.ResizeLeft + table.ResizeRight;
        var left = Math.Clamp(table.ResizeLeft + (x - table.ResizeFrom), least, Math.Max(least, both - least));
        widths[column] = left;
        widths[column + 1] = both - left;
        table.UserSized = true;
        table.Invalidate(false);
    }

    /// <summary>Gets the column whose right edge, between two headings, is under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The column, or -1.</returns>
    public static int EdgeAt(ControlLook look, Table table, double x, double y)
    {
        var header = HeaderBounds(look, table);
        if (!header.Contains(x, y))
        {
            return -1;
        }

        var widths = Widths(look, table);
        var grip = (look.Metrics.Spacing >> 1) + look.Metrics.Line;
        var at = header.X;
        for (var i = 0; i + 1 < widths.Count; i++)
        {
            at += widths[i];
            if (Math.Abs(x - at) <= grip)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the row under a point, or -1.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row.</returns>
    public static int RowAt(ControlLook look, IRowView view, double y)
    {
        var area = RowArea(look, view);
        if (y < area.Y || y >= area.Bottom)
        {
            return -1;
        }

        var row = (int)Math.Floor((y - area.Y + view.RowViewState.Scroll) / RowHeight(look, view));
        return row < view.RowCount ? row : -1;
    }

    /// <summary>Gets the most a view scrolls.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The most scroll.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static double MostScroll(ControlLook look, IRowView view) =>
        Math.Max(0, (view.RowCount * RowHeight(look, view)) - RowArea(look, view).Height);

    /// <summary>Gets the box of a tree row's open and close chevron.</summary>
    /// <param name="look">The look.</param>
    /// <param name="row">The row's box.</param>
    /// <param name="depth">How deep the row is.</param>
    /// <returns>The chevron's box.</returns>
    public static LayoutRect ChevronBounds(ControlLook look, in LayoutRect row, int depth)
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
    public static bool Hover(ElementHost host, IRowView view, double x, double y)
    {
        if (view is TileView tiles)
        {
            return HoverTile(host, tiles, x, y);
        }

        var row = RowAt(host.Look, view, y);
        var column = view is Table table && HeaderBounds(host.Look, table).Contains(x, y) ? ColumnAt(host.Look, table, x) : -1;
        if (view is Table edged)
        {
            edged.HoverEdge = EdgeAt(host.Look, edged, x, y);
        }

        var changed = row != view.RowViewState.HoverRow || (view is Table { HoverColumn: var lit } && lit != column);
        if (!changed)
        {
            return false;
        }

        view.RowViewState.HoverRow = row;
        if (view is Table hovered)
        {
            hovered.HoverColumn = column;
        }

        view.Invalidate(false);
        return true;
    }

    /// <summary>Puts out what is lit in a view the pointer left.</summary>
    /// <param name="view">The view.</param>
    public static void Leave(IRowView view)
    {
        view.RowViewState.HoverRow = -1;
        if (view is TileView tiles)
        {
            tiles.HoverTile = -1;
        }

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
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static void Press(ElementHost host, IRowView view, double x, double y) => Press(host, view, x, y, false);

    /// <summary>
    /// Acts on a press in a view: a heading asks for its order, a chevron opens or closes its item, and a row becomes current. In a
    /// tile view with check boxes, a press on a tile's box turns its check over and a press with Shift held checks the tiles from
    /// the last one turned over.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <param name="extend">Whether Shift was held.</param>
    public static void Press(ElementHost host, IRowView view, double x, double y, bool extend)
    {
        var look = host.Look;
        if (view is Table table && HeaderBounds(look, table).Contains(x, y))
        {
            if (!StartResize(look, table, x, y))
            {
                table.SortBy(ColumnAt(look, table, x));
            }

            return;
        }

        if (view is TileView tiles)
        {
            PressTile(look, tiles, x, y, extend);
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
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool Key(ElementHost host, IRowView view, Key key) => Key(host, view, key, KeyModifiers.None);

    /// <summary>
    /// Lets a view use a key: the arrows, page keys, Home and End move the current row, Enter opens it, and a tree's Left and Right
    /// close and open. In a tile view with check boxes, Space turns the current tile's check over, and Shift with Space or a key that
    /// moves checks the tiles from the last one turned over.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, IRowView view, Key key, KeyModifiers held)
    {
        if (key == Core.Input.Key.Enter)
        {
            view.ActivateRow();
            return view.CurrentRow >= 0;
        }

        if (view is TileView tiles && TileViewKey(tiles, key, (held & KeyModifiers.Shift) != 0))
        {
            RowIntoView(host, view);
            return true;
        }

        if (view is TreeView tree && TreeKey(tree, key))
        {
            RowIntoView(host, view);
            return true;
        }

        var current = view.CurrentRow;
        var page = Math.Max(1, (int)(RowArea(host.Look, view).Height / RowHeight(host.Look, view)) - 1);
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

        view.ChooseRow(Math.Clamp(row, 0, LastChoosable(view)));
        RowIntoView(host, view);
        return true;
    }

    /// <summary>Scrolls a view by the wheel.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="by">How far down; negative scrolls up.</param>
    /// <returns>The new scroll, which may be the old one at an end.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static double ScrollBy(ElementHost host, IRowView view, double by) => Math.Clamp(view.RowViewState.Scroll + by, 0, MostScroll(host.Look, view));

    /// <summary>Scrolls a view so its current row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    public static void RowIntoView(ElementHost host, IRowView view)
    {
        ShowCurrentRow(host.Look, view);
        view.Invalidate(false);
    }

    /// <summary>Scrolls a view about to be drawn to a selection the app moved since it was last drawn.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view, placed at its final bounds.</param>
    internal static void FollowSelection(ControlLook look, IRowView view)
    {
        var state = view.RowViewState;
        if (state is { SelectionMoved: true, FollowsSelection: true } && view.CurrentRow >= 0)
        {
            ShowCurrentRow(look, view);
        }

        state.SelectionMoved = false;
    }

    /// <summary>Scrolls a view just far enough to show its current row.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    private static void ShowCurrentRow(ControlLook look, IRowView view)
    {
        // The area comes first, as it settles how many tiles fit across and so which row a tile is in.
        var height = RowArea(look, view).Height;
        var row = RowHeight(look, view);
        var top = view.CurrentRow * row;

        // A view shorter than a row cannot show all of it, so it shows the row's top.
        view.RowViewState.Scroll = Math.Clamp(Math.Clamp(view.RowViewState.Scroll, Math.Min(top + row - height, top), top), 0, MostScroll(look, view));
    }

    /// <summary>Gets the last row the user can choose, which is not one that stands for items still to come.</summary>
    /// <param name="view">The view, which has rows.</param>
    /// <returns>The row.</returns>
    private static int LastChoosable(IRowView view)
    {
        var last = view.RowCount - 1;
        while (view is TreeView tree && last > 0 && tree.Rows[last].Node.IsMore)
        {
            last--;
        }

        return last;
    }

    /// <summary>Lights the tile under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit tile changed.</returns>
    private static bool HoverTile(ElementHost host, TileView tiles, double x, double y)
    {
        var tile = TileAt(host.Look, tiles, x, y);
        if (tile == tiles.HoverTile)
        {
            return false;
        }

        tiles.HoverTile = tile;
        tiles.Invalidate(false);
        return true;
    }

    /// <summary>Acts on a press on a tile: it becomes current, a press on its check box turns its check over, and Shift checks a range.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <param name="extend">Whether Shift was held.</param>
    private static void PressTile(ControlLook look, TileView tiles, double x, double y, bool extend)
    {
        var tile = TileAt(look, tiles, x, y);
        if (extend)
        {
            ExtendChecks(tiles, tiles.SelectedIndex, tile);
        }

        tiles.Choose(tile);
        if (!extend && tile >= 0 && CheckBoxBounds(look, TileBounds(look, tiles, tile)).Contains(x, y))
        {
            tiles.Toggle(tile);
        }
    }

    /// <summary>Checks the tiles from the last one the user turned over, or else from the tile that was current, to a tile.</summary>
    /// <param name="tiles">The view.</param>
    /// <param name="previous">The tile that was current.</param>
    /// <param name="to">The tile the range ends at.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static void ExtendChecks(TileView tiles, int previous, int to) =>
        tiles.CheckRange(tiles.CheckAnchor >= 0 ? tiles.CheckAnchor : Math.Max(0, previous), to);

    /// <summary>
    /// Handles a tile view's own keys: Space turns the current tile's check over, and the keys of <see cref="TileKey"/> move the
    /// current tile, with Shift checking the tiles from the last one turned over to the new current tile.
    /// </summary>
    /// <param name="tiles">The view.</param>
    /// <param name="key">The key.</param>
    /// <param name="extend">Whether Shift is held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool TileViewKey(TileView tiles, Key key, bool extend)
    {
        if (key == Core.Input.Key.Space && tiles.IsMultiSelect)
        {
            var current = tiles.SelectedIndex;
            if (extend)
            {
                ExtendChecks(tiles, current, current);
            }
            else
            {
                tiles.Toggle(current);
            }

            return current >= 0;
        }

        var before = tiles.SelectedIndex;
        if (!TileKey(tiles, key))
        {
            return false;
        }

        if (extend)
        {
            ExtendChecks(tiles, before, tiles.SelectedIndex);
        }

        return true;
    }

    /// <summary>Handles a tile view's own keys: Left and Right move a tile, Up and Down a row, Home and End to the ends.</summary>
    /// <param name="tiles">The view.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool TileKey(TileView tiles, Key key)
    {
        var current = Math.Max(0, tiles.SelectedIndex);
        var to = key switch
        {
            Core.Input.Key.Left => current - 1,
            Core.Input.Key.Right => current + 1,
            Core.Input.Key.Up => current - tiles.Columns,
            Core.Input.Key.Down => tiles.SelectedIndex < 0 ? 0 : current + tiles.Columns,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => tiles.Tiles.Count - 1,
            _ => int.MinValue,
        };

        if (to == int.MinValue || tiles.Tiles.Count == 0)
        {
            return false;
        }

        tiles.Choose(Math.Clamp(to, 0, tiles.Tiles.Count - 1));
        return true;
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
        key == Core.Input.Key.Space || (key == Core.Input.Key.Right && node.CanOpen && !open) || (key == Core.Input.Key.Left && open);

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

    /// <summary>Scales widths by a factor.</summary>
    /// <param name="widths">The widths.</param>
    /// <param name="factor">The factor.</param>
    private static void Scale(List<double> widths, double factor)
    {
        for (var i = 0; i < widths.Count; i++)
        {
            widths[i] *= factor;
        }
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
