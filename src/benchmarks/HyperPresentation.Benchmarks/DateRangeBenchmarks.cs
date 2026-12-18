// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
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
/// Measures a calendar that shows a chosen run of days with marked and blocked days, and the keyboard extending the run with Shift.
/// The frame is drawn twice in setup so every shape is cached.
/// </summary>
public class DateRangeBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 640;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 480;

    /// <summary>The year the dates are in.</summary>
    private const int Year = 2026;

    /// <summary>The month the dates are in.</summary>
    private const int Month = 3;

    /// <summary>The first day of the run.</summary>
    private const int RunStart = 9;

    /// <summary>The last day of the run.</summary>
    private const int RunEnd = 17;

    /// <summary>The days marked and blocked, every this many days.</summary>
    private const int ListStep = 3;

    /// <summary>The first blocked day; the first marked day is the 1st.</summary>
    private const int BlockedFirst = 2;

    /// <summary>The days marked and blocked.</summary>
    private const int ListedDays = 10;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The host of the calendar.</summary>
    private ElementHost _host = null!;

    /// <summary>Creates the backend and the window, and draws it twice so its shapes are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        var calendar = new CalendarView(CultureInfo.InvariantCulture)
        {
            IsRange = true,
            SelectedDate = new(Year, Month, RunStart),
            RangeEnd = new(Year, Month, RunEnd),
            Month = new(Year, Month, 1),
            MarkedDates = Days(1),
            BlockedDates = Days(BlockedFirst),
        };
        var column = new Column();
        column.Add(calendar);
        _host = ElementHost.Attach(column, _look);
        _host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _host.Focus(calendar);
        RangeFrame();
        RangeFrame();
    }

    /// <summary>Releases the window, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Content.Dispose();
        _host.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws a calendar with a run of days chosen, ten days marked and ten blocked.</summary>
    [Benchmark]
    public void RangeFrame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _host);
    }

    /// <summary>Extends the run a day with Shift and Right, then back with Shift and Left.</summary>
    /// <returns>Whether the calendar used both keys.</returns>
    [Benchmark]
    public bool ExtendWithShift()
    {
        var right = ElementInput.Handle(_host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, (uint)KeyModifiers.Shift));
        var left = ElementInput.Handle(_host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, (uint)KeyModifiers.Shift));
        return right && left;
    }

    /// <summary>Makes days of the month shown, spread out by <see cref="ListStep"/>.</summary>
    /// <param name="first">The first day of the month to list.</param>
    /// <returns>The days.</returns>
    private static DateOnly[] Days(int first)
    {
        var days = new DateOnly[ListedDays];
        for (var i = 0; i < days.Length; i++)
        {
            days[i] = new(Year, Month, first + (i * ListStep));
        }

        return days;
    }
}
