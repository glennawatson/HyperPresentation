// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a table's rows, choosing, activating and sorting.</summary>
public sealed class TableTests
{
    /// <summary>Three rows.</summary>
    private const int Three = 3;

    /// <summary>Two rows or signals.</summary>
    private const int Pair = 2;

    /// <summary>Verifies that choosing, activating and sorting signal, and a disabled table or a place out of range refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseActivateAndSort_Signal()
    {
        var table = new Table { Columns = ["Name", "Size"], Rows = [["a", "1"], ["b", "2"], ["c", "3"]] };
        var chosen = new List<int>();
        var opened = new List<int>();
        var sorts = new List<TableSort>();
        using var watchChosen = table.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        using var watchOpened = table.Activated.SubscribeSafe(opened.Add);
        using var watchSorted = table.Sorted.SubscribeSafe(sorts.Add);

        table.Activate();
        table.Choose(1);
        table.Choose(1);
        table.Choose(-1);
        table.Choose(Three);
        table.ChooseRow(0);
        table.Activate();
        table.ActivateRow();
        table.SortBy(0);
        table.SortBy(0);
        table.SortBy(1);
        table.SortBy(-1);
        table.SortBy(Three);
        table.IsEnabled = false;
        table.Choose(Pair);
        table.Activate();
        table.SortBy(0);

        await Assert.That(chosen.Count).IsEqualTo(Pair);
        await Assert.That(opened.Count).IsEqualTo(Pair);
        await Assert.That(sorts.Count).IsEqualTo(Three);
        await Assert.That(sorts[1].Descending).IsTrue();
        await Assert.That(sorts[2].Descending).IsFalse();
        await Assert.That(table.RowCount).IsEqualTo(Three);
        await Assert.That(table.CurrentRow).IsEqualTo(0);
    }

    /// <summary>Verifies that pressing a table's row chooses it, and a disabled table still draws its chosen row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OnARow_ChoosesIt()
    {
        var table = new Table { Columns = ["Name"], Rows = [["a"], ["b"], ["c"]] };
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);
        var area = ElementRows.RowArea(driver.Host.Look, table);

        ElementRows.Press(driver.Host, table, area.X + 1, area.Y + 1);
        table.IsEnabled = false;
        driver.Paint();

        await Assert.That(table.CurrentRow).IsEqualTo(0);
    }

    /// <summary>Verifies that clicking the header of a table with no columns sorts nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_OnTheHeaderWithNoColumns_SortsNothing()
    {
        var table = new Table { Rows = [["a"]] };
        var sorts = new List<TableSort>();
        using var watchSorted = table.Sorted.SubscribeSafe(sorts.Add);
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column);
        var header = ElementRows.HeaderBounds(driver.Host.Look, table);

        driver.ClickAt((int)header.X + 1, (int)header.Y + 1);

        await Assert.That(sorts).IsEmpty();
    }

    /// <summary>Verifies the selection follows the rows when they are replaced with fewer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rows_KeepTheSelectionInRange()
    {
        var table = new Table { Columns = ["Name"], Rows = [["a"], ["b"], ["c"]] };

        table.SelectedIndex = Three;
        var clamped = table.SelectedIndex;
        table.Rows = [["a"]];
        var fewer = table.SelectedIndex;
        table.Rows = null!;
        table.Columns = null!;
        table.SortColumn = AtRunTime.Value(-Three);

        await Assert.That(clamped).IsEqualTo(Pair);
        await Assert.That(fewer).IsEqualTo(0);
        await Assert.That(table.SelectedIndex).IsEqualTo(-1);
        await Assert.That(table.SortColumn).IsEqualTo(-1);
    }
}
