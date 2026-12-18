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
/// Measures the colour editor on the CPU backend: steady frames of its square, its wheel and its RGB plane, and a drag across the
/// square that moves the handle and draws again. Each frame is drawn in setup so the gradients are cached.
/// </summary>
public class ColorEditorBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 640;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The share of the area's width the drag starts at.</summary>
    private const double Near = 0.3;

    /// <summary>The share of the area's width the drag moves to.</summary>
    private const double Far = 0.7;

    /// <summary>The colour the editors start with.</summary>
    private const uint Start = 0xFF3D6FB6;

    /// <summary>The common frame backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The editor with a square of hue, saturation and value.</summary>
    private ElementHost _square = null!;

    /// <summary>The editor with a wheel of hue and saturation in lightness.</summary>
    private ElementHost _wheel = null!;

    /// <summary>The editor with the plane of red and green.</summary>
    private ElementHost _rgb = null!;

    /// <summary>The square editor whose area is dragged.</summary>
    private ColorEditor _dragged = null!;

    /// <summary>Creates the backend and the editors, and draws each twice so its gradients are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _dragged = new() { ShowAlpha = true };
        _square = Host(_dragged, look);
        _wheel = Host(new() { Area = ColorArea.Wheel, Model = ColorModel.Hsl }, look);
        _rgb = Host(new() { Model = ColorModel.Rgb }, look);
        _ = ElementInput.Handle(_square, new(WindowEventKind.PointerDown, AreaX(Near), AreaY(), (uint)PointerButtons.Left, 0));
        for (var i = 0; i < 1 + 1; i++)
        {
            SquareFrame();
            WheelFrame();
            RgbFrame();
            _ = DragAcrossTheSquare();
        }
    }

    /// <summary>Releases the editors, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _ = ElementInput.Handle(_square, new(WindowEventKind.PointerUp, AreaX(Far), AreaY(), (uint)PointerButtons.Left, 0));
        foreach (var host in (ElementHost[])[_square, _wheel, _rgb])
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the square of saturation and brightness with its bars and hex field.</summary>
    [Benchmark(Baseline = true)]
    public void SquareFrame() => Paint(_square);

    /// <summary>Draws the colour wheel in lightness with its bar and hex field.</summary>
    [Benchmark]
    public void WheelFrame() => Paint(_wheel);

    /// <summary>Draws the plane of red and green with its bar and hex field.</summary>
    [Benchmark]
    public void RgbFrame() => Paint(_rgb);

    /// <summary>Moves a held press across the square twice, and draws the editor after each move.</summary>
    /// <returns>Whether either move was taken.</returns>
    [Benchmark]
    public bool DragAcrossTheSquare()
    {
        var moved = ElementInput.Handle(_square, new(WindowEventKind.PointerMoved, AreaX(Far), AreaY(), 0, 0));
        Paint(_square);
        moved |= ElementInput.Handle(_square, new(WindowEventKind.PointerMoved, AreaX(Near), AreaY(), 0, 0));
        Paint(_square);
        return moved;
    }

    /// <summary>Puts an editor in a window and lays it out.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="look">The look.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(ColorEditor editor, ControlLook look)
    {
        editor.Choose(Start);
        var column = new Column();
        column.Add(editor);
        var host = ElementHost.Attach(column, look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Gets the x a share of the way across the dragged editor's area.</summary>
    /// <param name="share">The share, from 0 to 1.</param>
    /// <returns>The x.</returns>
    private int AreaX(double share)
    {
        var area = _dragged.Square.Bounds;
        return (int)(area.X + (area.Width * share));
    }

    /// <summary>Gets the y of the middle of the dragged editor's area.</summary>
    /// <returns>The y.</returns>
    private int AreaY()
    {
        var area = _dragged.Square.Bounds;
        return (int)(area.Y + (area.Height / (1 + 1)));
    }

    /// <summary>Draws one host into the shared frame backend.</summary>
    /// <param name="host">The host to draw.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        ElementPainter.Paint(pass, host);
    }
}
