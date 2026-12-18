// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Painting;

/// <summary>Places a chart's values in its plot: where each value falls, which value lies under a point, and how a long series is cut to the pixels it has.</summary>
public static class ChartGeometry
{
    /// <summary>The share of a place's width its bars fill, leaving a gap between places.</summary>
    public static readonly double GroupShare = 0.8;

    /// <summary>The points an area adds to close its outline along the bottom.</summary>
    public static readonly int ClosingPoints = 2;

    /// <summary>The most points a pixel column keeps: its lowest value and its highest.</summary>
    private const int PointsPerColumn = 2;

    /// <summary>Gets how many places the series run along: the longest series.</summary>
    /// <param name="series">The series.</param>
    /// <returns>The count, or 0 for none.</returns>
    public static int PointCount(IReadOnlyList<ChartSeries> series)
    {
        ArgumentNullException.ThrowIfNull(series);
        var count = 0;
        for (var i = 0; i < series.Count; i++)
        {
            count = Math.Max(count, ValuesOf(series[i]).Count);
        }

        return count;
    }

    /// <summary>Gets a value of a series, or NaN when the series is shorter.</summary>
    /// <param name="series">The series.</param>
    /// <param name="index">The place along the chart.</param>
    /// <returns>The value.</returns>
    public static double ValueAt(ChartSeries series, int index)
    {
        var values = ValuesOf(series);
        return (uint)index < (uint)values.Count ? values[index] : double.NaN;
    }

    /// <summary>Finds the least and most of the values that are finite.</summary>
    /// <param name="series">The series.</param>
    /// <returns>The range, or NaN ends when there is no finite value.</returns>
    public static ChartRange RangeOf(IReadOnlyList<ChartSeries> series)
    {
        ArgumentNullException.ThrowIfNull(series);
        var low = double.PositiveInfinity;
        var high = double.NegativeInfinity;
        for (var s = 0; s < series.Count; s++)
        {
            using var lease = new ChartValues(ValuesOf(series[s]));
            Widen(lease.Span, ref low, ref high);
        }

        return low <= high ? new(low, high) : new(double.NaN, double.NaN);
    }

    /// <summary>Widens a range to take in the finite values of a span, a vector of them at a time.</summary>
    /// <param name="values">The values.</param>
    /// <param name="low">The least so far, which goes down to the least of the values.</param>
    /// <param name="high">The most so far, which goes up to the most of the values.</param>
    public static void Widen(ReadOnlySpan<double> values, ref double low, ref double high)
    {
        var i = 0;
        if (values.Length >= Vector<double>.Count)
        {
            var least = new Vector<double>(low);
            var most = new Vector<double>(high);
            var biggest = new Vector<double>(double.MaxValue);
            for (; i <= values.Length - Vector<double>.Count; i += Vector<double>.Count)
            {
                var chunk = new Vector<double>(values[i..]);

                // A value that is infinite or not a number is not at most the biggest finite number, so it is left out.
                var finite = Vector.LessThanOrEqual(Vector.Abs(chunk), biggest);
                least = Vector.ConditionalSelect(finite, Vector.Min(least, chunk), least);
                most = Vector.ConditionalSelect(finite, Vector.Max(most, chunk), most);
            }

            for (var lane = 0; lane < Vector<double>.Count; lane++)
            {
                low = Math.Min(low, least[lane]);
                high = Math.Max(high, most[lane]);
            }
        }

        for (; i < values.Length; i++)
        {
            var value = values[i];
            var finite = double.IsFinite(value);
            low = finite ? Math.Min(low, value) : low;
            high = finite ? Math.Max(high, value) : high;
        }
    }

    /// <summary>Gets how far across a plot a place is.</summary>
    /// <param name="kind">How the chart draws.</param>
    /// <param name="index">The place.</param>
    /// <param name="count">How many places there are.</param>
    /// <param name="width">The plot's width.</param>
    /// <param name="edge">The room kept at either end for a line's width.</param>
    /// <returns>The distance from the plot's left; the middle of a bar's place, or of a lone point.</returns>
    public static double XOf(ChartKind kind, int index, int count, double width, double edge)
    {
        if (count <= 0)
        {
            return 0;
        }

        if (kind == ChartKind.Bar)
        {
            return (index + Ink.Half) * width / count;
        }

        return count > 1 ? edge + (index * Room(width, edge) / (count - 1)) : width * Ink.Half;
    }

    /// <summary>Gets how far down a plot a value is.</summary>
    /// <param name="value">The value.</param>
    /// <param name="scale">The values the plot spans.</param>
    /// <param name="height">The plot's height.</param>
    /// <returns>The distance from the plot's top, held within the plot.</returns>
    public static double YOf(double value, in ChartScale scale, double height) => height - (scale.ShareOf(value) * height);

    /// <summary>Gets the place nearest to a distance across a plot.</summary>
    /// <param name="kind">How the chart draws.</param>
    /// <param name="count">How many places there are.</param>
    /// <param name="width">The plot's width.</param>
    /// <param name="edge">The room kept at either end for a line's width.</param>
    /// <param name="x">The distance from the plot's left.</param>
    /// <returns>The place, or -1 when there are none.</returns>
    public static int IndexAt(ChartKind kind, int count, double width, double edge, double x)
    {
        if (count <= 0 || !(width > 0))
        {
            return -1;
        }

        var place = kind == ChartKind.Bar ? Math.Floor(x * count / width) : LinePlace(count, Room(width, edge), edge, x);
        return (int)Math.Clamp(double.IsNaN(place) ? 0 : place, 0, count - 1);
    }

    /// <summary>Gets where a bar stands within a plot.</summary>
    /// <param name="width">The plot's width.</param>
    /// <param name="count">How many places there are.</param>
    /// <param name="seriesCount">How many bars stand side by side in a place.</param>
    /// <param name="series">The bar's series.</param>
    /// <param name="index">The bar's place.</param>
    /// <returns>The bar's left and width.</returns>
    public static ChartBar BarOf(double width, int count, int seriesCount, int series, int index)
    {
        var slot = width / count;
        var bar = slot * GroupShare / seriesCount;
        return new((index * slot) + ((slot - (slot * GroupShare)) * Ink.Half) + (series * bar), bar);
    }

    /// <summary>Gets the series whose bar a distance across a plot falls on, within the place it is in.</summary>
    /// <param name="width">The plot's width.</param>
    /// <param name="count">How many places there are.</param>
    /// <param name="seriesCount">How many bars stand side by side in a place.</param>
    /// <param name="index">The place.</param>
    /// <param name="x">The distance from the plot's left.</param>
    /// <returns>The series, from 0.</returns>
    public static int BarSeriesAt(double width, int count, int seriesCount, int index, double x)
    {
        var first = BarOf(width, count, seriesCount, 0, index);
        return first.Width > 0 ? (int)Math.Clamp(Math.Floor((x - first.X) / first.Width), 0, seriesCount - 1) : 0;
    }

    /// <summary>Gets how many points <see cref="Collect"/> may write, so a caller can make a buffer for them.</summary>
    /// <param name="count">How many places there are.</param>
    /// <param name="width">The plot's width.</param>
    /// <returns>The most points, with the room an area needs to close.</returns>
    public static int PointRoom(int count, double width) => Math.Min(count, PointsPerColumn * Columns(width)) + ClosingPoints;

    /// <summary>
    /// Gets the points of a line through a series, cut to the pixels it has: a series with more than two values to a pixel keeps, for each
    /// pixel column, its lowest value and its highest in the order they came, so a spike is never lost and the line stays as smooth as it was.
    /// </summary>
    /// <param name="values">The series' values.</param>
    /// <param name="frame">How values map onto the plot.</param>
    /// <param name="points">Where the points go; at least <see cref="PointRoom"/> long.</param>
    /// <returns>How many points were written.</returns>
    public static int Collect(ReadOnlySpan<double> values, in ChartFrame frame, Span<Vector2> points)
    {
        var length = Math.Min(frame.Count, values.Length);
        var columns = Columns(frame.Plot.X);
        return length <= PointsPerColumn * columns ? CollectEach(values, length, frame, points) : CollectColumns(values, length, columns, frame, points);
    }

    /// <summary>Gets the value a bar chart shows for the places a pixel column covers: the finite value furthest from zero.</summary>
    /// <param name="values">The series' values.</param>
    /// <param name="start">The first place the column covers.</param>
    /// <param name="end">The place after the last.</param>
    /// <returns>The value, or NaN when none of them is finite.</returns>
    public static double Largest(ReadOnlySpan<double> values, int start, int end)
    {
        var best = double.NaN;
        for (var i = Math.Max(start, 0); i < end && i < values.Length; i++)
        {
            var value = values[i];
            var bigger = double.IsFinite(value) && (double.IsNaN(best) || Math.Abs(value) > Math.Abs(best));
            best = bigger ? value : best;
        }

        return best;
    }

    /// <summary>Gets how many pixel columns a plot has.</summary>
    /// <param name="width">The plot's width.</param>
    /// <returns>The columns, at least 1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Columns(double width) => Math.Max(1, (int)Math.Min(Math.Floor(double.IsNaN(width) ? 0 : width), RasterSlot.LargestSide));

    /// <summary>Gets a series' values, refusing a missing series or missing values.</summary>
    /// <param name="series">The series.</param>
    /// <returns>The values.</returns>
    private static IReadOnlyList<double> ValuesOf(ChartSeries series)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(series.Values);
        return series.Values;
    }

    /// <summary>Gets the room between a line's end margins.</summary>
    /// <param name="width">The plot's width.</param>
    /// <param name="edge">The margin at each end.</param>
    /// <returns>The room, never negative.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Room(double width, double edge) => Math.Max(0, width - edge - edge);

    /// <summary>Gets the place of a line chart that a distance across the plot is nearest to.</summary>
    /// <param name="count">How many places there are.</param>
    /// <param name="room">The room between the end margins.</param>
    /// <param name="edge">The margin at each end.</param>
    /// <param name="x">The distance from the plot's left.</param>
    /// <returns>The place, which may lie outside the chart.</returns>
    private static double LinePlace(int count, double room, double edge, double x) =>
        room > 0 && count > 1 ? Math.Round((x - edge) * (count - 1) / room) : 0;

    /// <summary>Gets the point of every finite value of a series that has few enough values to draw each.</summary>
    /// <param name="values">The series' values.</param>
    /// <param name="length">How many values to read.</param>
    /// <param name="frame">How values map onto the plot.</param>
    /// <param name="points">Where the points go.</param>
    /// <returns>How many points were written.</returns>
    private static int CollectEach(ReadOnlySpan<double> values, int length, in ChartFrame frame, Span<Vector2> points)
    {
        var written = 0;
        for (var i = 0; i < length; i++)
        {
            var value = values[i];
            points[written] = PointAt(frame, i, value);
            written += double.IsFinite(value) ? 1 : 0;
        }

        return written;
    }

    /// <summary>Gets the points of a series cut to its pixel columns: each column's lowest and highest finite value.</summary>
    /// <param name="values">The series' values.</param>
    /// <param name="length">How many values to read.</param>
    /// <param name="columns">How many pixel columns there are.</param>
    /// <param name="frame">How values map onto the plot.</param>
    /// <param name="points">Where the points go.</param>
    /// <returns>How many points were written.</returns>
    private static int CollectColumns(ReadOnlySpan<double> values, int length, int columns, in ChartFrame frame, Span<Vector2> points)
    {
        var written = 0;
        for (var column = 0; column < columns; column++)
        {
            var extremes = ExtremesOf(values, (int)((long)column * length / columns), (int)((long)(column + 1) * length / columns));
            var first = Math.Min(extremes.Lowest, extremes.Highest);
            var last = Math.Max(extremes.Lowest, extremes.Highest);
            points[written] = PointAt(frame, first, first < 0 ? 0 : values[first]);
            written += first < 0 ? 0 : 1;
            points[written] = PointAt(frame, last, last < 0 ? 0 : values[last]);
            written += last > first ? 1 : 0;
        }

        return written;
    }

    /// <summary>Finds the places of the lowest and highest finite values in a run of a series.</summary>
    /// <param name="values">The series' values.</param>
    /// <param name="start">The first place of the run.</param>
    /// <param name="end">The place after the last.</param>
    /// <returns>The places, each -1 when no value of the run is finite.</returns>
    private static ChartExtremes ExtremesOf(ReadOnlySpan<double> values, int start, int end)
    {
        var lowest = -1;
        var highest = -1;
        for (var i = start; i < end; i++)
        {
            var value = values[i];
            var finite = double.IsFinite(value);
            lowest = finite && (lowest < 0 || value < values[lowest]) ? i : lowest;
            highest = finite && (highest < 0 || value > values[highest]) ? i : highest;
        }

        return new(lowest, highest);
    }

    /// <summary>Gets the point of a value in a plot.</summary>
    /// <param name="frame">How values map onto the plot.</param>
    /// <param name="index">The value's place.</param>
    /// <param name="value">The value.</param>
    /// <returns>The point.</returns>
    private static Vector2 PointAt(in ChartFrame frame, int index, double value) =>
        new((float)XOf(frame.Kind, index, frame.Count, frame.Plot.X, frame.Edge), (float)YOf(value, frame.Scale, frame.Plot.Y));
}
