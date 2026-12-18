// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures one whole frame of the app's canvas on the CPU and Vulkan render backends: a clear, a grid of cached tiles and a translucent selection fill.</summary>
public class RenderBackendFrameBenchmarks
{
    /// <summary>The zoom of one wheel notch, for stretched tiles.</summary>
    private const double WheelStep = 1.1;

    /// <summary>How much the faded layer counts.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The width of the side panel the pages fade beside, in pixels.</summary>
    private const int PanelWidth = 280;

    /// <summary>The height of the bars the pages fade under, in pixels.</summary>
    private const int BarHeight = 96;

    /// <summary>The rows from the top of one line of text to the top of the next.</summary>
    private const int LinePitch = 20;

    /// <summary>The rows of a line of text that hold ink.</summary>
    private const int LineHeight = 8;

    /// <summary>The paper at each side of the lines, in pixels.</summary>
    private const int TextMargin = 48;

    /// <summary>The width of one run of ink, and of the paper after it, in pixels.</summary>
    private const int InkRun = 3;

    /// <summary>One run in this many is ink.</summary>
    private const int InkEvery = 2;

    /// <summary>The see-through shade over the window behind a dialog.</summary>
    private const uint Shade = 0x80000000;

    /// <summary>The opaque colour of a dialog.</summary>
    private const uint Dialog = 0xFFF5F5F5;

    /// <summary>The left of the dialog.</summary>
    private const double DialogLeft = 460;

    /// <summary>The top of the dialog.</summary>
    private const double DialogTop = 140;

    /// <summary>The width of the dialog.</summary>
    private const double DialogWidth = 1000;

    /// <summary>The height of the dialog.</summary>
    private const double DialogHeight = 800;

    /// <summary>The left of the text box in the dialog.</summary>
    private const double FieldLeft = 900;

    /// <summary>The top of the text box in the dialog.</summary>
    private const double FieldTop = 400;

    /// <summary>The width of the text box in the dialog.</summary>
    private const double FieldWidth = 120;

    /// <summary>The height of the text box in the dialog.</summary>
    private const double FieldHeight = 32;

    /// <summary>The colour of the text box, which changes by a shade each frame as typing changes its text.</summary>
    private const uint Field = 0xFFFFFFFF;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The colour bytes of one pixel, before its alpha.</summary>
    private const int ColourBytes = 3;

    /// <summary>The byte written into the colour channels of ink.</summary>
    private const byte Ink = 0x20;

    /// <summary>The frames drawn so far, which picks the canvas colour of the next one.</summary>
    private uint _frames;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The CPU tiles.</summary>
    private IRenderSurface[] _cpuTiles = [];

    /// <summary>The CPU tiles that hold lines of text on paper, as a page does.</summary>
    private IRenderSurface[] _cpuTextTiles = [];

    /// <summary>The Vulkan backend, or <see langword="null"/> on a machine with no Vulkan driver.</summary>
    private VulkanRenderBackend? _gpu;

    /// <summary>The Vulkan tiles.</summary>
    private IRenderSurface[] _gpuTiles = [];

    /// <summary>Creates both backends and their filled tiles, and draws one frame so tiles are uploaded.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(CanvasFrame.FrameWidth, CanvasFrame.FrameHeight));
        _cpuTiles = CanvasFrame.CreateTiles(_cpu);
        _cpuTextTiles = CreateTextTiles(_cpu);
        if (VulkanContext.TryCreate() is not { } context)
        {
            return;
        }

        _gpu = new(context);
        _gpu.Resize(new(CanvasFrame.FrameWidth, CanvasFrame.FrameHeight));
        _gpuTiles = CanvasFrame.CreateTiles(_gpu);
        DrawFrame(_gpu, _gpuTiles, 1, smooth: false);
    }

    /// <summary>Releases the tiles and the backends.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        CanvasFrame.DisposeTiles(_cpuTiles);
        CanvasFrame.DisposeTiles(_cpuTextTiles);
        CanvasFrame.DisposeTiles(_gpuTiles);
        _cpu.Dispose();
        _gpu?.Dispose();
    }

    /// <summary>Draws a frame of unscaled tiles on the CPU, as on every scroll step.</summary>
    [Benchmark(Baseline = true)]
    public void CpuFrame() => DrawFrame(_cpu, _cpuTiles, 1, smooth: false);

    /// <summary>Draws a frame of tiles stretched by one wheel notch on the CPU with nearest sampling.</summary>
    [Benchmark]
    public void CpuFrameStretchedNearest() => DrawFrame(_cpu, _cpuTiles, WheelStep, smooth: false);

    /// <summary>Draws a frame of tiles stretched by one wheel notch on the CPU with smooth sampling, as during a zoom.</summary>
    [Benchmark]
    public void CpuFrameStretchedSmooth() => DrawFrame(_cpu, _cpuTiles, WheelStep, smooth: true);

    /// <summary>Draws a frame of tiles that hold lines of text, stretched by one wheel notch on the CPU by picking the nearest pixel.</summary>
    [Benchmark]
    public void CpuFrameStretchedNearestText() => DrawFrame(_cpu, _cpuTextTiles, WheelStep, smooth: false);

    /// <summary>Draws a frame of tiles that hold lines of text, stretched by one wheel notch on the CPU with smooth sampling.</summary>
    [Benchmark]
    public void CpuFrameStretchedSmoothText() => DrawFrame(_cpu, _cpuTextTiles, WheelStep, smooth: true);

    /// <summary>Draws a frame whose tiles are a half opaque layer on the CPU, as a page fade does: the frame is copied before the layer and mixed with it after.</summary>
    [Benchmark]
    public void CpuFrameFaded() => DrawFadedFrame(_cpu, _cpuTiles);

    /// <summary>Draws a frame on the CPU where only the pages fade, beside a side panel and under a tool bar that do not.</summary>
    [Benchmark]
    public void CpuFramePagesFaded()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(NextCanvas());
        pass.SetOpacity(HalfOpacity);
        for (var i = 0; i < _cpuTiles.Length; i++)
        {
            var row = Math.DivRem(i, CanvasFrame.Columns, out var column);
            pass.DrawSurface(_cpuTiles[i], new(PanelWidth + (column * CanvasFrame.TileEdge), BarHeight + (row * CanvasFrame.TileEdge), CanvasFrame.TileEdge, CanvasFrame.TileEdge), smooth: false);
        }

        pass.SetOpacity(1);
    }

    /// <summary>
    /// Draws a frame on the CPU with a dialog over the pages, as typing in a dialog does: the pages, a see-through shade over the
    /// window and the dialog stay the same, and only a text box changes from the frame before.
    /// </summary>
    [Benchmark]
    public void CpuFrameDialogFieldChanged()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(CanvasFrame.Canvas);
        for (var i = 0; i < _cpuTextTiles.Length; i++)
        {
            var row = Math.DivRem(i, CanvasFrame.Columns, out var column);
            pass.DrawSurface(_cpuTextTiles[i], new(column * CanvasFrame.TileEdge, row * CanvasFrame.TileEdge, CanvasFrame.TileEdge, CanvasFrame.TileEdge), smooth: false);
        }

        pass.FillRect(new(0, 0, CanvasFrame.FrameWidth, CanvasFrame.FrameHeight), Shade);
        pass.FillRect(new(DialogLeft, DialogTop, DialogWidth, DialogHeight), Dialog);
        _frames++;
        pass.FillRect(new(FieldLeft, FieldTop, FieldWidth, FieldHeight), Field ^ (_frames & 1));
    }

    /// <summary>Draws a frame whose tiles are a half opaque layer on the GPU, which scales the colour of each tile and costs nothing more per frame.</summary>
    [Benchmark]
    public void VulkanFrameFaded()
    {
        if (_gpu is { } gpu)
        {
            DrawFadedFrame(gpu, _gpuTiles);
        }
    }

    /// <summary>Draws the same frame of unscaled cached tiles on the GPU as the frame before it, which the backend shows again without drawing it.</summary>
    [Benchmark]
    public void VulkanFrameUnchanged()
    {
        if (_gpu is { } gpu)
        {
            CanvasFrame.Draw(gpu, _gpuTiles, 1, smooth: false, CanvasFrame.Canvas);
        }
    }

    /// <summary>Draws a frame of unscaled cached tiles on the GPU and waits for it.</summary>
    [Benchmark]
    public void VulkanFrame()
    {
        if (_gpu is { } gpu)
        {
            DrawFrame(gpu, _gpuTiles, 1, smooth: false);
        }
    }

    /// <summary>Draws a frame of smoothly stretched cached tiles on the GPU and waits for it.</summary>
    [Benchmark]
    public void VulkanFrameStretchedSmooth()
    {
        if (_gpu is { } gpu)
        {
            DrawFrame(gpu, _gpuTiles, WheelStep, smooth: true);
        }
    }

    /// <summary>Creates the tile grid of a backend and fills every tile with lines of text on paper.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns>The tiles, row by row.</returns>
    private static IRenderSurface[] CreateTextTiles(CpuRenderBackend backend)
    {
        var tiles = new IRenderSurface[CanvasFrame.Columns * CanvasFrame.Rows];
        for (var i = 0; i < tiles.Length; i++)
        {
            tiles[i] = backend.Surfaces.Create(CanvasFrame.TileEdge, CanvasFrame.TileEdge);
            _ = tiles[i].Write(0, static (target, in _) =>
            {
                target.Pixels.Fill(CanvasFrame.Paper);
                DrawLines(target.Pixels);
                return true;
            });
        }

        return tiles;
    }

    /// <summary>Draws lines of short ink runs with paper between the lines and at the sides, as text lies on a page.</summary>
    /// <param name="pixels">The pixels of one tile.</param>
    private static void DrawLines(Span<byte> pixels)
    {
        for (var y = 0; y < CanvasFrame.TileEdge; y++)
        {
            if (y % LinePitch >= LineHeight)
            {
                continue;
            }

            for (var x = TextMargin; x < CanvasFrame.TileEdge - TextMargin; x++)
            {
                if ((x / InkRun) % InkEvery == 0)
                {
                    pixels.Slice(((y * CanvasFrame.TileEdge) + x) * BytesPerPixel, ColourBytes).Fill(Ink);
                }
            }
        }
    }

    /// <summary>Draws one frame: the canvas colour, the tile grid and a selection.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tiles">The tiles, row by row.</param>
    /// <param name="scale">How much the tiles are stretched.</param>
    /// <param name="smooth">Whether stretched tiles are sampled smoothly.</param>
    private void DrawFrame(IRenderBackend backend, IRenderSurface[] tiles, double scale, bool smooth) => CanvasFrame.Draw(backend, tiles, scale, smooth, NextCanvas());

    /// <summary>Draws one frame whose tiles are a half opaque layer over the canvas colour.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tiles">The tiles, row by row.</param>
    private void DrawFadedFrame(IRenderBackend backend, IRenderSurface[] tiles)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(NextCanvas());
        pass.SetOpacity(HalfOpacity);
        for (var i = 0; i < tiles.Length; i++)
        {
            var row = Math.DivRem(i, CanvasFrame.Columns, out var column);
            pass.DrawSurface(tiles[i], new(column * CanvasFrame.TileEdge, row * CanvasFrame.TileEdge, CanvasFrame.TileEdge, CanvasFrame.TileEdge), smooth: false);
        }

        pass.SetOpacity(1);
    }

    /// <summary>
    /// Picks the canvas colour of the next frame. Two colours a shade apart take turns, so no frame has the draws of the frame
    /// before it: a backend that leaves an unchanged frame undrawn would otherwise draw nothing here.
    /// </summary>
    /// <returns>The colour.</returns>
    private uint NextCanvas()
    {
        _frames++;
        return CanvasFrame.Canvas ^ (_frames & 1);
    }
}
