// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how lists of rows, tables, trees and tile views are measured, lit, pressed and keyed.</summary>
public sealed class ElementRowsTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The number of rows of a long list.</summary>
    private const int ManyRows = 40;

    /// <summary>The side of a tile.</summary>
    private const int TileSide = 48;

    /// <summary>The number of tiles.</summary>
    private const int TileCount = 9;

    /// <summary>Verifies that a table, a tree and a tile view are measured and take room by their rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_SizesEveryView()
    {
        var table = Table();
        var tree = Tree();
        var tiles = Tiles();
        var column = new Column();
        column.Add(table);
        column.Add(tree);
        column.Add(tiles);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;

        var tableSize = ElementRows.Measure(look, table);
        var treeSize = ElementRows.Measure(look, tree);
        var tileSize = ElementRows.Measure(look, tiles);
        var height = ElementRows.RowHeight(look, tiles);

        await Assert.That(tableSize.Width).IsGreaterThan(0);
        await Assert.That(treeSize.Height).IsGreaterThan(0);
        await Assert.That(tileSize.Width).IsGreaterThan(ElementRows.CellWidth(look, tiles));
        await Assert.That(height).IsGreaterThan(ElementRows.RowHeight(look, table));
    }

    /// <summary>Verifies that tiles are found under the pointer, lit, left, chosen by a press and moved by the keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TileView_PointerAndKeys()
    {
        var tiles = Tiles();
        var column = new Column();
        column.Add(tiles);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;
        var area = ElementRows.RowArea(look, tiles);
        var cell = ElementRows.CellWidth(look, tiles);
        driver.Host.Focus(tiles);

        var outside = ElementRows.TileAt(look, tiles, area.X - cell, area.Y + Near);
        var lit = driver.Move(area.X + Near, area.Y + Near);
        var still = driver.Move(area.X + Near + 1, area.Y + Near);
        var hovered = tiles.HoverTile;
        _ = driver.Move(area.X + cell + Near, area.Y + Near);
        driver.ClickAt(area.X + cell + Near, area.Y + Near);
        var chosen = tiles.SelectedIndex;
        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.End);
        var end = tiles.SelectedIndex;
        _ = driver.Key(Key.Home);
        var home = tiles.SelectedIndex;
        var other = driver.Key(Key.A);
        var empty = new TileView();
        ElementRows.Leave(tiles);

        await Assert.That(outside).IsEqualTo(-1);
        await Assert.That(lit).IsTrue();
        await Assert.That(still).IsFalse();
        await Assert.That(hovered).IsEqualTo(0);
        await Assert.That(chosen).IsEqualTo(1);
        await Assert.That(end).IsEqualTo(TileCount - 1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(other).IsFalse();
        await Assert.That(tiles.HoverTile).IsEqualTo(-1);
        await Assert.That(empty.Tiles.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a tile view with no tiles takes no tile keys and a first Down chooses the first tile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TileView_EmptyAndFirstKey()
    {
        var empty = new TileView();
        var tiles = Tiles();
        var column = new Column();
        column.Add(empty);
        column.Add(tiles);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(empty);
        var none = driver.Key(Key.Down);
        driver.Host.Focus(tiles);

        _ = driver.Key(Key.Down);
        var first = tiles.SelectedIndex;
        var enter = driver.Key(Key.Enter);

        await Assert.That(none).IsFalse();
        await Assert.That(first).IsEqualTo(0);
        await Assert.That(enter).IsTrue();
    }

    /// <summary>Verifies that a list's keys move the current row, page, jump to the ends and are refused when nothing can move.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_KeysMoveTheCurrentRow()
    {
        var table = Table();
        var empty = new Table { Columns = ["A"] };
        var column = new Column();
        column.Add(table);
        column.Add(empty);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(table);

        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        var down = table.SelectedIndex;
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.PageDown);
        var paged = table.SelectedIndex;
        _ = driver.Key(Key.PageUp);
        _ = driver.Key(Key.End);
        var end = table.SelectedIndex;
        _ = driver.Key(Key.Home);
        var home = table.SelectedIndex;
        var other = driver.Key(Key.A);
        driver.Host.Focus(empty);
        var none = driver.Key(Key.Down);
        var enterNothing = driver.Key(Key.Enter);

        await Assert.That(down).IsGreaterThan(0);
        await Assert.That(paged).IsGreaterThan(down - 1);
        await Assert.That(end).IsEqualTo(ManyRows - 1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(other).IsFalse();
        await Assert.That(none).IsFalse();
        await Assert.That(enterNothing).IsFalse();
    }

    /// <summary>Verifies that the heading is lit, its edge is found, a drag on an edge resizes two columns, and leaving puts it all out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_HeadingHoverAndResize()
    {
        var table = Table();
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;
        var header = ElementRows.HeaderBounds(look, table);
        var widths = ElementRows.Widths(look, table);
        var edge = header.X + widths[0];

        _ = driver.Move(header.X + Near, header.Y + Near);
        var column0 = table.HoverColumn;
        var lit = driver.Move(edge, header.Y + Near);
        var hoverEdge = table.HoverEdge;
        var edgeIndex = ElementRows.EdgeAt(look, table, edge, header.Y + Near);
        var off = ElementRows.EdgeAt(look, table, header.X - Near, header.Y + Near);
        var inRows = ElementRows.EdgeAt(look, table, edge, header.Bottom + Near);
        _ = driver.Down(edge, header.Y + Near);
        var resizing = table.Resizing;
        var dragged = driver.Move(edge + Near + Near, header.Y + Near);
        _ = driver.Up(edge + Near + Near, header.Y + Near);
        var widened = ElementRows.Widths(look, table)[0];
        ElementRows.Resize(look, table, 0);
        table.Resizing = -1;
        ElementRows.Resize(look, table, 0);
        driver.Layout();
        driver.Resize((int)header.Width >> 1, (int)header.Width);
        _ = ElementRows.Widths(look, table);
        ElementRows.Leave(table);

        await Assert.That(column0).IsEqualTo(0);
        await Assert.That(lit).IsTrue();
        await Assert.That(hoverEdge).IsEqualTo(0);
        await Assert.That(edgeIndex).IsEqualTo(0);
        await Assert.That(off).IsEqualTo(-1);
        await Assert.That(inRows).IsEqualTo(-1);
        await Assert.That(resizing).IsEqualTo(0);
        await Assert.That(dragged).IsTrue();
        await Assert.That(widened).IsGreaterThan(widths[0] - 1);
        await Assert.That(table.HoverColumn).IsEqualTo(-1);
    }

    /// <summary>Verifies that a tree's keys turn items over and step in and out, and the arrows refuse a leaf with no parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_KeyEdges()
    {
        var tree = Tree();
        var column = new Column();
        column.Add(tree);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(tree);

        _ = driver.Key(Key.Down);
        var leafRight = driver.Key(Key.Right);
        var rootLeft = driver.Key(Key.Left);
        _ = driver.Key(Key.Space);
        var opened = tree.IsExpanded(tree.Roots[0]);
        _ = driver.Key(Key.Down);
        var leafRightAgain = driver.Key(Key.Right);
        var leafLeft = driver.Key(Key.Left);
        _ = driver.Key(Key.Space);
        _ = driver.Wheel(-1);
        var scrolled = ElementRows.ScrollBy(driver.Host, tree, 1);

        await Assert.That(leafRight).IsTrue();
        await Assert.That(rootLeft).IsTrue();
        await Assert.That(opened).IsTrue();
        await Assert.That(leafRightAgain).IsFalse();
        await Assert.That(leafLeft).IsTrue();
        await Assert.That(scrolled).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that a press under a tree row that is not its chevron only chooses it, and rows past the end are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_ChoosesRowsAndIgnoresGaps()
    {
        var tree = Tree();
        var table = Table();
        var column = new Column();
        column.Add(tree);
        column.Add(table);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;
        var area = ElementRows.RowArea(look, tree);

        driver.ClickAt(area.Right - Near, area.Y + Near);
        var chosen = tree.SelectedNode;
        driver.ClickAt(area.Right - Near, area.Bottom - Near);
        var below = ElementRows.RowAt(look, tree, area.Bottom + Near);
        var above = ElementRows.RowAt(look, tree, area.Y - Near);
        _ = driver.Move(area.Right - Near, area.Y + Near);
        _ = driver.Move(area.Right - Near, area.Y + Near);
        ElementRows.Leave(tree);
        ElementRows.RowIntoView(driver.Host, table);

        await Assert.That(chosen).IsEqualTo(tree.Roots[0]);
        await Assert.That(below).IsEqualTo(-1);
        await Assert.That(above).IsEqualTo(-1);
    }

    /// <summary>Verifies that showing the chosen row of a table too short for one row does not fail.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RowIntoView_TableShorterThanARow_DoesNotFail()
    {
        var table = Table();
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);
        ElementLayout.Arrange(driver.Host.Look, table, new(0, 0, TileSide * Near, Near));
        table.ChooseRow(Near);

        ElementRows.RowIntoView(driver.Host, table);

        await Assert.That(table.RowViewState.Scroll).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that a table whose rows are shorter than its columns still measures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_ShortRowsStillMeasure()
    {
        var table = new Table { Columns = ["Name", "Pages", "Changed"], Rows = [["Only name"], ["Two", "2"]] };
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);

        driver.Paint();

        await Assert.That(ElementRows.Widths(driver.Host.Look, table).Count).IsEqualTo(Near);
    }

    /// <summary>Makes a table of many rows.</summary>
    /// <returns>The table.</returns>
    private static Table Table()
    {
        var rows = new List<IReadOnlyList<string>>();
        for (var i = 0; i < ManyRows; i++)
        {
            rows.Add([$"Row {i}", i.ToString(System.Globalization.CultureInfo.InvariantCulture), "Today"]);
        }

        return new() { Columns = ["Name", "Pages", "Changed"], Rows = rows, VisibleRows = Near + Near };
    }

    /// <summary>Makes a tree of two roots, the first with children.</summary>
    /// <returns>The tree.</returns>
    private static TreeView Tree() => new() { Roots = [new("Chapters", [new("Opening"), new("Closing")]), new("Notes")] };

    /// <summary>Makes a tile view of several tiles.</summary>
    /// <returns>The tiles.</returns>
    private static TileView Tiles()
    {
        var tiles = new List<Tile>();
        for (var i = 0; i < TileCount; i++)
        {
            tiles.Add(new($"Tile {i}", null));
        }

        return new() { Tiles = tiles, TileSize = TileSide };
    }
}
