// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Rendering.Cpu;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a pointer moving over a tab strip: staying on one tab, and crossing to another, which reports the tab.</summary>
public class TabHoverBenchmarks
{
    /// <summary>The window's width in pixels.</summary>
    private const int Width = 720;

    /// <summary>The window's height in pixels.</summary>
    private const int Height = 480;

    /// <summary>The tabs of the view.</summary>
    private const int Pages = 8;

    /// <summary>How far inside a tab the pointer is.</summary>
    private const int Inset = 3;

    /// <summary>The backend whose cache holds the shapes.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The controls' look.</summary>
    private ControlLook _look = null!;

    /// <summary>The view.</summary>
    private TabView _tabs = null!;

    /// <summary>The host.</summary>
    private ElementHost _host = null!;

    /// <summary>A watcher of the hovered tab.</summary>
    private IDisposable _watching = null!;

    /// <summary>A point across the second tab.</summary>
    private double _first;

    /// <summary>A point across the third tab.</summary>
    private double _second;

    /// <summary>The height of the points.</summary>
    private double _y;

    /// <summary>Whether the pointer is on the third tab next.</summary>
    private bool _crossed;

    /// <summary>Creates the view and lays it out.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(Width, Height));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _tabs = new();
        for (var i = 0; i < Pages; i++)
        {
            _tabs.Add(new TabPage { Header = $"Document {i}" });
        }

        _host = ElementHost.Attach(_tabs, _look);
        _host.Resize(new(0, 0, Width, Height));
        using (var pass = _cpu.BeginFrame())
        {
            ElementPainter.Paint(pass, _host);
        }

        _watching = _tabs.HoveredTabChanged.SubscribeSafe(static _ => { });
        var second = TabStrip.TabBounds(_look, _tabs, 1);
        _first = second.X + Inset;
        _second = TabStrip.TabBounds(_look, _tabs, 1 + 1).X + Inset;
        _y = second.Y + Inset;
    }

    /// <summary>Releases the host and backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _watching.Dispose();
        _tabs.Dispose();
        _host.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Moves the pointer within one tab.</summary>
    /// <returns>Whether anything changed.</returns>
    [Benchmark(Baseline = true)]
    public bool WithinATab() => TabStrip.Hover(_look, _tabs, _first, _y);

    /// <summary>Moves the pointer from one tab to the next and back, which reports each.</summary>
    /// <returns>Whether anything changed.</returns>
    [Benchmark]
    public bool AcrossTabs()
    {
        _crossed = !_crossed;
        return TabStrip.Hover(_look, _tabs, _crossed ? _second : _first, _y);
    }
}
