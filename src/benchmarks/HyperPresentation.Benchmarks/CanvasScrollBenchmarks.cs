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

/// <summary>Measures the steady frame cost of adding scroll bars to a canvas.</summary>
public class CanvasScrollBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The virtual content size in each direction.</summary>
    private const int Extent = 100_000;

    /// <summary>The common frame backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The plain canvas host.</summary>
    private ElementHost _plain = null!;

    /// <summary>The virtual canvas host.</summary>
    private ElementHost _virtual = null!;

    /// <summary>Creates both canvases and warms the shape cache.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        var canvas = new Canvas();
        canvas.SetScrollExtent(new(Extent, Extent));
        canvas.ScrollTo(Extent >> 1, Extent >> 1);
        _plain = ElementHost.Attach(new Canvas(), look);
        _virtual = ElementHost.Attach(canvas, look);
        _plain.Resize(new(0, 0, FrameWidth, FrameHeight));
        _virtual.Resize(_plain.Viewport);
        PlainCanvasFrame();
        VirtualCanvasFrame();
    }

    /// <summary>Releases the hosts and backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _virtual.Content.Dispose();
        _plain.Content.Dispose();
        _virtual.Dispose();
        _plain.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the plain canvas on the CPU backend.</summary>
    [Benchmark(Baseline = true)]
    public void PlainCanvasFrame() => Paint(_plain);

    /// <summary>Draws the same-sized canvas with two bars and a large virtual extent.</summary>
    [Benchmark]
    public void VirtualCanvasFrame() => Paint(_virtual);

    /// <summary>Draws one host into the shared frame backend.</summary>
    /// <param name="host">The host to draw.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        ElementPainter.Paint(pass, host);
    }
}
