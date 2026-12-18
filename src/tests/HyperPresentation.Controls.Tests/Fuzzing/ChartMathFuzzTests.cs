// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="ChartGeometry"/> and <see cref="ChartColors"/> against plain versions of the rules they follow.</summary>
public sealed class ChartMathFuzzTests
{
    /// <summary>The most values a series holds.</summary>
    private const int MostValues = 40;

    /// <summary>The most series a chart holds.</summary>
    private const int MostSeries = 4;

    /// <summary>The farthest a number is drawn from nothing.</summary>
    private const double Farthest = 1_000;

    /// <summary>The narrowest width a bar chart is placed in.</summary>
    private const double Narrowest = 10;

    /// <summary>The middle of a bar, as a share of its width.</summary>
    private const double Middle = 0.5;

    /// <summary>The share of a slot a group of bars takes at most, with room for rounding.</summary>
    private const double Slack = 0.000001;

    /// <summary>Gets any value, including ones that are not finite.</summary>
    private static Gen<double> Values { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Double[-Farthest, Farthest]),
        (FuzzCounts.Rare, FuzzValues.Double));

    /// <summary>Gets the series of a chart.</summary>
    private static Gen<ChartSeries[]> Series { get; } =
        Values.Array[0, MostValues].Select(static values => new ChartSeries("series", values)).Array[0, MostSeries];

    /// <summary>Verifies that the point count is the longest series, a value past a series is not a number, and the range is that of the finite values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SeriesMeasures_AnySeries_MatchThePlainVersions()
    {
        var checkedCases = 0;
        Gen.Select(Series, Gen.Int[-2, MostValues]).Sample(
            (series, index) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var count = series.Length == 0 ? 0 : series.Max(static one => one.Values.Count);
                double[] finite = [.. series.SelectMany(static one => one.Values).Where(double.IsFinite)];
                var range = ChartGeometry.RangeOf(series);
                var low = finite.Length == 0 ? double.NaN : finite.Min();
                var high = finite.Length == 0 ? double.NaN : finite.Max();
                var values = series.Length == 0 || index < 0 || index >= series[0].Values.Count ? double.NaN : series[0].Values[index];
                return ChartGeometry.PointCount(series) == count && PainterRuns.Same(range.Low, low) && PainterRuns.Same(range.High, high)
                    && (series.Length == 0 || PainterRuns.Same(ChartGeometry.ValueAt(series[0], index), values));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that widening a range by any values is the least and greatest of the finite ones and what it started with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Widen_AnyValues_MatchesThePlainLoop()
    {
        var checkedCases = 0;
        Gen.Select(Values.Array[0, MostValues], Gen.Double[-Farthest, Farthest]).Sample(
            (values, start) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var low = start;
                var high = start;
                ChartGeometry.Widen(values, ref low, ref high);
                double[] finite = [.. values.Where(double.IsFinite).Append(start)];

                // A range that is nothing has no sign, so it is the values that are compared, not their bits.
                return low.CompareTo(finite.Min()) == 0 && high.CompareTo(finite.Max()) == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the column of each value is found again from its own place, and that a place off the chart still names a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IndexAt_AnyPlace_NamesAValueAndFindsItsOwnColumn()
    {
        var kinds = Enum.GetValues<ChartKind>();
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, kinds.Length - 1], Gen.Int[0, MostValues], Gen.Double[Narrowest * MostValues, Farthest], Gen.Double[0, Narrowest], Values).Sample(
            (kindAt, count, width, edge, x) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var kind = kinds[kindAt];
                var found = ChartGeometry.IndexAt(kind, count, width, edge, x);
                for (var index = 0; index < count; index++)
                {
                    if (ChartGeometry.IndexAt(kind, count, width, edge, ChartGeometry.XOf(kind, index, count, width, edge)) != index)
                    {
                        return false;
                    }
                }

                return count == 0 ? found == -1 && PainterRuns.Same(ChartGeometry.XOf(kind, 0, count, width, edge), 0) : found >= 0 && found < count;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the bars of a group stay in their slot and each is found from its middle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BarOf_AnyGroup_StaysInItsSlotAndIsFoundFromItsMiddle()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[Narrowest * MostValues * MostSeries, Farthest * MostSeries], Gen.Int[1, MostValues], Gen.Int[1, MostSeries]).Sample(
            (width, count, seriesCount) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var slot = width / count;
                for (var index = 0; index < count; index++)
                {
                    for (var series = 0; series < seriesCount; series++)
                    {
                        var bar = ChartGeometry.BarOf(width, count, seriesCount, series, index);
                        if (bar.X < (index * slot) - Slack || bar.X + bar.Width > ((index + 1) * slot) + Slack
                            || ChartGeometry.BarSeriesAt(width, count, seriesCount, index, bar.X + (bar.Width * Middle)) != series)
                        {
                            return false;
                        }
                    }
                }

                return ChartGeometry.GroupShare is > 0 and < 1;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the columns, point room and collected points fit the plot, and the largest of a run is the value furthest from nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CollectAndLargest_AnyValues_FitTheRoom()
    {
        var checkedCases = 0;
        Gen.Select(Values.Array[0, MostValues], Values, Gen.Double[1, Farthest]).Sample(
            (values, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var room = ChartGeometry.PointRoom(values.Length, width);
                var points = new Vector2[room];
                var frame = new ChartFrame(ChartKind.Line, new((float)Math.Clamp(width, 0, Farthest), (float)height), new(-Farthest, Farthest, Farthest), values.Length, 1);
                var written = ChartGeometry.Collect(values, frame, points);
                var largest = values.Length == 0 ? 0 : ChartGeometry.Largest(values, 0, values.Length);
                return ChartGeometry.Columns(width) >= 1 && room >= ChartGeometry.ClosingPoints && written >= 0 && written <= room
                    && (values.Length == 0 || !values.All(double.IsFinite) || Math.Abs(largest).CompareTo(values.Max(Math.Abs)) == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a value's height is the scale's share of the plot, counted from the bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task YOf_AnyValue_IsTheShareFromTheBottom()
    {
        var checkedCases = 0;
        Gen.Select(Values, Gen.Double[-Farthest, Farthest], Gen.Double[1, Farthest], Gen.Double[0, Farthest]).Sample(
            (value, low, span, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var scale = new ChartScale(low, low + span, span);
                return PainterRuns.Same(ChartGeometry.YOf(value, scale, height), height - (scale.ShareOf(value) * height));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that chart colours repeat for places, fade on request, wash an area, and that the grid, key and stroke follow the look.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChartColors_AnyIndex_AreStableAndFollowTheLook()
    {
        using var shapes = new ShapeCache(new CpuSurfaceFactory());
        var look = TestLook.For(shapes);
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, Gen.Bool, Gen.UInt).Sample(
            (index, faded, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var first = ChartColors.Series(look, index, faded);
                var area = ChartColors.AreaOf(color);
                return first == ChartColors.Series(look, index, faded) && (index >= 0 || first == ChartColors.Series(look, 0, faded))
                    && (area & 0x00FFFFFFU) == (color & 0x00FFFFFFU)
                    && ChartColors.Key(look, faded) == ChartColors.Key(look, faded) && ChartColors.Key(look, faded) != ChartColors.Key(look, !faded)
                    && ChartColors.StrokeOf(look) >= look.Metrics.Line + 1 && ChartColors.Grid(look) == ChartColors.Grid(look);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
