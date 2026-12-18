// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>The words a screen reader and a point's read-out say about a chart's data, in the words the chart or sparkline is given.</summary>
public static class ChartText
{
    /// <summary>The most series a chart's summary names; the rest are counted.</summary>
    private const int MostNamed = 8;

    /// <summary>The format numbers are written in: six significant digits.</summary>
    private const string NumberFormat = "G6";

    /// <summary>What follows a series' name in a read-out.</summary>
    private const string NameEnd = ", ";

    /// <summary>What follows a place in a read-out.</summary>
    private const string PlaceEnd = ": ";

    /// <summary>The room a whole number of a place needs.</summary>
    private const int IndexChars = 11;

    /// <summary>Writes a number as the reader's culture writes it.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Number(double value) => value.ToString(NumberFormat, CultureInfo.CurrentCulture);

    /// <summary>Describes a chart's data: its title, kind, size, and the span of each series.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns>The summary.</returns>
    public static string Summary(Chart chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        var text = new StringBuilder();
        if (chart.Title.Length > 0)
        {
            _ = text.Append(chart.Title).Append(": ");
        }

        var series = chart.Series;
        _ = text.Append(Kind(chart)).Append(", ").Append(series.Count.ToString(CultureInfo.CurrentCulture)).Append(' ').Append(chart.SeriesText).Append(", ")
            .Append(ChartGeometry.PointCount(series).ToString(CultureInfo.CurrentCulture)).Append(' ').Append(chart.ValuesText).Append('.');
        for (var i = 0; i < series.Count && i < MostNamed; i++)
        {
            var range = ChartGeometry.RangeOf([series[i]]);
            _ = text.Append(' ').Append(series[i].Name).Append(": ");
            _ = double.IsNaN(range.Low)
                ? text.Append(chart.NoValuesText).Append('.')
                : text.Append(Number(range.Low)).Append(' ').Append(chart.ToText).Append(' ').Append(Number(range.High)).Append('.');
        }

        return text.ToString();
    }

    /// <summary>Writes one value of a chart: its series, its place and the value, as text a screen reader hears and a read-out shows.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The value.</param>
    /// <param name="destination">Where to write it.</param>
    /// <param name="written">The number of characters written; none when the point is not a value of the chart.</param>
    /// <returns><see langword="false"/> when the destination is too small, so a larger one should be tried.</returns>
    public static bool TryWrite(Chart chart, ChartPoint point, Span<char> destination, out int written)
    {
        ArgumentNullException.ThrowIfNull(chart);
        written = 0;
        if (!chart.Holds(point))
        {
            return true;
        }

        var series = chart.Series[point.Series];
        var value = ChartGeometry.ValueAt(series, point.Index);
        Span<char> digits = stackalloc char[IndexChars];
        var place = point.Index < chart.Labels.Count ? chart.Labels[point.Index].AsSpan() : Digits(point.Index + 1, digits);
        var at = Put(destination, 0, series.Name);
        at = Put(destination, at, NameEnd);
        at = Put(destination, at, place);
        at = Put(destination, at, PlaceEnd);
        at = double.IsFinite(value) ? PutNumber(destination, at, value) : Put(destination, at, chart.NoValueText);
        written = Math.Max(at, 0);
        return at >= 0;
    }

    /// <summary>Describes a sparkline: its words, the span of its values and which way they went.</summary>
    /// <param name="spark">The sparkline.</param>
    /// <returns>The summary.</returns>
    public static string Trend(Sparkline spark)
    {
        ArgumentNullException.ThrowIfNull(spark);
        var first = double.NaN;
        var last = double.NaN;
        var low = double.PositiveInfinity;
        var high = double.NegativeInfinity;
        var values = spark.Values;
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            if (!double.IsFinite(value))
            {
                continue;
            }

            first = double.IsNaN(first) ? value : first;
            last = value;
            low = Math.Min(low, value);
            high = Math.Max(high, value);
        }

        var text = spark.Text;
        if (double.IsNaN(first))
        {
            return text.Length > 0 ? text : spark.NoValuesText;
        }

        var span = $"{Number(low)} {spark.ToText} {Number(high)}, {Way(spark, first, last)}";
        return text.Length > 0 ? $"{text}: {span}" : span;
    }

    /// <summary>Copies text into a destination.</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="at">Where to copy to.</param>
    /// <param name="text">The text.</param>
    /// <returns>The place after the text, or -1 when it does not fit or an earlier copy did not.</returns>
    private static int Put(Span<char> destination, int at, ReadOnlySpan<char> text) =>
        at >= 0 && text.TryCopyTo(destination[at..]) ? at + text.Length : -1;

    /// <summary>Writes a number into a destination as the reader's culture writes it.</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="at">Where to write to.</param>
    /// <param name="value">The number.</param>
    /// <returns>The place after the number, or -1 when it does not fit or an earlier copy did not.</returns>
    private static int PutNumber(Span<char> destination, int at, double value) =>
        at >= 0 && value.TryFormat(destination[at..], out var count, NumberFormat, CultureInfo.CurrentCulture) ? at + count : -1;

    /// <summary>Writes a whole number as digits.</summary>
    /// <param name="number">The number.</param>
    /// <param name="room">Where to write it.</param>
    /// <returns>The digits written.</returns>
    private static ReadOnlySpan<char> Digits(int number, Span<char> room)
    {
        // A whole number is at most eleven characters, which the room holds, so the count is always the digits written.
        _ = number.TryFormat(room, out var count, default, CultureInfo.CurrentCulture);
        return room[..count];
    }

    /// <summary>Gets the word for which way values went.</summary>
    /// <param name="spark">The sparkline, which holds the words.</param>
    /// <param name="first">The first value.</param>
    /// <param name="last">The last value.</param>
    /// <returns>The word.</returns>
    private static string Way(Sparkline spark, double first, double last)
    {
        if (last > first)
        {
            return spark.RisingText;
        }

        return last < first ? spark.FallingText : spark.SteadyText;
    }

    /// <summary>Gets the words for a chart's kind.</summary>
    /// <param name="chart">The chart, which holds the words.</param>
    /// <returns>The words.</returns>
    private static string Kind(Chart chart) => chart.Kind switch
    {
        ChartKind.Area => chart.AreaText,
        ChartKind.Bar => chart.BarText,
        _ => chart.LineText,
    };
}
