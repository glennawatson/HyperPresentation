// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures one whole frame of the app's canvas on the Direct3D 11 and Direct3D 12 render backends.</summary>
public class Direct3DFrameBenchmarks
{
    /// <summary>The zoom of one wheel notch, for stretched tiles.</summary>
    private const double WheelStep = 1.1;

    /// <summary>The frames drawn so far, which picks the canvas colour of the next one.</summary>
    private uint _frames;

    /// <summary>The Direct3D 11 backend.</summary>
    private Direct3DRenderBackend _direct3D = null!;

    /// <summary>The Direct3D 11 tiles.</summary>
    private IRenderSurface[] _direct3DTiles = [];

    /// <summary>The Direct3D 12 backend.</summary>
    private Direct3D12RenderBackend _direct3D12 = null!;

    /// <summary>The Direct3D 12 tiles.</summary>
    private IRenderSurface[] _direct3D12Tiles = [];

    /// <summary>Creates both backends and their filled tiles, and draws one frame so tiles are uploaded.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _direct3D = new();
        _direct3D.Resize(new(CanvasFrame.FrameWidth, CanvasFrame.FrameHeight));
        _direct3DTiles = CanvasFrame.CreateTiles(_direct3D);
        Draw(_direct3D, _direct3DTiles, 1, smooth: false);

        _direct3D12 = new();
        _direct3D12.Resize(new(CanvasFrame.FrameWidth, CanvasFrame.FrameHeight));
        _direct3D12Tiles = CanvasFrame.CreateTiles(_direct3D12);
        Draw(_direct3D12, _direct3D12Tiles, 1, smooth: false);
    }

    /// <summary>Releases the tiles and the backends.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        CanvasFrame.DisposeTiles(_direct3DTiles);
        CanvasFrame.DisposeTiles(_direct3D12Tiles);
        _direct3D.Dispose();
        _direct3D12.Dispose();
    }

    /// <summary>Records a frame of unscaled cached tiles and hands it to Direct3D. The GPU draws it after the call returns, so this is the cost to the window thread.</summary>
    [Benchmark(Baseline = true)]
    public void Direct3DFrame() => Draw(_direct3D, _direct3DTiles, 1, smooth: false);

    /// <summary>Records a frame of smoothly stretched cached tiles and hands it to Direct3D.</summary>
    [Benchmark]
    public void Direct3DFrameStretchedSmooth() => Draw(_direct3D, _direct3DTiles, WheelStep, smooth: true);

    /// <summary>Draws a frame of unscaled cached tiles with Direct3D 12 and waits for the GPU, which Direct3D 12 frames do at their end.</summary>
    [Benchmark]
    public void Direct3D12Frame() => Draw(_direct3D12, _direct3D12Tiles, 1, smooth: false);

    /// <summary>Draws a frame of smoothly stretched cached tiles with Direct3D 12 and waits for the GPU.</summary>
    [Benchmark]
    public void Direct3D12FrameStretchedSmooth() => Draw(_direct3D12, _direct3D12Tiles, WheelStep, smooth: true);

    /// <summary>Draws one frame whose canvas colour differs from the frame before it.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tiles">The tiles, row by row.</param>
    /// <param name="scale">How much the tiles are stretched.</param>
    /// <param name="smooth">Whether stretched tiles are sampled smoothly.</param>
    private void Draw(IRenderBackend backend, IRenderSurface[] tiles, double scale, bool smooth)
    {
        _frames++;
        CanvasFrame.Draw(backend, tiles, scale, smooth, CanvasFrame.Canvas ^ (_frames & 1));
    }
}
