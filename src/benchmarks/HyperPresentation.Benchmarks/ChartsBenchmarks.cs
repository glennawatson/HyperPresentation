// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the data visualisation elements on the CPU backend: steady frames of line and bar charts over a million and a hundred
/// thousand values, a row of sparklines and a row of shapes, the pointer reading values, the keyboard moving between them, and a
/// chart that redraws after its data changed. Each frame is drawn twice in setup so every picture and shape is cached.
/// </summary>
public class ChartsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The values in each series of the line chart.</summary>
    private const int LineValues = 1_000_000;

    /// <summary>The values in each series of the bar chart.</summary>
    private const int BarValues = 100_000;

    /// <summary>The series in each chart.</summary>
    private const int SeriesCount = 3;

    /// <summary>The sparklines in the row.</summary>
    private const int Sparklines = 20;

    /// <summary>The values in each sparkline.</summary>
    private const int SparklineValues = 5_000;

    /// <summary>The chart's side to side share of the frame, as a divisor.</summary>
    private const int Halves = 2;

    /// <summary>The number the walk's index is multiplied by to scatter it.</summary>
    private const uint Scatter = 2_654_435_761;

    /// <summary>How far the scattered number is shifted down before it is used.</summary>
    private const int ScatterShift = 16;

    /// <summary>The number of different steps a walk takes.</summary>
    private const uint StepKinds = 7;

    /// <summary>The step that is neither up nor down.</summary>
    private const double Level = 3;

    /// <summary>The pointer's first position across the chart, in pixels.</summary>
    private const int HoverFrom = 200;

    /// <summary>The pointer's second position across the chart, in pixels.</summary>
    private const int HoverTo = 700;

    /// <summary>The pointer's height over the chart, in pixels.</summary>
    private const int HoverHeight = 300;

    /// <summary>The size of the shapes in the row.</summary>
    private const int ShapeSide = 80;

    /// <summary>The outline thickness of the shapes.</summary>
    private const double ShapeStroke = 3;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The host of the line chart.</summary>
    private ElementHost _lines = null!;

    /// <summary>The host of the bar chart.</summary>
    private ElementHost _bars = null!;

    /// <summary>The host of the sparklines.</summary>
    private ElementHost _sparks = null!;

    /// <summary>The host of the shapes.</summary>
    private ElementHost _drawn = null!;

    /// <summary>The line chart.</summary>
    private Chart _line = null!;

    /// <summary>The bar chart.</summary>
    private Chart _bar = null!;

    /// <summary>Creates the backend and the windows, and draws each twice so its pictures and shapes are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _line = new() { Kind = ChartKind.Line, Title = "Readings", Series = Series(LineValues), Grow = 1 };
        _bar = new() { Kind = ChartKind.Bar, Title = "Totals", Series = Series(BarValues), Grow = 1 };
        _lines = Host(Wrap(_line));
        _bars = Host(Wrap(_bar));
        _sparks = Host(Sparks());
        _drawn = Host(Drawn());
        _lines.Focus(_line);
        for (var i = 0; i < Halves; i++)
        {
            LineFrame();
            BarFrame();
            SparklineFrame();
            ShapeFrame();
            _ = HoverMove();
            _ = Hover();
            _ = Keys();
        }
    }

    /// <summary>Releases the windows, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var host in (ElementHost[])[_lines, _bars, _sparks, _drawn])
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws a line chart of three series of a million values each, cut to the pixels of its plot and cached.</summary>
    [Benchmark]
    public void LineFrame() => Paint(_lines);

    /// <summary>Draws a bar chart of three series of a hundred thousand values each, cut to one bar a pixel column and cached.</summary>
    [Benchmark]
    public void BarFrame() => Paint(_bars);

    /// <summary>Draws a column of twenty sparklines of five thousand values each.</summary>
    [Benchmark]
    public void SparklineFrame() => Paint(_sparks);

    /// <summary>Draws a row of a rectangle, a rounded rectangle, an ellipse and a line.</summary>
    [Benchmark]
    public void ShapeFrame() => Paint(_drawn);

    /// <summary>Draws the line chart with a value lit under a pointer that stays still: the read-out is already written.</summary>
    /// <returns>Whether the pointer, moved to where it already is, changed what is lit.</returns>
    [Benchmark]
    public bool Hover()
    {
        var moved = ElementInput.Handle(_lines, new(WindowEventKind.PointerMoved, HoverFrom, HoverHeight, 0, 0));
        Paint(_lines);
        return moved;
    }

    /// <summary>
    /// Moves the pointer between two values of the line chart, so each move lights a new value and writes its read-out. Most of its time is
    /// the CPU backend drawing the changed pixels, which a frame that repeats the last one skips.
    /// </summary>
    /// <returns>Whether either move lit a value.</returns>
    [Benchmark]
    public bool HoverMove()
    {
        var first = ElementInput.Handle(_lines, new(WindowEventKind.PointerMoved, HoverFrom, HoverHeight, 0, 0));
        Paint(_lines);
        var second = ElementInput.Handle(_lines, new(WindowEventKind.PointerMoved, HoverTo, HoverHeight, 0, 0));
        Paint(_lines);
        return first || second;
    }

    /// <summary>Writes the read-out of two values in turn, the text a new lit value needs, apart from drawing it.</summary>
    /// <returns>The characters written for the second value.</returns>
    [Benchmark]
    public int ReadOutWrite()
    {
        var first = _line.LitReading.Characters(_line, new(0, HoverFrom)).Length;
        return first + _line.LitReading.Characters(_line, new(0, HoverTo)).Length;
    }

    /// <summary>Moves the keyboard along the line chart and back.</summary>
    /// <returns>Whether the chart used both keys.</returns>
    [Benchmark]
    public bool Keys()
    {
        var right = ElementInput.Handle(_lines, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
        var left = ElementInput.Handle(_lines, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, 0));
        return right && left;
    }

    /// <summary>Asks the bar chart to draw its data again, as when the caller changed it in place, and draws the frame.</summary>
    [Benchmark]
    public void BarRebuild()
    {
        _bar.Refresh();
        Paint(_bars);
    }

    /// <summary>Makes the series of a chart as walks that wander up and down.</summary>
    /// <param name="count">The values in each series.</param>
    /// <returns>The series.</returns>
    private static ChartSeries[] Series(int count)
    {
        var series = new ChartSeries[SeriesCount];
        for (var s = 0; s < series.Length; s++)
        {
            series[s] = new($"Series {s}", Walk(s, count));
        }

        return series;
    }

    /// <summary>Makes the values of a walk that wanders up and down in steps scattered from the place in the walk.</summary>
    /// <param name="phase">A number that makes this walk differ from the others.</param>
    /// <param name="count">The number of values.</param>
    /// <returns>The values.</returns>
    private static double[] Walk(int phase, int count)
    {
        var values = new double[count];
        var value = 0D;
        for (var i = 0; i < values.Length; i++)
        {
            value += ((((uint)(i + phase) * Scatter) >> ScatterShift) % StepKinds) - Level;
            values[i] = value;
        }

        return values;
    }

    /// <summary>Puts a chart in a column of its own.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns>The window's tree.</returns>
    private static Column Wrap(Chart chart)
    {
        var column = new Column();
        column.Add(chart);
        return column;
    }

    /// <summary>Builds the window of sparklines.</summary>
    /// <returns>The window's tree.</returns>
    private static Column Sparks()
    {
        var column = new Column();
        for (var i = 0; i < Sparklines; i++)
        {
            column.Add(new Sparkline { Text = $"Reading {i}", Values = Walk(i, SparklineValues) });
        }

        return column;
    }

    /// <summary>Builds the window of shapes.</summary>
    /// <returns>The window's tree.</returns>
    private static Row Drawn()
    {
        var row = new Row();
        foreach (var kind in Enum.GetValues<ShapeKind>())
        {
            row.Add(new Shape { Kind = kind, Width = ShapeSide, Height = ShapeSide, StrokeWidth = ShapeStroke });
        }

        return row;
    }

    /// <summary>Attaches a window's tree to a host the size of the frame.</summary>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private ElementHost Host(IElement content)
    {
        var host = ElementHost.Attach(content, _look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        return host;
    }

    /// <summary>Draws a host's frame.</summary>
    /// <param name="host">The host.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, host);
    }
}
