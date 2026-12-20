// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Reads the rows of a list, tree, table or tile view to a screen reader, one part for each row or tile.</summary>
public static class RowParts
{
    /// <summary>Between the cells of a table row as a reader says it.</summary>
    private const string CellSeparator = ", ";

    /// <summary>Describes a row of a list.</summary>
    /// <param name="look">The look.</param>
    /// <param name="list">The list.</param>
    /// <param name="index">The row.</param>
    /// <returns>The row as a reader reads it.</returns>
    public static AccessiblePart Describe(ControlLook look, ListView list, int index)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(list);
        var area = ListPainter.RowArea(look, list.Bounds);
        var height = (double)look.Metrics.RowHeight;
        var states = list.IsMultiSelect && list.CheckedRows.Contains(index) ? AccessibleStates.Checked : AccessibleStates.None;
        LayoutRect box = new(area.X, area.Y + (index * height) - list.Scroll, area.Width, height);
        return new(list.Items[index], string.Empty, index == list.SelectedIndex, false, box) { States = states, IsCheckable = list.IsMultiSelect };
    }

    /// <summary>Describes a shown row of a tree.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="index">The row.</param>
    /// <returns>The row as a reader reads it.</returns>
    public static AccessiblePart Describe(ControlLook look, TreeView tree, int index)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var node = tree.Rows[index].Node;
        var states = AccessibleStates.None;
        if (node.CanOpen)
        {
            states = tree.IsExpanded(node) ? AccessibleStates.Expandable | AccessibleStates.Expanded : AccessibleStates.Expandable;
        }

        return new(node.IsMore ? tree.LoadingText : node.Text, string.Empty, index == tree.CurrentRow, false, Bounds(look, tree, index)) { States = states };
    }

    /// <summary>Describes a row of a table: each cell after its column's heading.</summary>
    /// <param name="look">The look.</param>
    /// <param name="table">The table.</param>
    /// <param name="index">The row.</param>
    /// <returns>The row as a reader reads it.</returns>
    public static AccessiblePart Describe(ControlLook look, Table table, int index)
    {
        ArgumentNullException.ThrowIfNull(table);
        return new(WordsOf(table, table.Rows[index]), string.Empty, index == table.SelectedIndex, false, Bounds(look, table, index));
    }

    /// <summary>Describes a tile.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="index">The tile.</param>
    /// <returns>The tile as a reader reads it.</returns>
    public static AccessiblePart Describe(ControlLook look, TileView tiles, int index)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        var states = tiles.IsMultiSelect && tiles.IsChecked(index) ? AccessibleStates.Checked : AccessibleStates.None;
        var box = ElementRows.TileBounds(look, tiles, index);
        return new(tiles.Tiles[index].Caption, string.Empty, index == tiles.SelectedIndex, false, box) { States = states, IsCheckable = tiles.IsMultiSelect };
    }

    /// <summary>Finds the row of a list under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="list">The list.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row, or -1.</returns>
    public static int At(ControlLook look, ListView list, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(list);
        if (!ListPainter.RowArea(look, list.Bounds).Contains(x, y))
        {
            return -1;
        }

        var row = ListPainter.RowAt(look, list.Bounds, list.Scroll, y);
        return row < list.Items.Count ? row : -1;
    }

    /// <summary>Finds the row of a tree or table under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row, or -1.</returns>
    public static int At(ControlLook look, IRowView view, double x, double y) =>
        ElementRows.RowArea(look, view).Contains(x, y) ? ElementRows.RowAt(look, view, y) : -1;

    /// <summary>Chooses a row of a list and scrolls to it, as a click does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="index">The row.</param>
    /// <returns><see langword="true"/> when the list took the choice.</returns>
    public static bool Choose(ElementHost host, ListView list, int index)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(list);
        if (!list.IsEnabled || index < 0 || index >= list.Items.Count)
        {
            return false;
        }

        list.Choose(index);
        list.Toggle(index);
        ElementScrolling.RowIntoView(host, list);
        return true;
    }

    /// <summary>Chooses a row of a tree or table and scrolls to it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="index">The row.</param>
    /// <returns><see langword="true"/> when the view took the choice.</returns>
    public static bool Choose(ElementHost host, IRowView view, int index)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!view.IsEnabled || index < 0 || index >= view.RowCount)
        {
            return false;
        }

        view.ChooseRow(index);
        ElementRows.RowIntoView(host, view);
        return true;
    }

    /// <summary>Chooses a tile and scrolls to it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="index">The tile.</param>
    /// <returns><see langword="true"/> when the view took the choice.</returns>
    public static bool Choose(ElementHost host, TileView tiles, int index)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(tiles);
        if (!tiles.IsEnabled || index < 0 || index >= tiles.Tiles.Count)
        {
            return false;
        }

        tiles.Choose(index);
        tiles.Toggle(index);
        ElementRows.RowIntoView(host, tiles);
        return true;
    }

    /// <summary>Says a table's row: each cell after its column's heading.</summary>
    /// <param name="table">The table.</param>
    /// <param name="row">The row's cells.</param>
    /// <returns>The words.</returns>
    public static string WordsOf(Table table, IReadOnlyList<string> row)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(row);
        var words = new StringBuilder();
        for (var i = 0; i < row.Count; i++)
        {
            var heading = i < table.Columns.Count ? table.Columns[i] : string.Empty;
            _ = words.Append(i > 0 ? CellSeparator : string.Empty)
                .Append(heading)
                .Append(heading.Length > 0 ? " " : string.Empty)
                .Append(row[i]);
        }

        return words.ToString();
    }

    /// <summary>Gets the box of a row of a tree or table.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="index">The row.</param>
    /// <returns>The box.</returns>
    private static LayoutRect Bounds(ControlLook look, IRowView view, int index)
    {
        var area = ElementRows.RowArea(look, view);
        var height = ElementRows.RowHeight(look, view);
        return new(area.X, area.Y + (index * height) - view.RowViewState.Scroll, area.Width, height);
    }
}
