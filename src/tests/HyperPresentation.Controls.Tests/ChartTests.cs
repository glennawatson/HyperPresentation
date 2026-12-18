// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a chart's settings, drawing, caching, pointer and keyboard reading, and what screen readers are told.</summary>
public sealed class ChartTests
{
    /// <summary>The chart's width in pixels.</summary>
    private const int Wide = 480;

    /// <summary>The chart's height in pixels.</summary>
    private const int Tall = 280;

    /// <summary>How many places the first series of the examples has.</summary>
    private const int Places = 4;

    /// <summary>A pixel in from an edge.</summary>
    private const int Near = 4;

    /// <summary>The tallest value of the examples.</summary>
    private const double Top = 40;

    /// <summary>The most places a long chart has.</summary>
    private const int Long = 50_000;

    /// <summary>How many series the busy example has.</summary>
    private const int Busy = 20;

    /// <summary>The index of the third place.</summary>
    private const int ThirdPlace = 2;

    /// <summary>A value of two.</summary>
    private const double Two = 2;

    /// <summary>A value of three.</summary>
    private const double Three = 3;

    /// <summary>A value of nine.</summary>
    private const double Nine = 9;

    /// <summary>A value of ten.</summary>
    private const double Ten = 10;

    /// <summary>A value of twenty.</summary>
    private const double Twenty = 20;

    /// <summary>A value of thirty.</summary>
    private const double Thirty = 30;

    /// <summary>Half of something.</summary>
    private const double Half = 0.5;

    /// <summary>An eighth of the way across.</summary>
    private const double Eighth = 0.125;

    /// <summary>Two fifths of the way across.</summary>
    private const double TwoFifths = 0.4;

    /// <summary>A quarter of the long series' places.</summary>
    private const int Quarter = Long / Places;

    /// <summary>Half of the long series' places.</summary>
    private const int HalfWay = Quarter * ThirdPlace;

    /// <summary>Three quarters of the long series' places.</summary>
    private const int ThreeQuarters = Long - Quarter;

    /// <summary>Five eighths of the way across.</summary>
    private const double FiveEighths = 0.625;

    /// <summary>A value too small to be a pixel high.</summary>
    private const double Tiny = 0.001;

    /// <summary>How many values at the end of a long series are missing.</summary>
    private const int TailGap = 100;

    /// <summary>Where a press lands in the plot to meet the third of four bars: five eighths across.</summary>
    private const double ThirdBarShare = 0.625;

    /// <summary>What a screen reader hears for a chart that has chosen its second place.</summary>
    private const string Chosen = "North, Feb: 9";

    /// <summary>Checks a new chart is empty and draws nothing it should not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreAnEmptyLineChart()
    {
        using var chart = new Chart();

        await Assert.That(chart.Kind).IsEqualTo(ChartKind.Line);
        await Assert.That(chart.Series).IsEmpty();
        await Assert.That(chart.Labels).IsEmpty();
        await Assert.That(chart.Title).IsEmpty();
        await Assert.That(double.IsNaN(chart.Minimum)).IsTrue();
        await Assert.That(double.IsNaN(chart.Maximum)).IsTrue();
        await Assert.That(chart.Selected).IsEqualTo(ChartPoint.None);
        await Assert.That(chart.Selected.IsSet).IsFalse();
    }

    /// <summary>Checks missing lists and text become empty ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullSettings_BecomeEmpty()
    {
        using var chart = new Chart { Series = null!, Labels = null!, Title = null! };

        await Assert.That(chart.Series).IsEmpty();
        await Assert.That(chart.Labels).IsEmpty();
        await Assert.That(chart.Title).IsEmpty();
    }

    /// <summary>Checks changing the data drops a chosen value the data no longer holds and keeps one it still does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewData_DropsAChosenValueItNoLongerHolds()
    {
        using var chart = new Chart { Series = [new("a", [1, Two, Three, Places])] };
        chart.Choose(0, Places - 1);

        chart.HoverPoint = new(0, Places - 1);
        chart.Kind = ChartKind.Bar;
        var kept = chart.Selected;
        var keptHover = chart.HoverPoint;
        chart.Series = [new("a", [1, Two])];

        await Assert.That(kept).IsEqualTo(new(0, Places - 1));
        await Assert.That(keptHover).IsEqualTo(new(0, Places - 1));
        await Assert.That(chart.Selected).IsEqualTo(ChartPoint.None);
        await Assert.That(chart.HoverPoint).IsEqualTo(ChartPoint.None);
    }

    /// <summary>Checks choosing a value signals it once, and nothing is signalled for a value the chart does not hold, a repeat, or while disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsEachNewValueOnce()
    {
        using var chart = new Chart { Series = [new("a", [1, Two, Three]), new("b", [Places])] };
        var chosen = new List<ChartPoint>();
        using var watch = chart.PointChosen.SubscribeSafe(chosen.Add);
        ChartPoint[] expected = [new(1, 0), new(1, 1)];

        chart.Choose(1, 0);
        chart.Choose(1, 0);
        chart.Choose(1, 1);
        chart.Choose(Places, 0);
        chart.Choose(0, -1);
        chart.Choose(0, Places);
        chart.IsEnabled = false;
        chart.Choose(0, 0);

        await Assert.That(chosen).IsEquivalentTo(expected);
    }

    /// <summary>Checks the arrow keys move along the chart and between series, Home and End go to the ends, and every move is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveBetweenValues()
    {
        using var chart = new Chart { Width = Wide, Height = Tall, Series = [new("a", [1, Two, Three, Places]), new("b", [Places, Three, Two, 1])] };
        using var driver = Driver(chart);
        var chosen = new List<ChartPoint>();
        using var watch = chart.PointChosen.SubscribeSafe(chosen.Add);
        ChartPoint[] expected = [new(0, 0), new(0, 1), new(1, 1), new(0, 1), new(0, 0), new(0, Places - 1), new(0, 0)];
        driver.Host.Focus(chart);

        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.End);
        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Home);
        var unused = driver.Key(Key.A);

        await Assert.That(chosen).IsEquivalentTo(expected);
        await Assert.That(unused).IsFalse();
    }

    /// <summary>Checks End from nothing chosen goes to the last place, and a chart with no values, or one that is disabled, takes no keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_FromNothing_StartAtTheEnds()
    {
        using var chart = new Chart { Series = [new("a", [1, Two, Three, Places])] };
        using var empty = new Chart();
        using var disabled = new Chart { Series = [new("a", [1])], IsEnabled = false };
        using var label = new Label();

        var end = ElementCharts.Key(chart, Key.End);
        var chosen = chart.Selected;

        await Assert.That(end).IsTrue();
        await Assert.That(chosen).IsEqualTo(new(0, Places - 1));
        await Assert.That(ElementCharts.Key(empty, Key.Right)).IsFalse();
        await Assert.That(ElementCharts.Key(disabled, Key.Right)).IsFalse();
        await Assert.That(ElementCharts.Key(label, Key.Right)).IsFalse();
    }

    /// <summary>Checks the pointer lights the value under it, puts it out on leaving, and a press chooses it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_LightsAndChoosesTheValueUnderIt()
    {
        using var chart = new Chart { Width = Wide, Height = Tall, Kind = ChartKind.Bar, Series = [new("a", [Ten, Twenty, Thirty, Top])] };
        using var driver = Driver(chart);
        var plot = chart.Plot;
        var third = plot.X + (plot.Width * ThirdBarShare);
        var level = plot.Y + (plot.Height * Half);

        var lit = driver.Move(third, level);
        var same = driver.Move(third + 1, level);
        var hover = chart.HoverPoint;
        driver.Repaint();
        driver.ClickAt(third, level);
        var chosen = chart.Selected;
        _ = driver.Move(plot.X - Near, plot.Y);
        var off = chart.HoverPoint;
        _ = driver.Move(third, plot.Y + Near);
        _ = driver.Leave();

        await Assert.That(lit).IsTrue();
        await Assert.That(same).IsFalse();
        await Assert.That(hover).IsEqualTo(new(0, ThirdPlace));
        await Assert.That(chosen).IsEqualTo(new(0, ThirdPlace));
        await Assert.That(off).IsEqualTo(ChartPoint.None);
        await Assert.That(chart.HoverPoint).IsEqualTo(ChartPoint.None);
    }

    /// <summary>Checks on a line chart the pointer takes the series whose line is nearest, and a disabled chart lights nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_OnALineChart_TakesTheNearestSeries()
    {
        using var chart = new Chart { Width = Wide, Height = Tall, Series = [new("low", [1, 1, 1]), new("high", [Top, Top, Top]), new("gap", [double.NaN, 1, 1])] };
        using var driver = Driver(chart);
        using var label = new Label();
        var plot = chart.Plot;
        var middle = plot.X + (plot.Width * Half);

        _ = driver.Move(middle, plot.Y + Near);
        var high = chart.HoverPoint;
        _ = driver.Move(middle, plot.Bottom - Near);
        var low = chart.HoverPoint;
        chart.IsEnabled = false;
        var disabled = ElementCharts.Hover(chart, middle, plot.Y + Near);

        await Assert.That(high).IsEqualTo(new(1, 1));
        await Assert.That(low.Series).IsEqualTo(0);
        await Assert.That(disabled).IsFalse();
        await Assert.That(ElementCharts.Hover(label, 0, 0)).IsFalse();
        await Assert.That(ElementCharts.Click(label, 0, 0)).IsFalse();
    }

    /// <summary>Checks a bar chart draws its bars in the series colour, cached, until the data is refreshed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bars_AreDrawnOnceUntilRefreshed()
    {
        var values = new double[] { Ten, Twenty, Thirty, Top };
        using var chart = new Chart { Width = Wide, Height = Tall, Kind = ChartKind.Bar, Series = [new("a", values)] };
        using var driver = Driver(chart);
        var colour = ChartColors.Series(driver.Host.Look, 0, false);
        var plot = chart.Plot;
        var x = (int)(plot.X + (plot.Width / Places * Half));
        var high = (int)(plot.Y + Near);
        var low = (int)(plot.Bottom - Near);
        var before = driver.Frame.Pixel(x, high);
        var bottom = driver.Frame.Pixel(x, low);

        values[0] = Top;
        driver.Repaint();
        var stale = driver.Frame.Pixel(x, high);
        chart.Refresh();
        driver.Repaint();
        var fresh = driver.Frame.Pixel(x, high);

        await Assert.That(bottom).IsEqualTo(colour);
        await Assert.That(before).IsNotEqualTo(colour);
        await Assert.That(stale).IsEqualTo(before);
        await Assert.That(fresh).IsEqualTo(colour);
    }

    /// <summary>Checks lines and areas draw, with the area filled under its line, and a series that has one point draws a dot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinesAndAreas_Draw()
    {
        using var chart = new Chart { Width = Wide, Height = Tall, Kind = ChartKind.Area, Title = "Totals", Labels = ["Jan", "Feb", "Mar"], Series = [new("a", [Top, Top, Top])] };
        using var driver = Driver(chart);
        var colour = ChartColors.Series(driver.Host.Look, 0, false);
        var plot = chart.Plot;
        var x = (int)(plot.X + (plot.Width * Half));
        var y = (int)(plot.Bottom - Near);
        var under = driver.Frame.Pixel(x, y);
        chart.Kind = ChartKind.Line;
        driver.Repaint();
        var plain = driver.Frame.Pixel(x, y);
        chart.Series = [new("a", [1])];
        driver.Repaint();

        await Assert.That(under).IsNotEqualTo(plain);
        await Assert.That(under).IsNotEqualTo(colour);
        await Assert.That(chart.Plot.Width).IsGreaterThan(1);
    }

    /// <summary>Checks a very long series is drawn, and its keys and pointer still work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongSeries_IsCutToThePixels()
    {
        var values = new double[Long];
        for (var i = 0; i < Long; i++)
        {
            values[i] = i % Places;
        }

        using var chart = new Chart { Width = Wide, Height = Tall, Series = [new("a", values)] };
        using var driver = Driver(chart);
        var plot = chart.Plot;
        chart.Kind = ChartKind.Bar;
        driver.Repaint();
        _ = driver.Move(plot.X + (plot.Width * Half), plot.Y + Near);

        await Assert.That(chart.PointCount).IsEqualTo(Long);
        await Assert.That(chart.HoverPoint.Index).IsGreaterThan(Long / Places);
    }

    /// <summary>
    /// Checks a long bar series draws as runs of columns: tall columns reach their height, a gap of missing values stays empty, a value
    /// too small to see still shows one pixel above zero, and missing values at the very end leave no run open.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongBars_DrawRunsOfColumnsWithGaps()
    {
        var values = new double[Long];
        for (var i = 0; i < Long; i++)
        {
            values[i] = i switch
            {
                < Quarter => Top,
                < HalfWay => double.NaN,
                < ThreeQuarters => Tiny,
                < Long - TailGap => 0,
                _ => double.NaN,
            };
        }

        using var chart = new Chart { Width = Wide, Height = Tall, Kind = ChartKind.Bar, Series = [new("a", values)] };
        using var driver = Driver(chart);
        var colour = ChartColors.Series(driver.Host.Look, 0, false);
        var plot = chart.Plot;
        var tall = driver.Frame.Pixel((int)(plot.X + (plot.Width * Eighth)), (int)(plot.Y + Near));
        var gap = driver.Frame.Pixel((int)(plot.X + (plot.Width * TwoFifths)), (int)(plot.Y + Near));
        var small = driver.Frame.Pixel((int)(plot.X + (plot.Width * FiveEighths)), (int)plot.Bottom - 1);

        await Assert.That(tall).IsEqualTo(colour);
        await Assert.That(gap).IsNotEqualTo(colour);
        await Assert.That(small).IsEqualTo(colour);
    }

    /// <summary>Checks a chart draws when disabled, empty, tiny, with a lit value, or with many labels and many series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsEveryState()
    {
        var series = Enumerable.Range(0, Busy).Select(static i => new ChartSeries(string.Create(CultureInfo.InvariantCulture, $"s{i}"), [i, i + 1, double.NaN]));
        using var chart = new Chart { Width = Wide, Height = Tall, Kind = ChartKind.Bar, Series = [.. series] };
        using var driver = Driver(chart);
        driver.Host.Focus(chart);
        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Down);
        driver.Repaint();
        chart.Kind = ChartKind.Line;
        driver.Repaint();
        chart.Series = [new("long", new double[Long])];
        chart.Labels = [.. Enumerable.Range(0, Long).Select(static i => i.ToString(CultureInfo.InvariantCulture))];
        driver.Repaint();
        chart.IsEnabled = false;
        driver.Repaint();
        chart.IsEnabled = true;
        chart.Kind = ChartKind.Bar;
        chart.Series = [new("empty", [])];
        driver.Repaint();
        chart.Series = [];
        chart.Title = "Nothing";
        driver.Repaint();
        chart.Width = Near;
        chart.Height = Near;
        driver.Repaint();

        await Assert.That(chart.Plot.Width).IsLessThan(1);
        await Assert.That(chart.Series).IsEmpty();
    }

    /// <summary>Checks the name, role and value a screen reader gets: the summary first, and the chosen value once there is one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_GivesSummaryThenTheChosenValue()
    {
        using var chart = new Chart { Width = Wide, Height = Tall, Title = "Sales", Labels = ["Jan", "Feb"], Series = [new("North", [Three, Nine])] };
        using var driver = Driver(chart);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleNode>();
        using var watch = tree.Changes.SubscribeSafe(change => told.Add(change.Current!));
        var id = WindowContents.Content(tree).Children[0];
        driver.Host.Focus(chart);
        tree.Sync();
        var summary = tree.Get(id)!;
        var noValue = ElementKinds.ValueOf(chart);
        chart.Choose(0, 1);
        tree.Sync();
        var expected = string.Create(CultureInfo.CurrentCulture, $"Sales: line chart, 1 series, 2 values. North: {Three} to {Nine}.");

        await Assert.That(summary.Role).IsEqualTo(AccessibleRole.Image);
        await Assert.That(summary.Name).IsEqualTo(expected);
        await Assert.That(noValue).IsNull();
        await Assert.That(tree.Get(id)!.Name).IsEqualTo(Chosen);
        await Assert.That(ElementKinds.ValueOf(chart)).IsEqualTo(Chosen);
        await Assert.That(told[^1].Name).IsEqualTo(Chosen);
    }

    /// <summary>Checks the chart is measured to a usable size and disposing lets its picture go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LetsThePictureGo()
    {
        var chart = new Chart { Width = Wide, Height = Tall, Series = [new("a", [1, Two])] };
        using var driver = Driver(chart);
        using var other = new Chart();
        var measured = ElementKinds.Measure(driver.Host.Look, other);
        var surface = chart.Raster.Surface;

        chart.Dispose();

        await Assert.That(surface).IsNotNull();
        await Assert.That(chart.Raster.Surface).IsNull();
        await Assert.That(measured).IsNotNull();
    }

    /// <summary>Puts a chart in a column over a frame and draws it.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Driver(Chart chart)
    {
        var column = new Column();
        column.Add(chart);
        var driver = new ElementDriver(column, Wide + Wide, Tall + Tall);
        driver.Repaint();
        return driver;
    }
}
