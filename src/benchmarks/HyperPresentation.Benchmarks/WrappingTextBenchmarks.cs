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

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a steady frame of a label on one line against one that wraps, and the cost of breaking its text again when the window changes width.</summary>
public class WrappingTextBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 480;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 240;

    /// <summary>How much narrower the window is every other time it changes width.</summary>
    private const int Narrower = 120;

    /// <summary>The text the labels show.</summary>
    private const string Text = "This document has changes that are not saved. Save them before you close it, or close it and lose the changes you made since you opened it.";

    /// <summary>The common frame backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The host of the label on one line.</summary>
    private ElementHost _single = null!;

    /// <summary>The host of the label that wraps.</summary>
    private ElementHost _wrapped = null!;

    /// <summary>The host of the label whose window changes width.</summary>
    private ElementHost _resized = null!;

    /// <summary>Whether the window is narrow next.</summary>
    private bool _narrow;

    /// <summary>Creates the hosts and draws each once.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _single = Attach(look, new Label { Text = Text });
        _wrapped = Attach(look, new Label { Text = Text, Wraps = true });
        _resized = Attach(look, new Label { Text = Text, Wraps = true });
        foreach (var host in new[] { _single, _wrapped, _resized })
        {
            Paint(host);
        }
    }

    /// <summary>Releases the hosts and backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var host in new[] { _single, _wrapped, _resized })
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the label on one line.</summary>
    [Benchmark(Baseline = true)]
    public void SingleLineFrame() => Paint(_single);

    /// <summary>Draws the label that wraps.</summary>
    [Benchmark]
    public void WrappedFrame() => Paint(_wrapped);

    /// <summary>Changes the width of the window and draws, which breaks the text into lines again.</summary>
    [Benchmark]
    public void ResizedFrame()
    {
        _narrow = !_narrow;
        _resized.Resize(new(0, 0, _narrow ? FrameWidth - Narrower : FrameWidth, FrameHeight));
        Paint(_resized);
    }

    /// <summary>Attaches a label in a column to a host the size of the frame.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <returns>The host.</returns>
    private static ElementHost Attach(ControlLook look, Label label)
    {
        var column = new Column();
        column.Add(label);
        var host = ElementHost.Attach(column, look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        return host;
    }

    /// <summary>Draws one host into the shared frame backend.</summary>
    /// <param name="host">The host to draw.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        ElementPainter.Paint(pass, host);
    }
}
