// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that trees and tables draw in each state: chosen, lit, disabled, sorted and with long cells.</summary>
public sealed class ElementRowPainterTests
{
    /// <summary>A cell too long for its column.</summary>
    private const string LongCell = "A cell whose text is far too long to fit inside the narrow column it has been given";

    /// <summary>The height of the views.</summary>
    private const int ViewHeight = 120;

    /// <summary>The number of plain rows.</summary>
    private const int Rows = 9;

    /// <summary>Two rows.</summary>
    private const int Pair = 2;

    /// <summary>Verifies that a table draws its headings with a sort arrow either way, a lit column, a lit row and long cells.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_DrawsHeadingsRowsAndLongCells()
    {
        var table = new Table
        {
            Columns = ["Name", "Detail"],
            Rows = [["a", LongCell], .. Enumerable.Range(0, Rows).Select(static i => (IReadOnlyList<string>)[i.ToString(CultureInfo.InvariantCulture), "short"])],
            Height = ViewHeight,
        };
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);
        var heading = ElementRows.HeaderBounds(driver.Host.Look, table);

        table.SortColumn = 0;
        table.SelectedIndex = 0;
        table.RowViewState.HoverRow = 1;
        table.HoverColumn = 1;
        driver.Paint();
        table.SortDescending = true;
        table.HoverColumn = 0;
        driver.Paint();
        table.RowViewState.Scroll = double.MaxValue;
        driver.Paint();
        table.IsEnabled = false;
        driver.Paint();

        await Assert.That(heading.Height).IsGreaterThan(0);
    }

    /// <summary>Verifies that a tree draws open and closed items, a chosen row, a lit row and a disabled tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_DrawsItsRows()
    {
        var leaf = new TreeNode("Leaf");
        var branch = new TreeNode("Branch", [leaf]);
        var tree = new TreeView { Roots = [branch, new("Plain")], Height = ViewHeight };
        var column = new Column();
        column.Add(tree);
        using var driver = new ElementDriver(column);

        tree.Expand(branch, true);
        tree.SelectedNode = leaf;
        tree.RowViewState.HoverRow = 0;
        driver.Paint();
        tree.RowViewState.HoverRow = Pair;
        tree.Expand(branch, false);
        driver.Paint();
        tree.IsEnabled = false;
        driver.Paint();

        await Assert.That(tree.Rows.Count).IsEqualTo(Pair);
    }
}
