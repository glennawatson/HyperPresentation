// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// Where every sheet of a source sits, in device pixels from the top left of the whole: rows of one or two sheets down a column,
/// or as many as fit across the view, each centred across. Sheet boxes are whole pixels, the size their tiles render at, so tiles meet without seams. The view that
/// owns one lays it out again in place, keeping its arrays, so a zoom easing over many frames makes nothing new. Finding the
/// sheets in view is a binary search over the rows.
/// </summary>
[DebuggerDisplay("SheetLayout: {Count} sheets, {ExtentWidth} x {ExtentHeight}")]
public sealed class SheetLayout
{
    /// <summary>The sheets in a row of a spread.</summary>
    private const int SpreadSheets = 2;

    /// <summary>Halves, to centre.</summary>
    private const double Half = 0.5;

    /// <summary>Each sheet's box.</summary>
    private LayoutRect[] _sheets = [];

    /// <summary>Each sheet's size in its own units.</summary>
    private SheetSize[] _sizes = [];

    /// <summary>The top of each row.</summary>
    private double[] _rowTops = [];

    /// <summary>The bottom of each row.</summary>
    private double[] _rowBottoms = [];

    /// <summary>The first sheet of each row.</summary>
    private int[] _rowFirst = [];

    /// <summary>The top of each row's slot while one row shows at a time.</summary>
    private double[] _slotTops = [];

    /// <summary>Gets the source laid out, or <see langword="null"/>.</summary>
    public ISheetSource? Source { get; private set; }

    /// <summary>Gets the options the layout was made with.</summary>
    public SheetLayoutOptions Options { get; private set; }

    /// <summary>Gets the sheets laid out.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the rows.</summary>
    public int RowCount { get; private set; }

    /// <summary>Gets the whole width.</summary>
    public double ExtentWidth { get; private set; }

    /// <summary>Gets the whole height.</summary>
    public double ExtentHeight { get; private set; }

    /// <summary>Gets the widest row in sheet units, without the gaps, which a fit to width fills.</summary>
    public double WidestRow { get; private set; }

    /// <summary>Gets the widest single sheet in its units, which a fit to width fills when the sheets run in one row.</summary>
    public double WidestSheet { get; private set; }

    /// <summary>Gets a value indicating whether the sheets run in one row, scrolling across.</summary>
    public bool IsRow => Options.Arrangement == SheetArrangement.Row;

    /// <summary>Gets a value indicating whether one row shows at a time.</summary>
    public bool IsPaged => Options.IsPaged;

    /// <summary>Gets the most sheets in a row.</summary>
    public int MostInRow { get; private set; }

    /// <summary>Gets the tallest sheet in its units, which a fit to the page fits.</summary>
    public double TallestSheet { get; private set; }

    /// <summary>Gets a value indicating whether the layout must be made again before it is used.</summary>
    public bool IsStale { get; private set; } = true;

    /// <summary>Marks the layout to be made again, as when the source's sheets change.</summary>
    public void Forget() => IsStale = true;

    /// <summary>Gets whether laying a source out with options would give this layout again.</summary>
    /// <param name="source">The source.</param>
    /// <param name="options">The options.</param>
    /// <returns><see langword="true"/> when nothing would change.</returns>
    public bool Matches(ISheetSource? source, in SheetLayoutOptions options) =>
        !IsStale && ReferenceEquals(source, Source) && options == Options;

    /// <summary>Reads the sheets' sizes from a source and finds the widest row and the tallest sheet, which a fitted zoom comes from.</summary>
    /// <param name="source">The source, or <see langword="null"/> for none.</param>
    /// <param name="arrangement">How the sheets are set out.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Measure(ISheetSource? source, SheetArrangement arrangement) => Measure(source, arrangement, SheetRotation.None);

    /// <summary>Reads the sheets' sizes from a source as they are when turned, and finds the widest row and the tallest sheet.</summary>
    /// <param name="source">The source, or <see langword="null"/> for none.</param>
    /// <param name="arrangement">How the sheets are set out.</param>
    /// <param name="rotation">How the sheets are turned.</param>
    public void Measure(ISheetSource? source, SheetArrangement arrangement, SheetRotation rotation)
    {
        var count = 0;
        if (source is { IsDisposed: false })
        {
            count = Math.Max(0, source.SheetCount);
            Reserve(count);
            for (var i = 0; i < count; i++)
            {
                _sizes[i] = SheetRotations.Turned(source.SizeOf(i), rotation);
            }
        }

        Count = count;
        RowCount = RowsOf(arrangement, count);
        var widest = 0.0;
        var tallest = 0.0;
        var widestSheet = 0.0;
        var most = 0;
        for (var row = 0; row < RowCount; row++)
        {
            var first = FirstOf(arrangement, row);
            var end = row + 1 < RowCount ? FirstOf(arrangement, row + 1) : count;
            var width = 0.0;
            for (var i = first; i < end; i++)
            {
                width += _sizes[i].Width;
                tallest = Math.Max(tallest, _sizes[i].Height);
                widestSheet = Math.Max(widestSheet, _sizes[i].Width);
            }

            _rowFirst[row] = first;
            widest = Math.Max(widest, width);
            most = Math.Max(most, end - first);
        }

        WidestRow = widest;
        WidestSheet = widestSheet;
        TallestSheet = tallest;
        MostInRow = most;
    }

    /// <summary>Lays the measured sheets out with options.</summary>
    /// <param name="source">The source measured.</param>
    /// <param name="options">The options.</param>
    public void Arrange(ISheetSource? source, in SheetLayoutOptions options)
    {
        Source = source;
        Options = options;
        IsStale = false;
        if (options.Arrangement == SheetArrangement.Wrapped)
        {
            BreakRows(options);
        }

        var content = 0.0;
        for (var row = 0; row < RowCount; row++)
        {
            var width = 0.0;
            var height = 0.0;
            var end = EndOf(row);
            for (var i = _rowFirst[row]; i < end; i++)
            {
                TileGrid.GetSheetPixelSize(_sizes[i], options.Scale, out var w, out var h);
                _sheets[i] = new(0, 0, w, h);
                width += w + (i > _rowFirst[row] ? options.Spacing : 0);
                height = Math.Max(height, h);
            }

            // The widths wait in the tops until the rows are placed.
            _rowTops[row] = width;
            _rowBottoms[row] = height;
            content = Math.Max(content, width);
        }

        ExtentWidth = Math.Max(content + options.Margin + options.Margin, options.ViewportWidth);
        var y = options.Margin;
        var slot = 0.0;
        var rightmost = 0.0;
        for (var row = 0; row < RowCount; row++)
        {
            var height = _rowBottoms[row];
            if (options.IsPaged)
            {
                // The row sits in the middle of a slot no shorter than the view, so no other row shows beside it.
                var tall = Math.Max(options.ViewportHeight, height + options.Margin + options.Margin);
                _slotTops[row] = slot;
                y = slot + Math.Round((tall - height) * Half);
                slot += tall;
            }

            rightmost = Math.Max(rightmost, PlaceRow(row, y));
            _rowTops[row] = y;
            _rowBottoms[row] = y + height;
            y += height + options.Spacing;
        }

        // Both are measured from where the sheets landed: the widths were summed in another order than the places, and adding the
        // gap after the last row and taking it away again, so the sums can differ from the edges in their last bit.
        ExtentWidth = Math.Max(ExtentWidth, rightmost + options.Margin);

        // Slots add up to the whole height; with no rows both are nothing.
        ExtentHeight = options.IsPaged || RowCount == 0 ? slot : _rowBottoms[RowCount - 1] + options.Margin;
    }

    /// <summary>Gets a sheet's box.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The box.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheet"/> is not a sheet of the layout.</exception>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public LayoutRect BoundsOf([Range(0, int.MaxValue)] int sheet) => _sheets[Checked(sheet)];

    /// <summary>Gets a sheet's size in its own units, its width and height swapped when it is turned a quarter.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The size.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheet"/> is not a sheet of the layout.</exception>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public SheetSize SizeOf([Range(0, int.MaxValue)] int sheet) => _sizes[Checked(sheet)];

    /// <summary>Gets the top of the row a sheet is in.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The row's top.</returns>
    public double RowTopOf(int sheet) => RowCount == 0 ? 0 : _rowTops[RowOf(sheet)];

    /// <summary>Gets the row a sheet is in.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The row.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheet"/> is not a sheet of the layout.</exception>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int RowOfSheet([Range(0, int.MaxValue)] int sheet) => RowOf(Checked(sheet));

    /// <summary>Gets the row whose slot holds a height, while one row shows at a time.</summary>
    /// <param name="y">The height.</param>
    /// <returns>The row, the first or last when the height is past either end, or -1 when there are none.</returns>
    public int SlotAt(double y) => !IsPaged || RowCount == 0 ? -1 : Math.Max(0, FirstAbove(_slotTops, y) - 1);

    /// <summary>Gets the part of the layout a row has to itself while one row shows at a time.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The slot, as wide as the layout.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="row"/> is not a row of a layout that shows one at a time.</exception>
    public LayoutRect SlotOf([Range(0, int.MaxValue)] int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, IsPaged ? RowCount : 0);
        var top = _slotTops[row];
        return new(0, top, ExtentWidth, (row + 1 < RowCount ? _slotTops[row + 1] : ExtentHeight) - top);
    }

    /// <summary>Gets where a sheet starts along the way the sheets scroll: its row's top, or its left when they run in one row.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The start.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheet"/> is not a sheet of the layout.</exception>
    public double LeadOf([Range(0, int.MaxValue)] int sheet) => IsRow ? _sheets[Checked(sheet)].X : RowTopOf(Checked(sheet));

    /// <summary>Gets the sheets in an area: those across it when the sheets run in one row, else those in its band from top to bottom.</summary>
    /// <param name="area">The area.</param>
    /// <param name="first">The first sheet, or -1 when none.</param>
    /// <param name="last">The last sheet, or -2 when none.</param>
    public void Within(in LayoutRect area, out int first, out int last)
    {
        if (!IsRow)
        {
            Between(area.Y, area.Bottom, out first, out last);
            return;
        }

        first = -1;
        last = -1 - 1;
        if (Count == 0 || area.Bottom < _rowTops[0] || area.Y > _rowBottoms[0])
        {
            return;
        }

        if (Options.IsRightToLeft)
        {
            Along(area.Right, area.X, ref first, ref last);
            return;
        }

        Along(area.X, area.Right, ref first, ref last);
    }

    /// <summary>Gets the sheets in a band from top to bottom.</summary>
    /// <param name="top">The band's top.</param>
    /// <param name="bottom">The band's bottom.</param>
    /// <param name="first">The first sheet, or -1 when none.</param>
    /// <param name="last">The last sheet, or -2 when none, so a loop from first to last never runs.</param>
    public void Between(double top, double bottom, out int first, out int last)
    {
        first = -1;
        last = -1 - 1;
        if (RowCount == 0 || bottom < top)
        {
            return;
        }

        var firstRow = FirstAbove(_rowBottoms, top);
        if (firstRow >= RowCount || _rowTops[firstRow] > bottom)
        {
            return;
        }

        var lastRow = Math.Clamp(FirstAtOrAbove(_rowTops, bottom) - 1, firstRow, RowCount - 1);
        first = _rowFirst[firstRow];
        last = EndOf(lastRow) - 1;
    }

    /// <summary>Gets the sheet under a point.</summary>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The sheet, or -1.</returns>
    public int HitTest(double x, double y)
    {
        Within(new(x, y, 0, 0), out var first, out var last);
        for (var i = first; i <= last && i >= 0; i++)
        {
            if (_sheets[i].Contains(x, y))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the sheet nearest a point: in the row at or below its height, the one nearest across.</summary>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The sheet, or -1 when there are none.</returns>
    public int NearestTo(double x, double y)
    {
        if (RowCount == 0)
        {
            return -1;
        }

        if (IsRow)
        {
            return NearestAcross(x);
        }

        var row = Math.Min(FirstAtOrAbove(_rowBottoms, y), RowCount - 1);
        var nearest = _rowFirst[row];
        var distance = double.MaxValue;
        for (var i = _rowFirst[row]; i < EndOf(row); i++)
        {
            var box = _sheets[i];
            var away = x < box.X ? box.X - x : Math.Max(0, x - box.Right);
            if (away >= distance)
            {
                continue;
            }

            distance = away;
            nearest = i;
        }

        return nearest;
    }

    /// <summary>Gets where a sheet is in the layout, to turn its points into the layout's and back.</summary>
    /// <param name="sheet">The sheet, which must be one of the layout's.</param>
    /// <returns>The place.</returns>
    internal SheetPlace PlaceOf(int sheet) => new(sheet, _sheets[sheet], Options.Scale) { Rotation = Options.Rotation };

    /// <summary>Gets the rows an arrangement makes of a number of sheets.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <param name="count">The sheets.</param>
    /// <returns>The rows.</returns>
    private static int RowsOf(SheetArrangement arrangement, int count) => arrangement switch
    {
        _ when count == 0 => 0,
        SheetArrangement.Spread => (count + 1) / SpreadSheets,
        SheetArrangement.CoveredSpread => 1 + (count / SpreadSheets),
        SheetArrangement.Row => 1,
        _ => count,
    };

    /// <summary>Gets the first sheet of a row.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <param name="row">The row.</param>
    /// <returns>The sheet.</returns>
    private static int FirstOf(SheetArrangement arrangement, int row) => arrangement switch
    {
        SheetArrangement.Spread => row * SpreadSheets,
        SheetArrangement.CoveredSpread => Math.Max(0, (row * SpreadSheets) - 1),
        SheetArrangement.Row => 0,
        _ => row,
    };

    /// <summary>Gets the sheet of a single row nearest a point across.</summary>
    /// <param name="x">The point's x.</param>
    /// <returns>The sheet.</returns>
    private int NearestAcross(double x)
    {
        var after = Math.Min(FirstEndingAfter(x), Count - 1);
        if (after == 0 || StartsBy(after, x))
        {
            return after;
        }

        var before = _sheets[after - 1];
        var next = _sheets[after];
        var passed = Options.IsRightToLeft ? before.X - x : x - before.Right;
        var ahead = Options.IsRightToLeft ? x - next.Right : next.X - x;
        return passed < ahead ? after - 1 : after;
    }

    /// <summary>Finds the sheets of a single row between two points, the way the row runs.</summary>
    /// <param name="from">The point the row reaches first.</param>
    /// <param name="to">The point it reaches after.</param>
    /// <param name="first">Set to the first sheet, or left alone when there is none.</param>
    /// <param name="last">Set to the last sheet, or left alone.</param>
    private void Along(double from, double to, ref int first, ref int last)
    {
        var start = FirstEndingAfter(from);
        var end = FirstEndingAfter(to);
        end = end < Count && StartsBy(end, to) ? end : end - 1;
        if (start >= Count || end < start)
        {
            return;
        }

        first = start;
        last = end;
    }

    /// <summary>Gets whether a sheet of a single row starts at or before a point, the way the row runs.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="x">The point.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private bool StartsBy(int sheet, double x) => Options.IsRightToLeft ? _sheets[sheet].Right >= x : _sheets[sheet].X <= x;

    /// <summary>Gets whether a sheet of a single row ends before a point, the way the row runs. A sheet holds its left edge and not its right.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="x">The point.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private bool EndsBefore(int sheet, double x) => Options.IsRightToLeft ? _sheets[sheet].X > x : _sheets[sheet].Right <= x;

    /// <summary>Starts a new row each time the next sheet does not fit across the view beside the ones before it.</summary>
    /// <param name="options">The options.</param>
    private void BreakRows(in SheetLayoutOptions options)
    {
        var room = options.ViewportWidth - options.Margin - options.Margin;
        var used = 0.0;
        var rows = 0;
        var most = 0;
        for (var i = 0; i < Count; i++)
        {
            TileGrid.GetSheetPixelSize(_sizes[i], options.Scale, out var width, out _);
            if (rows == 0 || used + options.Spacing + width > room)
            {
                _rowFirst[rows] = i;
                rows++;
                used = width;
            }
            else
            {
                used += options.Spacing + width;
            }

            most = Math.Max(most, i + 1 - _rowFirst[rows - 1]);
        }

        RowCount = rows;
        MostInRow = most;
    }

    /// <summary>Finds the first sheet of a single row that ends past a point, the way the row runs.</summary>
    /// <param name="x">The point.</param>
    /// <returns>The sheet, or the count when none is.</returns>
    private int FirstEndingAfter(double x)
    {
        var low = 0;
        var high = Count;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (EndsBefore(middle, x))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>Finds the first value greater than a limit in a rising list.</summary>
    /// <param name="values">The values.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>Its place, or the length when none is.</returns>
    private int FirstAbove(double[] values, double limit)
    {
        var low = 0;
        var high = RowCount;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (values[middle] <= limit)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>Finds the first value at or above a limit in a rising list.</summary>
    /// <param name="values">The values.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>Its place, or the length when none is.</returns>
    private int FirstAtOrAbove(double[] values, double limit)
    {
        var low = 0;
        var high = RowCount;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (values[middle] < limit)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>Checks that a sheet is one of the layout's. The arrays only grow, so past the count they hold an earlier document's sheets.</summary>
    /// <param name="sheet">The sheet to check.</param>
    /// <returns>The same sheet, once checked.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sheet"/> is not a sheet of the layout.</exception>
    private int Checked(int sheet)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sheet);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(sheet, Count);
        return sheet;
    }

    /// <summary>Puts a row's sheets side by side in the middle of the layout, each centred down the row.</summary>
    /// <param name="row">The row, whose width waits in its top and height in its bottom.</param>
    /// <param name="y">Where the row starts.</param>
    /// <returns>The right edge of the last sheet across.</returns>
    private double PlaceRow(int row, double y)
    {
        var height = _rowBottoms[row];
        var x = Math.Round((ExtentWidth - _rowTops[row]) * Half);
        var right = 0.0;
        var first = _rowFirst[row];
        var end = EndOf(row);
        for (var place = first; place < end; place++)
        {
            // From right to left, the row's last sheet is the first across.
            var i = Options.IsRightToLeft ? end - 1 - (place - first) : place;
            var box = _sheets[i];
            _sheets[i] = box with { X = x, Y = y + Math.Round((height - box.Height) * Half) };
            right = x + box.Width;
            x = right + Options.Spacing;
        }

        return right;
    }

    /// <summary>Gets the sheet after a row's last.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The sheet.</returns>
    private int EndOf(int row) => row + 1 < RowCount ? _rowFirst[row + 1] : Count;

    /// <summary>Makes room for a number of sheets, keeping the buffers when they are long enough.</summary>
    /// <param name="count">The sheets.</param>
    private void Reserve(int count)
    {
        if (_sizes.Length >= count)
        {
            return;
        }

        _sizes = new SheetSize[count];
        _sheets = new LayoutRect[count];
        _rowTops = new double[count];
        _rowBottoms = new double[count];
        _rowFirst = new int[count];
        _slotTops = new double[count];
    }

    /// <summary>Gets the row a sheet is in.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The row.</returns>
    private int RowOf(int sheet)
    {
        var low = 0;
        var high = RowCount;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (_rowFirst[middle] <= sheet)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return Math.Max(0, low - 1);
    }
}
