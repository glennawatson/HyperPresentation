// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks where a chart's values fall in its plot, which value lies under a point, and that a long series is cut to its pixels without losing a peak.</summary>
public sealed class ChartGeometryTests
{
    /// <summary>The plot's width in pixels.</summary>
    private const double Width = 200;

    /// <summary>The plot's height in pixels.</summary>
    private const double Height = 100;

    /// <summary>The plot's width in pixels, as a vector holds it.</summary>
    private const float PlotWidth = 200F;

    /// <summary>The plot's height in pixels, as a vector holds it.</summary>
    private const float PlotHeight = 100F;

    /// <summary>The room kept at either end of a line.</summary>
    private const double Edge = 2;

    /// <summary>How many places the examples run along.</summary>
    private const int Places = 5;

    /// <summary>A count of two.</summary>
    private const int Pair = 2;

    /// <summary>A count of three.</summary>
    private const int Triple = 3;

    /// <summary>A value of four.</summary>
    private const double Four = 4;

    /// <summary>A value of ten.</summary>
    private const double Ten = 10;

    /// <summary>A value of thirty.</summary>
    private const double Thirty = 30;

    /// <summary>A value of forty.</summary>
    private const double Forty = 40;

    /// <summary>A value of fifty.</summary>
    private const double Fifty = 50;

    /// <summary>The most places a sample has.</summary>
    private const int MostPlaces = 600;

    /// <summary>The widest plot a sample has.</summary>
    private const int WidestPlot = 40;

    /// <summary>The range of values in a sample.</summary>
    private const double Range = 1000;

    /// <summary>The widest a plot is, in a sample of every place found at its own x.</summary>
    private const double WidestFound = 1e6;

    /// <summary>How many finite values a sample has for each value that is not.</summary>
    private const int FiniteWeight = 8;

    /// <summary>How far apart two heights may be and still match, as single precision rounds them.</summary>
    private const double Tolerance = 1e-3;

    /// <summary>The length of the long series.</summary>
    private const int Long = 10_000;

    /// <summary>The share of the long series left without values.</summary>
    private const int EmptyShare = 5;

    /// <summary>Half of something.</summary>
    private const double Half = 0.5;

    /// <summary>The middle of the plot.</summary>
    private const double Middle = Width * Half;

    /// <summary>The scale the examples use.</summary>
    private static readonly ChartScale Scale = ChartScale.Exact(0, Height);

    /// <summary>Checks the longest series sets the number of places, and a shorter one reads as missing values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointCount_IsTheLongestSeries()
    {
        ChartSeries[] series = [new("a", [1, Pair]), new("b", [1, Pair, Triple])];

        await Assert.That(ChartGeometry.PointCount(series)).IsEqualTo(Triple);
        await Assert.That(ChartGeometry.PointCount([])).IsEqualTo(0);
        await Assert.That(ChartGeometry.ValueAt(series[0], 1)).IsEqualTo(Pair);
        await Assert.That(double.IsNaN(ChartGeometry.ValueAt(series[0], Pair))).IsTrue();
        await Assert.That(double.IsNaN(ChartGeometry.ValueAt(series[0], -1))).IsTrue();
    }

    /// <summary>Checks the range skips values that are not finite, and has no ends when none is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RangeOf_SkipsValuesThatAreNotFinite()
    {
        var range = ChartGeometry.RangeOf([new("a", [double.NaN, Four, double.PositiveInfinity]), new("b", [-Pair, double.NegativeInfinity])]);
        var none = ChartGeometry.RangeOf([new("a", [double.NaN])]);

        await Assert.That(range.Low).IsEqualTo(-Pair);
        await Assert.That(range.High).IsEqualTo(Four);
        await Assert.That(double.IsNaN(none.Low)).IsTrue();
        await Assert.That(double.IsNaN(none.High)).IsTrue();
    }

    /// <summary>Checks lines run edge to edge, a lone point sits in the middle, a bar sits in the middle of its place, and no places sits at the left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task XOf_PlacesLinesAndBars()
    {
        const double quarter = Middle * Half;

        await Assert.That(ChartGeometry.XOf(ChartKind.Line, 0, Places, Width, Edge)).IsEqualTo(Edge);
        await Assert.That(ChartGeometry.XOf(ChartKind.Area, Places - 1, Places, Width, Edge)).IsEqualTo(Width - Edge);
        await Assert.That(ChartGeometry.XOf(ChartKind.Line, 0, 1, Width, Edge)).IsEqualTo(Middle);
        await Assert.That(ChartGeometry.XOf(ChartKind.Bar, 0, Pair, Width, Edge)).IsEqualTo(quarter);
        await Assert.That(ChartGeometry.XOf(ChartKind.Bar, 0, 0, Width, Edge)).IsEqualTo(0);
    }

    /// <summary>Checks a value's height runs from the bottom of the plot to its top and is held within it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task YOf_RunsUpTheScaleAndIsHeld()
    {
        await Assert.That(ChartGeometry.YOf(0, Scale, Height)).IsEqualTo(Height);
        await Assert.That(ChartGeometry.YOf(Height, Scale, Height)).IsEqualTo(0);
        await Assert.That(ChartGeometry.YOf(Height + Height, Scale, Height)).IsEqualTo(0);
    }

    /// <summary>Checks the place under a point, held to the chart, and none when there are no places or no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IndexAt_FindsThePlaceHeldToTheChart()
    {
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Bar, Places, Width, Edge, -Width)).IsEqualTo(0);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Bar, Places, Width, Edge, Width + Width)).IsEqualTo(Places - 1);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, Places, Width, Edge, Middle)).IsEqualTo(Pair);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, 1, Width, Edge, Width)).IsEqualTo(0);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, Places, Edge, Edge, Width)).IsEqualTo(0);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, 0, Width, Edge, 0)).IsEqualTo(-1);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, Places, 0, Edge, 0)).IsEqualTo(-1);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Line, Places, Width, Edge, double.NaN)).IsEqualTo(0);
        await Assert.That(ChartGeometry.IndexAt(ChartKind.Bar, Places, Width, Edge, double.NaN)).IsEqualTo(0);
    }

    /// <summary>Checks side by side bars of a place do not overlap and stay in the place, and the series under a bar is found again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BarOf_StacksSeriesSideBySideWithinThePlace()
    {
        const double slot = Width / Places;
        var first = ChartGeometry.BarOf(Width, Places, Pair, 0, 1);
        var second = ChartGeometry.BarOf(Width, Places, Pair, 1, 1);

        await Assert.That(first.X).IsGreaterThan(slot);
        await Assert.That(second.X).IsGreaterThanOrEqualTo(first.X + first.Width - Tolerance);
        await Assert.That(second.X + second.Width).IsLessThan(slot * Pair);
        await Assert.That(ChartGeometry.BarSeriesAt(Width, Places, Pair, 1, first.X + (first.Width * Half))).IsEqualTo(0);
        await Assert.That(ChartGeometry.BarSeriesAt(Width, Places, Pair, 1, second.X + (second.Width * Half))).IsEqualTo(1);
        await Assert.That(ChartGeometry.BarSeriesAt(Width, Places, Pair, 1, Width + Width)).IsEqualTo(1);
        await Assert.That(ChartGeometry.BarSeriesAt(0, Places, Pair, 1, 0)).IsEqualTo(0);
    }

    /// <summary>Checks a column shows the finite value furthest from zero, and nothing when there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Largest_IsTheFiniteValueFurthestFromZero()
    {
        double[] values = [1, -Places, double.NaN, Pair, double.PositiveInfinity];

        await Assert.That(ChartGeometry.Largest(values, 0, values.Length)).IsEqualTo(-Places);
        await Assert.That(ChartGeometry.Largest(values, 0, Pair)).IsEqualTo(-Places);
        await Assert.That(ChartGeometry.Largest(values, Pair, Triple)).IsNaN();
        await Assert.That(ChartGeometry.Largest(values, values.Length, values.Length + Places)).IsNaN();
        await Assert.That(ChartGeometry.Largest(values, int.MinValue, Pair)).IsEqualTo(-Places);
    }

    /// <summary>Checks a short series gets a point for each finite value, skipping the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Collect_ShortSeries_KeepsEveryFiniteValue()
    {
        var frame = new ChartFrame(ChartKind.Line, new(PlotWidth, PlotHeight), Scale, Places, Edge);
        var points = new Vector2[ChartGeometry.PointRoom(Places, Width)];

        var written = ChartGeometry.Collect([Ten, double.NaN, Thirty, Forty, Fifty], frame, points);

        await Assert.That(written).IsEqualTo(Places - 1);
        await Assert.That(points[0].X).IsEqualTo((float)Edge);
        await Assert.That(points[0].Y).IsEqualTo((float)(Height - Ten));
        await Assert.That(points[1].X).IsEqualTo((float)ChartGeometry.XOf(ChartKind.Line, Pair, Places, Width, Edge));
    }

    /// <summary>Checks a series with far more values than pixels is cut to at most two points a column, keeps its lowest and highest, and skips columns of missing values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Collect_LongSeries_KeepsEachColumnsExtremes()
    {
        var values = new double[Long];
        for (var i = 0; i < Long; i++)
        {
            values[i] = i % Pair == 0 ? 0 : 1;
        }

        values[Long / Pair] = Height;
        Array.Fill(values, double.NaN, 0, Long / EmptyShare);
        var frame = new ChartFrame(ChartKind.Line, new(PlotWidth, PlotHeight), Scale, Long, Edge);
        var points = new Vector2[ChartGeometry.PointRoom(Long, Width)];

        var written = ChartGeometry.Collect(values, frame, points);
        var highest = points.AsSpan(0, written).ToArray().Min(static point => point.Y);

        await Assert.That(written).IsLessThanOrEqualTo(points.Length - ChartGeometry.ClosingPoints);
        await Assert.That(written).IsGreaterThan((int)Width);
        await Assert.That(highest).IsEqualTo(0F);
        await Assert.That(points[0].X).IsGreaterThan(PlotWidth / EmptyShare);
    }

    /// <summary>Checks the columns of a plot are at least one, whole, and held to the largest surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Columns_AreAtLeastOneAndHeldToTheLargestSurface()
    {
        await Assert.That(ChartGeometry.Columns(0)).IsEqualTo(1);
        await Assert.That(ChartGeometry.Columns(double.NaN)).IsEqualTo(1);
        await Assert.That(ChartGeometry.Columns(Width)).IsEqualTo((int)Width);
        await Assert.That(ChartGeometry.Columns(double.MaxValue)).IsEqualTo(RasterSlot.LargestSide);
    }

    /// <summary>Checks the place under a line's or bar's own x is that place, for any number of places.</summary>
    [Test]
    [Category("Fuzz")]
    public void IndexAt_FindsEveryPlaceAtItsOwnX() =>
        Gen.Select(Gen.Enum<ChartKind>(), Gen.Int[1, MostPlaces], Gen.Double[Width, WidestFound]).Sample(static (kind, count, width) =>
            Enumerable.Range(0, count).All(i => ChartGeometry.IndexAt(kind, count, width, Edge, ChartGeometry.XOf(kind, i, count, width, Edge)) == i));

    /// <summary>Checks any series cut to any plot width keeps its highest and lowest points and stays within the room made for it.</summary>
    [Test]
    [Category("Fuzz")]
    public void Collect_AnySeries_KeepsThePeaksWithinTheRoom()
    {
        var value = Gen.Frequency((1, Gen.Const(double.NaN)), (1, Gen.Const(double.PositiveInfinity)), (FiniteWeight, Gen.Double[-Range, Range]));
        Gen.Select(value.Array[0, MostPlaces], Gen.Int[1, WidestPlot], Gen.Enum<ChartKind>()).Sample(static (values, width, kind) =>
        {
            var frame = new ChartFrame(kind, new(width, PlotHeight), ChartScale.Exact(-Range, Range), values.Length, Edge);
            var points = new Vector2[ChartGeometry.PointRoom(values.Length, width)];
            var written = ChartGeometry.Collect(values, frame, points);
            double[] finite = [.. values.Where(double.IsFinite)];
            if (written > points.Length - ChartGeometry.ClosingPoints || (finite.Length == 0) != (written == 0))
            {
                return false;
            }

            float[] heights = [.. points.AsSpan(0, written).ToArray().Select(static point => point.Y)];
            return finite.Length == 0
                || (Math.Abs(heights.Min() - (float)ChartGeometry.YOf(finite.Max(), frame.Scale, Height)) < Tolerance
                    && Math.Abs(heights.Max() - (float)ChartGeometry.YOf(finite.Min(), frame.Scale, Height)) < Tolerance);
        });
    }
}
