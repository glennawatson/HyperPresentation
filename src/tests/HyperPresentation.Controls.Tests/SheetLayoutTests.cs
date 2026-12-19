// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the sheet layout: rows for each arrangement, and finding sheets by band, area and point.</summary>
public sealed class SheetLayoutTests
{
    /// <summary>The sheets of most tests, an odd number so a spread ends on a lone sheet.</summary>
    private const int Sheets = 5;

    /// <summary>The scale that makes a letter sheet 62 by 80 pixels.</summary>
    private const float Scale = 0.1F;

    /// <summary>The gap between sheets.</summary>
    private const double Gap = 10;

    /// <summary>The margin round the sheets.</summary>
    private const double Edge = 20;

    /// <summary>The viewport width.</summary>
    private const double Viewport = 400;

    /// <summary>A sheet's height at the test scale.</summary>
    private const double SheetHeight = 80;

    /// <summary>The sheets of a long layout.</summary>
    private const int Many = 40;

    /// <summary>A small distance in the same units as the layout.</summary>
    private const double Nudge = 2;

    /// <summary>A letter sheet's width in points.</summary>
    private const float LetterWidth = 612;

    /// <summary>A letter sheet's height in points.</summary>
    private const float LetterHeight = 792;

    /// <summary>The sheet in the middle of the test sheets.</summary>
    private const int Middle = 2;

    /// <summary>The fourth sheet.</summary>
    private const int Fourth = 3;

    /// <summary>The last of the test sheets.</summary>
    private const int Last = Sheets - 1;

    /// <summary>A distance far beyond any layout.</summary>
    private const double Far = 100_000;

    /// <summary>Verifies that a layout is stale until arranged, matches only what it was made with, and goes stale when forgotten.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Matches_OnlyTheSourceAndOptionsItWasArrangedWith()
    {
        using var source = new ScriptedSource(Sheets);
        using var other = new ScriptedSource(Sheets);
        var layout = new SheetLayout();
        var options = Options(SheetArrangement.Column);
        var before = layout.Matches(source, options);

        layout.Measure(source, SheetArrangement.Column);
        layout.Arrange(source, options);

        await Assert.That(before).IsFalse();
        await Assert.That(layout.Matches(source, options)).IsTrue();
        await Assert.That(layout.Matches(other, options)).IsFalse();
        await Assert.That(layout.Matches(source, Options(SheetArrangement.Row))).IsFalse();
        await Assert.That(layout.Source).IsSameReferenceAs(source);
        await Assert.That(layout.Options).IsEqualTo(options);

        layout.Forget();

        await Assert.That(layout.IsStale).IsTrue();
        await Assert.That(layout.Matches(source, options)).IsFalse();
    }

    /// <summary>Verifies that no source, or a disposed one, gives an empty layout that finds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyLayout_FindsNothing()
    {
        using var disposed = new ScriptedSource(Sheets);
        disposed.MarkDisposed();
        var layout = new SheetLayout();

        layout.Measure(null, SheetArrangement.Column);
        layout.Arrange(null, Options(SheetArrangement.Column));
        layout.Between(0, Far, out var first, out var last);
        var rowTop = layout.RowTopOf(0);
        var hit = layout.HitTest(0, 0);
        var nearest = layout.NearestTo(0, 0);
        var counted = layout.Count;
        var height = layout.ExtentHeight;
        layout.Measure(disposed, SheetArrangement.Row);
        layout.Arrange(disposed, Options(SheetArrangement.Row));
        layout.Within(new(0, 0, Far, Far), out var firstAcross, out var lastAcross);

        await Assert.That(counted).IsEqualTo(0);
        await Assert.That(height).IsEqualTo(0);
        await Assert.That(first).IsEqualTo(-1);
        await Assert.That(last).IsEqualTo(-1 - 1);
        await Assert.That(rowTop).IsEqualTo(0);
        await Assert.That(hit).IsEqualTo(-1);
        await Assert.That(nearest).IsEqualTo(-1);
        await Assert.That(layout.Count).IsEqualTo(0);
        await Assert.That(firstAcross).IsEqualTo(-1);
        await Assert.That(lastAcross).IsEqualTo(-1 - 1);
    }

    /// <summary>Verifies that measuring a smaller source after a larger one keeps the arrays and counts only the new sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_ASmallerSourceReusesTheArrays()
    {
        using var many = new ScriptedSource(Many);
        using var few = new ScriptedSource(Sheets);
        var layout = new SheetLayout();
        layout.Measure(many, SheetArrangement.Column);

        layout.Measure(few, SheetArrangement.Column);
        layout.Arrange(few, Options(SheetArrangement.Column));

        await Assert.That(layout.Count).IsEqualTo(Sheets);
        await Assert.That(layout.RowCount).IsEqualTo(Sheets);
        await Assert.That(layout.TallestSheet).IsGreaterThan(0);
        await Assert.That(layout.WidestSheet).IsGreaterThan(0);
        await Assert.That(layout.WidestRow).IsEqualTo(layout.WidestSheet);
        await Assert.That(layout.MostInRow).IsEqualTo(1);
    }

    /// <summary>Verifies the rows each arrangement makes of an odd number of sheets, and the sheets in each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrangements_MakeTheirRows()
    {
        using var source = new ScriptedSource(Sheets);
        var column = Laid(source, SheetArrangement.Column);
        var spread = Laid(source, SheetArrangement.Spread);
        var covered = Laid(source, SheetArrangement.CoveredSpread);
        var row = Laid(source, SheetArrangement.Row);

        await Assert.That(column.RowCount).IsEqualTo(Sheets);
        await Assert.That(spread.RowCount).IsEqualTo(Middle + 1);
        await Assert.That(spread.MostInRow).IsEqualTo(Middle);
        await Assert.That(spread.RowTopOf(1)).IsEqualTo(spread.RowTopOf(0));
        await Assert.That(spread.RowTopOf(Fourth)).IsEqualTo(spread.RowTopOf(Middle));
        await Assert.That(spread.RowTopOf(Last)).IsGreaterThan(spread.RowTopOf(Fourth));
        await Assert.That(covered.RowCount).IsEqualTo(Middle + 1);
        await Assert.That(covered.RowTopOf(1)).IsEqualTo(covered.RowTopOf(Middle));
        await Assert.That(covered.RowTopOf(0)).IsLessThan(covered.RowTopOf(1));
        await Assert.That(row.RowCount).IsEqualTo(1);
        await Assert.That(row.MostInRow).IsEqualTo(Sheets);
        await Assert.That(row.IsRow).IsTrue();
        await Assert.That(column.IsRow).IsFalse();
        await Assert.That(row.LeadOf(Middle)).IsEqualTo(row.BoundsOf(Middle).X);
        await Assert.That(column.LeadOf(Middle)).IsEqualTo(column.RowTopOf(Middle));
        await Assert.That(column.SizeOf(0)).IsEqualTo(new(LetterWidth, LetterHeight));
        await Assert.That(column.ExtentWidth).IsEqualTo(Viewport);
    }

    /// <summary>Verifies that a band finds the sheets in it, and nothing when it is empty, above the first row or past the last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Between_FindsTheSheetsOfABand()
    {
        using var source = new ScriptedSource(Sheets);
        var layout = Laid(source, SheetArrangement.Column);
        var second = layout.BoundsOf(1);
        var third = layout.BoundsOf(Middle);

        layout.Between(second.Y + 1, third.Y + 1, out var first, out var last);
        layout.Between(Far, 0, out var invertedFirst, out var invertedLast);
        layout.Between(layout.ExtentHeight + Far, layout.ExtentHeight + Far + Far, out var pastFirst, out var pastLast);
        layout.Between(0, Edge - 1, out var aboveFirst, out var aboveLast);
        layout.Between(0, Far, out var allFirst, out var allLast);
        layout.Between(second.Y + 1, second.Y + Nudge, out var oneFirst, out var oneLast);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(last).IsEqualTo(Middle);
        await Assert.That(invertedFirst).IsEqualTo(-1);
        await Assert.That(invertedLast).IsEqualTo(-1 - 1);
        await Assert.That(pastFirst).IsEqualTo(-1);
        await Assert.That(pastLast).IsEqualTo(-1 - 1);
        await Assert.That(aboveFirst).IsEqualTo(-1);
        await Assert.That(aboveLast).IsEqualTo(-1 - 1);
        await Assert.That(allFirst).IsEqualTo(0);
        await Assert.That(allLast).IsEqualTo(Last);
        await Assert.That(oneFirst).IsEqualTo(1);
        await Assert.That(oneLast).IsEqualTo(1);
    }

    /// <summary>Verifies that sheets of one row are found across by area: some, none above or below, none left or right, and none in a gap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Within_FindsTheSheetsOfARowByArea()
    {
        using var source = new ScriptedSource(Sheets);
        var layout = Laid(source, SheetArrangement.Row);
        var second = layout.BoundsOf(1);
        var third = layout.BoundsOf(Middle);
        var top = layout.BoundsOf(0).Y;

        layout.Within(new(second.X + 1, top, third.X - second.X, 1), out var first, out var last);
        layout.Within(new(0, top - Edge, Viewport, 1), out var aboveFirst, out var aboveLast);
        layout.Within(new(0, top + SheetHeight + Gap, Viewport, 1), out var belowFirst, out var belowLast);
        layout.Within(new(0, top, Viewport, SheetHeight), out var allFirst, out var allLast);
        layout.Within(new(second.Right + Nudge, top, 1, 1), out var gapFirst, out var gapLast);
        layout.Within(new(Viewport - 1, top, 1, 1), out var rightFirst, out var rightLast);
        layout.Within(new(0, top, 1, 1), out var leftFirst, out var leftLast);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(last).IsEqualTo(Middle);
        await Assert.That(aboveFirst).IsEqualTo(-1);
        await Assert.That(aboveLast).IsEqualTo(-1 - 1);
        await Assert.That(belowFirst).IsEqualTo(-1);
        await Assert.That(belowLast).IsEqualTo(-1 - 1);
        await Assert.That(allFirst).IsEqualTo(0);
        await Assert.That(allLast).IsEqualTo(Last);
        await Assert.That(gapFirst).IsEqualTo(-1);
        await Assert.That(gapLast).IsEqualTo(-1 - 1);
        await Assert.That(rightFirst).IsEqualTo(-1);
        await Assert.That(rightLast).IsEqualTo(-1 - 1);
        await Assert.That(leftFirst).IsEqualTo(-1);
        await Assert.That(leftLast).IsEqualTo(-1 - 1);
    }

    /// <summary>Verifies that a column area finds its sheets by band.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Within_ForAColumnIsABand()
    {
        using var source = new ScriptedSource(Sheets);
        var layout = Laid(source, SheetArrangement.Column);
        var second = layout.BoundsOf(1);

        layout.Within(new(0, second.Y + 1, 1, 1), out var first, out var last);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(last).IsEqualTo(1);
    }

    /// <summary>Verifies that a point finds the sheet under it, and no sheet in a gap or outside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTest_FindsTheSheetUnderAPoint()
    {
        using var source = new ScriptedSource(Sheets);
        var column = Laid(source, SheetArrangement.Column);
        var row = Laid(source, SheetArrangement.Row);
        var inColumn = column.BoundsOf(Middle);
        var inRow = row.BoundsOf(Fourth);

        await Assert.That(column.HitTest(inColumn.X + 1, inColumn.Y + 1)).IsEqualTo(Middle);
        await Assert.That(column.HitTest(inColumn.X - 1, inColumn.Y + 1)).IsEqualTo(-1);
        await Assert.That(column.HitTest(inColumn.X + 1, inColumn.Bottom + 1)).IsEqualTo(-1);
        await Assert.That(row.HitTest(inRow.X + 1, inRow.Y + 1)).IsEqualTo(Fourth);
        await Assert.That(row.HitTest(inRow.X - 1, inRow.Y + 1)).IsEqualTo(-1);
    }

    /// <summary>Verifies that the nearest sheet in a column, a spread or a row is the one in the row at the height and nearest across.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NearestTo_FindsTheNearestSheet()
    {
        using var source = new ScriptedSource(Sheets);
        var column = Laid(source, SheetArrangement.Column);
        var spread = Laid(source, SheetArrangement.Spread);
        var row = Laid(source, SheetArrangement.Row);
        var left = spread.BoundsOf(Middle);
        var right = spread.BoundsOf(Fourth);
        var third = row.BoundsOf(Middle);
        var fourth = row.BoundsOf(Fourth);

        await Assert.That(column.NearestTo(0, column.BoundsOf(Middle).Y + 1)).IsEqualTo(Middle);
        await Assert.That(column.NearestTo(0, Far)).IsEqualTo(Last);
        await Assert.That(spread.NearestTo(0, left.Y + 1)).IsEqualTo(Middle);
        await Assert.That(spread.NearestTo(Far, left.Y + 1)).IsEqualTo(Fourth);
        await Assert.That(spread.NearestTo(left.X + 1, left.Y + 1)).IsEqualTo(Middle);
        await Assert.That(spread.NearestTo(right.X + 1, left.Y + 1)).IsEqualTo(Fourth);
        await Assert.That(row.NearestTo(0, 0)).IsEqualTo(0);
        await Assert.That(row.NearestTo(fourth.X + 1, 0)).IsEqualTo(Fourth);
        await Assert.That(row.NearestTo(third.Right + Nudge, 0)).IsEqualTo(Middle);
        await Assert.That(row.NearestTo(third.Right + Gap - Nudge, 0)).IsEqualTo(Fourth);
        await Assert.That(row.NearestTo(Far, 0)).IsEqualTo(Last);
    }

    /// <summary>Verifies wrapped sheets fill each row across the view, and break into other rows as the view narrows or the zoom grows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrapped_FillsTheWidth()
    {
        using var source = new ScriptedSource(Sheets);
        var layout = Laid(source, SheetArrangement.Wrapped);
        var whole = layout.RowCount;
        var options = Options(SheetArrangement.Wrapped) with { ViewportWidth = Viewport / Middle };
        layout.Arrange(source, options);
        var rows = layout.RowCount;
        var most = layout.MostInRow;
        var third = layout.BoundsOf(Middle);
        layout.Arrange(source, options with { Scale = 1 });

        await Assert.That(whole).IsEqualTo(1);
        await Assert.That(rows).IsEqualTo(Fourth);
        await Assert.That(most).IsEqualTo(Middle);
        await Assert.That(third.Y).IsEqualTo(Edge + SheetHeight + Gap);
        await Assert.That(layout.RowCount).IsEqualTo(Sheets);
        await Assert.That(layout.MostInRow).IsEqualTo(1);
    }

    /// <summary>Verifies rows run from right to left when asked, and points and areas find the same sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightToLeft_StartsEachRowAtTheRight()
    {
        using var source = new ScriptedSource(Sheets);
        var row = new SheetLayout();
        row.Measure(source, SheetArrangement.Row);
        row.Arrange(source, Options(SheetArrangement.Row) with { IsRightToLeft = true });
        var second = row.BoundsOf(1);
        row.Within(new(second.X, second.Y, 1, 1), out var first, out var last);
        var spread = new SheetLayout();
        spread.Measure(source, SheetArrangement.Spread);
        spread.Arrange(source, Options(SheetArrangement.Spread) with { IsRightToLeft = true });

        await Assert.That(second.Right).IsLessThan(row.BoundsOf(0).X);
        await Assert.That(first).IsEqualTo(1);
        await Assert.That(last).IsEqualTo(1);
        await Assert.That(row.HitTest(second.X, second.Y)).IsEqualTo(1);
        await Assert.That(row.NearestTo(second.Right + Nudge, second.Y)).IsEqualTo(1);
        await Assert.That(row.NearestTo(row.BoundsOf(0).X - Nudge, second.Y)).IsEqualTo(0);
        await Assert.That(row.NearestTo(Far, 0)).IsEqualTo(0);
        await Assert.That(row.NearestTo(0, 0)).IsEqualTo(Last);
        await Assert.That(spread.BoundsOf(1).Right).IsLessThan(spread.BoundsOf(0).X);
    }

    /// <summary>Makes the options of a test layout.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <returns>The options.</returns>
    private static SheetLayoutOptions Options(SheetArrangement arrangement) => new(arrangement, Scale, Gap, Edge, Viewport);

    /// <summary>Measures and arranges the test sheets.</summary>
    /// <param name="source">The source.</param>
    /// <param name="arrangement">The arrangement.</param>
    /// <returns>The layout.</returns>
    private static SheetLayout Laid(ScriptedSource source, SheetArrangement arrangement)
    {
        var layout = new SheetLayout();
        layout.Measure(source, arrangement);
        layout.Arrange(source, Options(arrangement));
        return layout;
    }
}
