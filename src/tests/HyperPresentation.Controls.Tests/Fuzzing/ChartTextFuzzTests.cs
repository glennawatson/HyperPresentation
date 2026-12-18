// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the words a chart and a sparkline give a screen reader against plain versions built with string interpolation.</summary>
public sealed class ChartTextFuzzTests
{
    /// <summary>The longest destination tried, long enough to hold any text the tests build.</summary>
    private const int LongestRoom = 120;

    /// <summary>The most series a summary names.</summary>
    private const int MostNamed = 8;

    /// <summary>How far a number may differ, as a share, once written with six significant digits.</summary>
    private const double SixDigits = 5e-6;

    /// <summary>The format numbers are written in.</summary>
    private const string NumberFormat = "G6";

    /// <summary>Gets a chart's data: its series, its labels, and a point that may or may not be a value of the chart.</summary>
    private static Gen<ChartCase> Charts { get; } = Gen.Select(
        ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries],
        ChartInputs.Names.Array[0, ChartInputs.MostLabels],
        Gen.Enum<ChartKind>(),
        ChartInputs.Points,
        Gen.Int[0, LongestRoom],
        static (series, labels, kind, point, room) => new ChartCase(series, labels, kind, point, room));

    /// <summary>Verifies that a point's read-out is its series, place and value, that a point outside the chart writes nothing, and that too little room is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryWrite_AnyChartPointAndRoom_WritesTheReadOutOrSaysTheRoomIsTooSmall()
    {
        var checkedCases = 0;
        Charts.Sample(
            chartCase =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var chart = new Chart { Series = chartCase.Series, Labels = chartCase.Labels, Kind = chartCase.Kind };
                var room = new char[chartCase.Room];
                var done = ChartText.TryWrite(chart, chartCase.Point, room, out var written);
                if (!chart.Holds(chartCase.Point))
                {
                    return done && written == 0;
                }

                var expected = ReadOut(chart, chartCase.Point);
                return expected.Length <= room.Length
                    ? done && written == expected.Length && new string(room, 0, written) == expected
                    : !done && written == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a sparkline's words say the span of its finite values and which way they went, or say there are no values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Trend_AnyValues_SaysTheSpanAndTheWay()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double.Array[0, ChartInputs.MostValues], ChartInputs.Names).Sample(
            (values, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var spark = new Sparkline { Values = values, Text = text };
                return ChartText.Trend(spark) == Expected(spark, values, text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a number is written to six significant digits that read back to within their rounding.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Number_AnyFiniteValue_ReadsBackToSixDigits()
    {
        var checkedCases = 0;
        Gen.Double.Sample(
            value =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = ChartText.Number(value);
                return text == value.ToString(NumberFormat, CultureInfo.CurrentCulture)
                    && FuzzNumbers.Near(double.Parse(text, CultureInfo.CurrentCulture), value, Math.Abs(value) * SixDigits);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a summary gives the title, the kind, the counts and the span of each of the first series, and counts the rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Summary_AnyChart_NamesTheFirstSeriesInOrder()
    {
        var checkedCases = 0;
        Charts.Sample(
            chartCase =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var chart = new Chart { Series = chartCase.Series, Kind = chartCase.Kind, Title = "T" };
                var summary = ChartText.Summary(chart);
                var at = 0;
                foreach (var series in chartCase.Series.Take(MostNamed))
                {
                    var found = summary.IndexOf($" {series.Name}: ", at, StringComparison.Ordinal);
                    if (found < 0)
                    {
                        return false;
                    }

                    at = found;
                }

                var counted = $", {chartCase.Series.Length.ToString(CultureInfo.CurrentCulture)} {chart.SeriesText}, ";
                return summary.StartsWith("T: ", StringComparison.Ordinal) && summary.Contains(counted, StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Builds the read-out of a point the plain way.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">A point that is a value of the chart.</param>
    /// <returns>The text.</returns>
    private static string ReadOut(Chart chart, ChartPoint point)
    {
        var series = chart.Series[point.Series];
        var place = point.Index < chart.Labels.Count ? chart.Labels[point.Index] : (point.Index + 1).ToString(CultureInfo.CurrentCulture);
        var value = point.Index < series.Values.Count ? series.Values[point.Index] : double.NaN;
        var shown = double.IsFinite(value) ? value.ToString(NumberFormat, CultureInfo.CurrentCulture) : chart.NoValueText;
        return $"{series.Name}, {place}: {shown}";
    }

    /// <summary>Builds the words for a sparkline the plain way.</summary>
    /// <param name="spark">The sparkline, which holds the words.</param>
    /// <param name="values">Its values.</param>
    /// <param name="text">Its own text.</param>
    /// <returns>The words.</returns>
    private static string Expected(Sparkline spark, double[] values, string text)
    {
        double[] finite = [.. values.Where(double.IsFinite)];
        if (finite.Length == 0)
        {
            return text.Length > 0 ? text : spark.NoValuesText;
        }

        var way = spark.SteadyText;
        if (finite[^1] > finite[0])
        {
            way = spark.RisingText;
        }
        else if (finite[^1] < finite[0])
        {
            way = spark.FallingText;
        }

        var span = $"{finite.Min().ToString(NumberFormat, CultureInfo.CurrentCulture)} {spark.ToText} {finite.Max().ToString(NumberFormat, CultureInfo.CurrentCulture)}, {way}";
        return text.Length > 0 ? $"{text}: {span}" : span;
    }

    /// <summary>A chart's data and a point and room to read it into.</summary>
    /// <param name="Series">The series.</param>
    /// <param name="Labels">The labels.</param>
    /// <param name="Kind">The kind.</param>
    /// <param name="Point">The point asked about.</param>
    /// <param name="Room">The characters of room to write into.</param>
    private sealed record ChartCase(ChartSeries[] Series, string[] Labels, ChartKind Kind, ChartPoint Point, int Room);
}
