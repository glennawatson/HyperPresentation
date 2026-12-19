// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a sheet view of five hundred letter sheets on the CPU backend, its tiles already rendered and cached: a steady frame,
/// and a frame after each wheel notch down and back, which plans the tiles of a moved view and finds them all cached.
/// </summary>
public class SheetsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The sheets of the source.</summary>
    private const int Sheets = 500;

    /// <summary>The render threads.</summary>
    private const int Workers = 2;

    /// <summary>The cache's budget.</summary>
    private const long Budget = 256L << 20;

    /// <summary>The longest setup waits for the tiles, in milliseconds.</summary>
    private const int WaitMilliseconds = 30_000;

    /// <summary>The milliseconds between looks for tiles.</summary>
    private const int Poll = 5;

    /// <summary>The marks of the search.</summary>
    private const int MarkCount = 200;

    /// <summary>The marks across a row.</summary>
    private const int MarksPerRow = 5;

    /// <summary>The rows of marks on a sheet.</summary>
    private const int RowsPerSheet = 10;

    /// <summary>The left of the first mark, in points.</summary>
    private const double MarkLeft = 72;

    /// <summary>The top of the first mark, in points.</summary>
    private const double MarkTop = 72;

    /// <summary>The space between marks, in points.</summary>
    private const double MarkStep = 60;

    /// <summary>A mark's width, in points.</summary>
    private const double MarkWidth = 40;

    /// <summary>A mark's height, in points.</summary>
    private const double MarkHeight = 12;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The tiles' threads and cache.</summary>
    private SheetRenderer _renderer = null!;

    /// <summary>The view.</summary>
    private SheetView _view = null!;

    /// <summary>The window's tree.</summary>
    private ElementHost _host = null!;

    /// <summary>Word-sized marks of a search over the first sheets, one of them the match in hand.</summary>
    private SheetMark[] _marks = [];

    /// <summary>Shapes being drawn on the first sheet.</summary>
    private SheetMark[] _shapeMarks = [];

    /// <summary>The rulers.</summary>
    private SheetRuler _ruler = null!;

    /// <summary>Renders the sheets around the start of the source, both before and after a notch down.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _renderer = new(new CpuSurfaceFactory(), Budget, Workers);
        _view = new() { Source = new LetterSource(Sheets), Renderer = _renderer, Grow = 1, Fit = SheetFit.Width };
        var column = new Column();
        column.Add(_view);
        _host = ElementHost.Attach(column, new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter()));
        _host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementInput.Handle(_host, new(WindowEventKind.PointerMoved, FrameWidth >> 1, FrameHeight >> 1, 0, 0));
        Settle();
        _ = ElementInput.Handle(_host, new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        Settle();
        _ = ElementInput.Handle(_host, new(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch, 0, 0));
        Settle();
        _shapeMarks =
        [
            new(0, MarkLeft, MarkTop, MarkStep, MarkStep, SheetMarkKind.Ellipse),
            new(0, MarkLeft, MarkTop, MarkStep, MarkWidth, SheetMarkKind.Line),
            new(0, MarkLeft, MarkTop, MarkStep, MarkStep, SheetMarkKind.Handles),
        ];
        _ruler = new(MarkStep, MarksPerRow, ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"]);
        _marks = new SheetMark[MarkCount];
        for (var i = 0; i < _marks.Length; i++)
        {
            var row = i / MarksPerRow;
            var kind = i == 0 ? SheetMarkKind.Current : SheetMarkKind.Found;
            _marks[i] = new(row / RowsPerSheet, MarkLeft + (i % MarksPerRow * MarkStep), MarkTop + (row % RowsPerSheet * MarkStep), MarkWidth, MarkHeight, kind);
        }
    }

    /// <summary>Releases the view, the renderer, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Content.Dispose();
        _host.Dispose();
        _renderer.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the view with every tile in view cached.</summary>
    [Benchmark]
    public void SteadyFrame() => Paint();

    /// <summary>Draws the view with every tile in view cached and a search's marks over its first sheets, then takes the marks away.</summary>
    [Benchmark]
    public void MarkedFrame()
    {
        _view.Marks = _marks;
        Paint();
        _view.Marks = [];
    }

    /// <summary>Draws the view with an ellipse, a slanted line and a chosen object's grips, as each move of a drag that draws does, then takes them away.</summary>
    [Benchmark]
    public void DrawnFrame()
    {
        _view.Marks = _shapeMarks;
        Paint();
        _view.Marks = [];
    }

    /// <summary>Draws the view with rulers and a grid, then takes them away.</summary>
    [Benchmark]
    public void RuledFrame()
    {
        _view.Ruler = _ruler;
        _view.GridSpacing = MarkStep;
        Paint();
        _view.GridSpacing = 0;
        _view.Ruler = null;
    }

    /// <summary>Moves the pointer over the sheets, which signals the point under it.</summary>
    /// <returns>Whether the tree used the move.</returns>
    [Benchmark]
    public bool HoverMove() => ElementInput.Handle(_host, new(WindowEventKind.PointerMoved, FrameWidth >> 1, FrameHeight >> 1, 0, 0));

    /// <summary>Scrolls a notch down and draws, then back and draws.</summary>
    /// <returns>Whether both notches scrolled.</returns>
    [Benchmark]
    public bool ScrollFrames()
    {
        var down = ElementInput.Handle(_host, new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        Paint();
        var up = ElementInput.Handle(_host, new(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch, 0, 0));
        Paint();
        return down && up;
    }

    /// <summary>Draws until the render threads have nothing left to do.</summary>
    private void Settle()
    {
        var started = TimeProvider.System.GetTimestamp();
        do
        {
            Paint();
            Thread.Sleep(Poll);
        }
        while ((!_renderer.Scheduler.IsIdle || _renderer.Scheduler.QueueLength > 0) && TimeProvider.System.GetElapsedTime(started).TotalMilliseconds < WaitMilliseconds);

        Paint();
        Paint();
    }

    /// <summary>Draws a frame.</summary>
    private void Paint()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _host);
    }

    /// <summary>A source of letter sheets that render as one colour.</summary>
    /// <param name="count">The sheets.</param>
    private sealed class LetterSource(int count) : ISheetSource
    {
        /// <summary>A letter sheet's width in points.</summary>
        private const float Width = 612;

        /// <summary>A letter sheet's height in points.</summary>
        private const float Height = 792;

        /// <summary>The colour the sheets render.</summary>
        private const uint Ink = 0xFFF4F1EA;

        /// <inheritdoc/>
        public int Id => 1;

        /// <inheritdoc/>
        public int SheetCount => count;

        /// <inheritdoc/>
        public bool IsDisposed => false;

        /// <inheritdoc/>
        public SheetSize SizeOf(int sheet) => new(Width, Height);

        /// <inheritdoc/>
        public bool Render(in SheetRender render, RenderTarget target)
        {
            for (var row = 0; row < target.Height; row++)
            {
                MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(row * target.Stride, target.Width * sizeof(uint))).Fill(Ink);
            }

            return true;
        }
    }
}
