// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a frame of the canvas every system's frame benchmarks draw, on a real canvas of the page: through the browser's WebGPU
/// and WebGL 2, and on the CPU with the finished frame handed to a 2D canvas. A GPU frame is timed until the browser has taken its
/// commands, which is what holds the page's one thread; the browser draws them after.
/// </summary>
public class WebFrameBenchmarks
{
    /// <summary>How much a turn of the wheel zooms the canvas.</summary>
    private const double WheelStep = 1.1;

    /// <summary>The back end under measure.</summary>
    private IRenderBackend _backend = null!;

    /// <summary>The canvas's tiles.</summary>
    private IRenderSurface[] _tiles = [];

    /// <summary>The page's canvas, which the CPU back end presents to.</summary>
    private PageCanvas? _canvas;

    /// <summary>The id of the canvas element.</summary>
    private string _id = string.Empty;

    /// <summary>Frames drawn, so each frame clears to a colour of its own and none is skipped as unchanged.</summary>
    private uint _frames;

    /// <summary>Gets or sets what draws the frame.</summary>
    [Params(RenderBackendKind.WebGpu, RenderBackendKind.WebGl, RenderBackendKind.Cpu)]
    public RenderBackendKind Kind { get; set; }

    /// <summary>Adds a canvas to the page and makes the back end that draws it.</summary>
    /// <exception cref="InvalidOperationException">The browser gave the canvas no context of the kind.</exception>
    [GlobalSetup]
    public void Setup()
    {
        _id = $"frame-{Kind}";
        PageMethods.AddCanvas(_id, CanvasFrame.FrameWidth, CanvasFrame.FrameHeight);
        _canvas = PageCanvas.Attach(_id);
        _backend = Kind == RenderBackendKind.Cpu
            ? new CpuRenderBackend(_canvas.Present)
            : new WebQuadBackend(_canvas.CreateGpuDevice(Kind) ?? throw new InvalidOperationException($"This browser gives a canvas no {Kind} context."));
        _backend.Resize(new(CanvasFrame.FrameWidth, CanvasFrame.FrameHeight));
        _tiles = CanvasFrame.CreateTiles(_backend);
        CanvasFrame.Draw(_backend, _tiles, 1, false, CanvasFrame.Canvas);
    }

    /// <summary>Lets go of the back end and takes the canvas out of the page.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        CanvasFrame.DisposeTiles(_tiles);
        _backend?.Dispose();
        _canvas?.Dispose();
        PageMethods.RemoveCanvas(_id);
    }

    /// <summary>A frame of twelve tiles at their own size.</summary>
    [Benchmark]
    public void Frame() => CanvasFrame.Draw(_backend, _tiles, 1, false, NextCanvas());

    /// <summary>A frame of twelve tiles stretched by one turn of the wheel, smoothed.</summary>
    [Benchmark]
    public void FrameStretchedSmooth() => CanvasFrame.Draw(_backend, _tiles, WheelStep, true, NextCanvas());

    /// <summary>A frame after one tile's pixels changed, so the tile is handed to the page again.</summary>
    [Benchmark]
    public void FrameAfterOneTileChanged()
    {
        _ = _tiles[0].Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(CanvasFrame.Paper);
            return true;
        });
        CanvasFrame.Draw(_backend, _tiles, 1, false, NextCanvas());
    }

    /// <summary>Fills one tile's pixels and draws nothing, which is the part of a changed tile that is not the page's.</summary>
    [Benchmark]
    public void FillOneTile() =>
        _ = _tiles[0].Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(CanvasFrame.Paper);
            return true;
        });

    /// <summary>A frame after one tile was marked changed with its pixels left as they were, which is the hand-over to the page alone.</summary>
    [Benchmark]
    public void FrameAfterOneTileTouched()
    {
        _ = _tiles[0].Write(0, static (_, in _) => true);
        CanvasFrame.Draw(_backend, _tiles, 1, false, NextCanvas());
    }

    /// <summary>Gets a canvas colour no frame before had.</summary>
    /// <returns>The colour.</returns>
    private uint NextCanvas()
    {
        _frames++;
        return CanvasFrame.Canvas + (_frames & byte.MaxValue);
    }
}
