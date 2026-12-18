// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout creates every view of rows and the sheet view and sets every property they have.</summary>
public sealed class LayoutRowValuesTests
{
    /// <summary>Verifies the shared properties of every view of rows and of the sheet view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryView_TakesTheSharedProperties()
    {
        var view = new RowValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        IElement[] elements = [view.ListView, view.Table, view.TileView, view.TreeView, view.SheetView];

        foreach (var element in elements)
        {
            await Assert.That(SetValues.SharedOf(element)).IsEqualTo(SetValues.Shared).Because(element.Name);
        }
    }

    /// <summary>Verifies the properties of the list, tile and tree views.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListsTilesAndTrees_TakeTheirOwnProperties()
    {
        var view = new RowValuesView();
        var list = view.ListView;
        var tiles = view.TileView;
        var tree = view.TreeView;

        await Assert.That(SetValues.Line(list.Items, list.SelectedIndex, list.VisibleRows, list.IsMultiSelect, list.CheckedIndices)).IsEqualTo("[a,b] 1 4 True [1]");
        await Assert.That(SetValues.Line(list.BarVisibility, list.ScrollStep, list.ThumbSize)).IsEqualTo("Always 5 6");
        await Assert.That(SetValues.Line(tiles.Tiles.Count, tiles.Tiles[1].Caption, tiles.Tiles[1].Image!.Width, tiles.TileSize, tiles.SelectedIndex, tiles.IsMultiSelect))
            .IsEqualTo("2 b 1 64 1 True");
        await Assert.That(SetValues.Line(tiles.CheckedIndices, tiles.Columns, tiles.HoverTile, tiles.VisibleRows, tiles.BarVisibility, tiles.ScrollStep, tiles.ThumbSize))
            .IsEqualTo("[1] 3 1 4 Always 5 6");
        await Assert.That(SetValues.Line(tree.Roots[0].Text, tree.Roots[0].Children[0].Text, tree.SelectedNode!.Text, tree.VisibleRows)).IsEqualTo("Folder Inner Other 4");
        await Assert.That(SetValues.Line(tree.BarVisibility, tree.ScrollStep, tree.ThumbSize)).IsEqualTo("Always 5 6");
    }

    /// <summary>Verifies the properties of the table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_TakesItsOwnProperties()
    {
        var view = new RowValuesView();
        var table = view.Table;

        await Assert.That(SetValues.Line(table.Columns, table.Rows, table.SelectedIndex, table.SortColumn, table.SortDescending)).IsEqualTo("[a,b] [[1,2],[3,4]] 1 1 True");
        await Assert.That(SetValues.Line(table.NaturalColumns, table.NaturalRows, table.FittedTo, table.HoverColumn, table.HoverEdge, table.Resizing))
            .IsEqualTo("[a] [[1]] 100 1 1 1");
        await Assert.That(SetValues.Line(table.ResizeFrom, table.ResizeLeft, table.ResizeRight, table.UserSized, table.VisibleRows)).IsEqualTo("2 3 4 True 4");
        await Assert.That(SetValues.Line(table.BarVisibility, table.ScrollStep, table.ThumbSize)).IsEqualTo("Hidden 5 6");
    }

    /// <summary>Verifies the properties an app sets on the sheet view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetView_TakesItsSettings()
    {
        var view = new RowValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var sheets = view.SheetView;

        await Assert.That(sheets.Source).IsSameReferenceAs(model.Sheets);
        await Assert.That(sheets.Renderer).IsSameReferenceAs(model.Renderer);
        await Assert.That(sheets.Overlay).IsSameReferenceAs(model.Overlay);
        await Assert.That(SetValues.Line(sheets.Marks[0].Width, sheets.Marks[0].Kind, sheets.Tone.Paper, sheets.Tone.Ink, sheets.ShownArea.Height))
            .IsEqualTo($"3 Current {0x00101010U} {0x00EEEEEEU} 4");
        await Assert.That(SetValues.Line(sheets.PointerMode, sheets.Arrangement, sheets.Fit, sheets.Zoom, sheets.Label)).IsEqualTo("Choose Spread Page 2 Label");
    }

    /// <summary>Verifies the properties the sheet view also writes as it runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetView_TakesItsRunningState()
    {
        var view = new RowValuesView();
        var sheets = view.SheetView;

        await Assert.That(SetValues.Line(sheets.ScrollX, sheets.ScrollY, sheets.AnchorX, sheets.AnchorY, sheets.PendingSheet)).IsEqualTo("1 2 3 4 1");

        // Binding a source moves the view to its start, so the sheet the layout opens at is read before one is bound.
        await Assert.That(sheets.CurrentSheet).IsEqualTo(1);
        await Assert.That(SetValues.Line(sheets.Ease.IsRunning, sheets.Ease.To, sheets.Requested.ScaleKey, sheets.Requested.Viewport.Width, sheets.LastLookAhead.PreviewBytes))
            .IsEqualTo("True 2 5 3 6");
        await Assert.That(SetValues.Line(sheets.LookAheadSettled, sheets.SkipLookAhead, sheets.Requests, sheets.FallbackScale, sheets.FrameComplete)).IsEqualTo("True True 7 0.5 True");
        await Assert.That(SetValues.Line(sheets.LastTop, sheets.ScrollingDown, sheets.Dragging, sheets.DragX, sheets.DragY, sheets.DragScrollX, sheets.DragScrollY))
            .IsEqualTo("8 True Across 9 10 11 12");
        await Assert.That(SetValues.Line(sheets.PendingArea!.Value.Sheet, sheets.ChooseStart.Y)).IsEqualTo("1 3");
    }
}
