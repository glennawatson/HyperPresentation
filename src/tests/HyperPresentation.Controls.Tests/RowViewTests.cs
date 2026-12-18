// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.WindowInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks tree views and tables.</summary>
public sealed class RowViewTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The tree's first root.</summary>
    private const string Chapters = "Chapters";

    /// <summary>The tree's second root.</summary>
    private const string Notes = "Notes";

    /// <summary>How near two widths must be to count as equal.</summary>
    private const double Near = 1e-6;

    /// <summary>The rows of a long table.</summary>
    private const int ManyRows = 100_000;

    /// <summary>Verifies that the tree's keys open items, step into and out of them, and close them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_KeysOpenStepAndClose()
    {
        using var window = new FakeWindow(Width, Height);
        var tree = Sample();
        using var ui = Open(window, tree);
        var chosen = new List<string>();
        using var watch = tree.SelectedNodeChanged.SubscribeSafe(node => chosen.Add(node.Text));
        ui.Host.Focus(tree);

        Press(window, Key.Down);
        Press(window, Key.Right);
        var opened = tree.RowCount;
        Press(window, Key.Right);
        Press(window, Key.Left);
        Press(window, Key.Left);
        var closed = tree.RowCount;
        Press(window, Key.Down);

        await Assert.That(opened).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(closed).IsEqualTo(1 + 1);
        await Assert.That(chosen).IsEquivalentTo([Chapters, "Opening", Chapters, Notes]);
    }

    /// <summary>Verifies that clicking a chevron opens its item, and Enter opens the current item for the app.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_ChevronOpensAndEnterActivates()
    {
        using var window = new FakeWindow(Width, Height);
        var tree = Sample();
        using var ui = Open(window, tree);
        var activated = new List<string>();
        using var watch = tree.Activated.SubscribeSafe(node => activated.Add(node.Text));
        var look = ui.Host.Look;
        var area = ElementRows.RowArea(look, tree);
        var chevron = ElementRows.ChevronBounds(look, area with { Height = look.Metrics.RowHeight }, 0);

        Click(window, chevron);
        Press(window, Key.Enter);

        await Assert.That(tree.IsExpanded(tree.Roots[0])).IsTrue();
        await Assert.That(activated).IsEquivalentTo([Chapters]);
    }

    /// <summary>Verifies that clicking a heading asks for its order, and again for the reverse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_HeadingsAskForOrder()
    {
        using var window = new FakeWindow(Width, Height);
        var table = new Table { Columns = ["Name", "Pages"], Rows = [["Guide", "12"], [Notes, "3"]] };
        using var ui = Open(window, table);
        var sorts = new List<TableSort>();
        using var watch = table.Sorted.SubscribeSafe(sorts.Add);
        var header = ElementRows.HeaderBounds(ui.Host.Look, table);
        var pages = header with { X = header.Right - 1 - 1, Width = 1 };

        Click(window, pages);
        Click(window, pages);

        await Assert.That(sorts).IsEquivalentTo([new TableSort(1, false), new TableSort(1, true)]);
        await Assert.That(table.SortColumn).IsEqualTo(1);
    }

    /// <summary>Verifies that a table's columns fill its width, the last taking the room left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_ColumnsFillWidth()
    {
        using var window = new FakeWindow(Width, Height);
        var table = new Table { Columns = ["Name", "Pages", "Changed"], Rows = [["A long document name", "120", "Today"]] };
        using var ui = Open(window, table);
        var look = ui.Host.Look;
        var widths = ElementRows.Widths(look, table);

        await Assert.That(widths.Sum()).IsEqualTo(ElementRows.HeaderBounds(look, table).Width).Within(Near);
        await Assert.That(widths[^1]).IsGreaterThan(widths[1]);
        await Assert.That(widths[0]).IsGreaterThan(widths[1]);
    }

    /// <summary>Verifies that a long table moves to its end with End and scrolls the last row into view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_LongTableScrollsToEnd()
    {
        using var window = new FakeWindow(Width, Height);
        var rows = new IReadOnlyList<string>[ManyRows];
        for (var i = 0; i < rows.Length; i++)
        {
            rows[i] = [i.ToString(System.Globalization.CultureInfo.InvariantCulture)];
        }

        var table = new Table { Columns = ["Row"], Rows = rows };
        using var ui = Open(window, table);
        ui.Host.Focus(table);

        Press(window, Key.End);
        Draw(window);

        await Assert.That(table.SelectedIndex).IsEqualTo(ManyRows - 1);
        await Assert.That(table.RowViewState.Scroll).IsEqualTo(ElementRows.MostScroll(ui.Host.Look, table));
    }

    /// <summary>Draws a tree beside a table in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsData(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-data.png", ElementsGallery.BuildData(), cancellationToken);
        var split = (SplitView)((Column)host.Content).Children[0];

        await Assert.That(split.Children[0]).IsTypeOf<TreeView>();
        await Assert.That(split.Children[1].Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Builds a small tree: a chapter list with two children, and a leaf.</summary>
    /// <returns>The tree.</returns>
    private static TreeView Sample() => new() { Roots = [new(Chapters, [new("Opening"), new("Closing")]), new(Notes)] };
}
