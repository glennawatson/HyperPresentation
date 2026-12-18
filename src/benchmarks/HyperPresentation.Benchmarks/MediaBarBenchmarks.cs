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
/// Measures a media bar on the CPU backend: a steady frame while paused and while playing, the app moving the position inside one
/// second and on to the next, and the keyboard and pointer seeking. Each frame is drawn twice in setup so every shape is cached.
/// </summary>
public class MediaBarBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 800;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 80;

    /// <summary>The media's length in seconds.</summary>
    private const int LengthSeconds = 296;

    /// <summary>The seconds the position starts at.</summary>
    private const int StartSeconds = 83;

    /// <summary>The part of a second the position moves by inside one second.</summary>
    private const double Fraction = 0.25;

    /// <summary>One quarter of the bar's width, where the pointer presses.</summary>
    private const double Quarter = 0.25;

    /// <summary>Three quarters of the bar's width, where the pointer drags to.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The bar that is paused.</summary>
    private MediaBar _paused = null!;

    /// <summary>The bar that is playing.</summary>
    private MediaBar _playing = null!;

    /// <summary>The host of the paused bar.</summary>
    private ElementHost _pausedHost = null!;

    /// <summary>The host of the playing bar.</summary>
    private ElementHost _playingHost = null!;

    /// <summary>The seconds the next tick sets the position to.</summary>
    private int _tick = StartSeconds;

    /// <summary>Whether the next sub-second move goes forward.</summary>
    private bool _forward;

    /// <summary>The column the pointer presses at.</summary>
    private int _pressAt;

    /// <summary>The column the pointer drags to.</summary>
    private int _dragTo;

    /// <summary>The row the pointer works on.</summary>
    private int _row;

    /// <summary>Creates the backend and the two bars, and draws each twice so their shapes are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _paused = Bar(false);
        _playing = Bar(true);
        _pausedHost = Host(_paused);
        _playingHost = Host(_playing);
        _ = ElementLayout.Update(_pausedHost);
        var seek = _paused.Children[1];
        _pressAt = (int)(seek.Bounds.X + (seek.Bounds.Width * Quarter));
        _dragTo = (int)(seek.Bounds.X + (seek.Bounds.Width * ThreeQuarters));
        _row = (int)(seek.Bounds.Y + (seek.Bounds.Height * Quarter * (1 + 1)));
        _pausedHost.Focus(seek);
        for (var i = 0; i < 1 + 1; i++)
        {
            PausedFrame();
            PlayingFrame();
            _ = SeekWithinASecond();
            _ = SeekByKeys();
            _ = SeekByPointer();
        }
    }

    /// <summary>Releases the bars, the hosts, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _paused.Dispose();
        _playing.Dispose();
        _pausedHost.Dispose();
        _playingHost.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the bar while paused, with the play triangle.</summary>
    [Benchmark]
    public void PausedFrame() => Paint(_pausedHost);

    /// <summary>Draws the bar while playing, with the pause bars.</summary>
    [Benchmark]
    public void PlayingFrame() => Paint(_playingHost);

    /// <summary>Moves the position inside one second, as the app does between whole seconds, which leaves the time as it is.</summary>
    /// <returns>The position.</returns>
    [Benchmark]
    public TimeSpan SeekWithinASecond()
    {
        _forward = !_forward;
        _playing.Position = TimeSpan.FromSeconds(StartSeconds + (_forward ? Fraction : 0));
        return _playing.Position;
    }

    /// <summary>Moves the position on to the next whole second, as playing does once a second, which writes the time again.</summary>
    /// <returns>The time.</returns>
    [Benchmark]
    public string TickToTheNextSecond()
    {
        _tick = _tick >= LengthSeconds ? StartSeconds : _tick + 1;
        _playing.Position = TimeSpan.FromSeconds(_tick);
        return _playing.TimeText;
    }

    /// <summary>Presses Right and Left on the seek bar.</summary>
    /// <returns>Whether the bar used both keys.</returns>
    [Benchmark]
    public bool SeekByKeys()
    {
        var right = ElementInput.Handle(_pausedHost, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
        var left = ElementInput.Handle(_pausedHost, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, 0));
        return right && left;
    }

    /// <summary>Presses on the seek bar, drags across it and lets go.</summary>
    /// <returns>Whether the bar used all three.</returns>
    [Benchmark]
    public bool SeekByPointer()
    {
        const uint left = (uint)PointerButtons.Left;
        var down = ElementInput.Handle(_pausedHost, new(WindowEventKind.PointerDown, _pressAt, _row, left, 0));
        var drag = ElementInput.Handle(_pausedHost, new(WindowEventKind.PointerMoved, _dragTo, _row, left, 0));
        var up = ElementInput.Handle(_pausedHost, new(WindowEventKind.PointerUp, _dragTo, _row, left, 0));
        return down && drag && up;
    }

    /// <summary>Makes a bar of 4:56 at 1:23.</summary>
    /// <param name="playing">Whether it is playing.</param>
    /// <returns>The bar.</returns>
    private static MediaBar Bar(bool playing) => new() { Duration = TimeSpan.FromSeconds(LengthSeconds), Position = TimeSpan.FromSeconds(StartSeconds), IsPlaying = playing };

    /// <summary>Attaches a bar to a host the size of the frame.</summary>
    /// <param name="bar">The bar.</param>
    /// <returns>The host.</returns>
    private ElementHost Host(MediaBar bar)
    {
        var host = ElementHost.Attach(bar, _look);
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
