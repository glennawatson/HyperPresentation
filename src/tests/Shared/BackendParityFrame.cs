// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Testing;

/// <summary>
/// Small frames every render backend draws the same way. One has a clear, a tile at its own size, the tile scaled up two times and a
/// half transparent fill, then the tile scaled over the whole frame but limited to a small clip, then a tile and a fill drawn as a half
/// opaque layer. The other fades draws that overlap, so a backend that fades each draw by itself shows different pixels. GPU backend
/// tests compare their pixels with the CPU backend's.
/// </summary>
internal static class BackendParityFrame
{
    /// <summary>The frame size in pixels.</summary>
    internal const int FrameSize = 16;

    /// <summary>The bytes per pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The most a channel may differ between two backends, for rounding in blending.</summary>
    internal const int Tolerance = 2;

    /// <summary>The tile size in pixels.</summary>
    private const int TileSize = 4;

    /// <summary>Half the frame size in pixels.</summary>
    private const double HalfFrame = 8;

    /// <summary>Twice the tile size in pixels.</summary>
    private const double DoubleTile = 8;

    /// <summary>Where the clip starts, in the frame's empty corner.</summary>
    private const double ClipStart = 9;

    /// <summary>The width and height of the clip.</summary>
    private const double ClipSide = 5;

    /// <summary>The opaque white used to clear the frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>A half transparent blue.</summary>
    private const uint HalfBlue = 0x800000FF;

    /// <summary>An opaque blue.</summary>
    private const uint OpaqueBlue = 0xFF0000FF;

    /// <summary>How much the faded layer counts.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The left edge of the faded tile and fill, in the frame's empty middle.</summary>
    private const double FadedLeft = 4;

    /// <summary>The top edge of the faded fill, under the faded tile.</summary>
    private const double FadedFillTop = 12;

    /// <summary>How much the second of two layers in a row counts.</summary>
    private const double QuarterOpacity = 0.25;

    /// <summary>An opaque red.</summary>
    private const uint OpaqueRed = 0xFFFF0000;

    /// <summary>The side of a quarter of the frame.</summary>
    private const double Quarter = 4;

    /// <summary>A small inset from an edge.</summary>
    private const double Inset = 2;

    /// <summary>The step between the colour values of neighbouring tile pixels.</summary>
    private const int Step = 40;

    /// <summary>The red value of every tile pixel.</summary>
    private const byte Red = 100;

    /// <summary>An opaque alpha value.</summary>
    private const byte Opaque = 255;

    /// <summary>The offset of the green byte in BGRA.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red byte in BGRA.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha byte in BGRA.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Draws the frame on the CPU backend and returns its pixels.</summary>
    /// <returns>The premultiplied BGRA pixels.</returns>
    internal static byte[] DrawOnCpu()
    {
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        cpu.Resize(new(FrameSize, FrameSize));
        Draw(cpu);
        return cpu.FramePixels.ToArray();
    }

    /// <summary>Draws the frame on a backend.</summary>
    /// <param name="backend">The backend, already sized to the frame.</param>
    internal static void Draw(IRenderBackend backend)
    {
        using var tile = backend.Surfaces.Create(TileSize, TileSize);
        _ = tile.Write(0, static (target, in _) => FillTile(target));
        using var pass = backend.BeginFrame();
        pass.Clear(White);
        pass.DrawSurface(tile, new(TileSize, TileSize, TileSize, TileSize), smooth: false);
        pass.DrawSurface(tile, new(HalfFrame, 0, DoubleTile, DoubleTile), smooth: false);
        pass.FillRect(new(0, HalfFrame, TileSize, TileSize), HalfBlue);

        // The tile scaled over the whole frame, limited to a clip in the empty corner, which must change nothing outside the clip.
        pass.SetClip(new(ClipStart, ClipStart, ClipSide, ClipSide));
        pass.DrawSurface(tile, new(0, 0, FrameSize, FrameSize), smooth: false);
        pass.ClearClip();

        // A tile and a fill drawn as a half opaque layer, each over the white they land on.
        pass.SetOpacity(HalfOpacity);
        pass.DrawSurface(tile, new(FadedLeft, HalfFrame, TileSize, TileSize), smooth: false);
        pass.FillRect(new(FadedLeft, FadedFillTop, TileSize, TileSize), OpaqueBlue);
        pass.SetOpacity(1);
    }

    /// <summary>Draws the frame of fading layers on the CPU backend and returns its pixels.</summary>
    /// <returns>The premultiplied BGRA pixels.</returns>
    internal static byte[] DrawLayersOnCpu()
    {
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        cpu.Resize(new(FrameSize, FrameSize));
        DrawLayers(cpu);
        return cpu.FramePixels.ToArray();
    }

    /// <summary>Draws a frame whose layers overlap themselves, each other and a clip on a backend.</summary>
    /// <param name="backend">The backend, already sized to the frame.</param>
    internal static void DrawLayers(IRenderBackend backend)
    {
        using var tile = backend.Surfaces.Create(TileSize, TileSize);
        _ = tile.Write(0, static (target, in _) => FillTile(target));
        using var pass = backend.BeginFrame();
        pass.Clear(White);
        DrawOverlappingLayers(pass, tile);
        DrawClearedAndClippedLayers(pass);
    }

    /// <summary>Finds the largest difference between any channel of two frames.</summary>
    /// <param name="first">The first frame.</param>
    /// <param name="second">The second frame.</param>
    /// <returns>The largest channel difference.</returns>
    internal static int MaxDifference(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        var largest = 0;
        for (var i = 0; i < first.Length; i++)
        {
            largest = Math.Max(largest, Math.Abs(first[i] - second[i]));
        }

        return largest;
    }

    /// <summary>Draws a layer of fills and a tile that overlap, then a second layer straight after it with a clip inside.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="tile">The tile.</param>
    private static void DrawOverlappingLayers(IFramePass pass, IRenderSurface tile)
    {
        pass.SetOpacity(HalfOpacity);
        pass.FillRect(new(0, 0, HalfFrame, HalfFrame), OpaqueRed);
        pass.DrawSurface(tile, new(Inset, Inset, DoubleTile, DoubleTile), smooth: false);
        pass.FillRect(new(Quarter, Quarter, HalfFrame, HalfFrame), HalfBlue);

        pass.SetOpacity(QuarterOpacity);
        pass.FillRect(new(HalfFrame, 0, HalfFrame, HalfFrame), OpaqueBlue);
        pass.SetClip(new(HalfFrame + Inset, Inset, Quarter, Quarter));
        pass.FillRect(new(HalfFrame, 0, HalfFrame, HalfFrame), OpaqueRed);
        pass.ClearClip();
        pass.SetOpacity(1);
    }

    /// <summary>
    /// Draws a layer that a half transparent clear replaces, a layer that does not show, and a layer under a clip that is left open at
    /// the end of the frame.
    /// </summary>
    /// <param name="pass">The frame.</param>
    private static void DrawClearedAndClippedLayers(IFramePass pass)
    {
        pass.SetOpacity(HalfOpacity);
        pass.FillRect(new(0, HalfFrame, HalfFrame, HalfFrame), OpaqueBlue);
        pass.Clear(HalfBlue);
        pass.FillRect(new(Inset, HalfFrame + Inset, Quarter, Quarter), OpaqueRed);

        // The layer is drawn over the whole frame even under a small clip, and the clip holds again for what follows.
        pass.SetClip(new(0, 0, Inset, Inset));
        pass.SetOpacity(1);
        pass.FillRect(new(0, 0, FrameSize, FrameSize), HalfBlue);
        pass.ClearClip();

        pass.SetOpacity(0);
        pass.FillRect(new(0, 0, FrameSize, FrameSize), OpaqueRed);
        pass.SetOpacity(1);

        pass.SetClip(new(FadedFillTop, FadedFillTop, Quarter, Quarter));
        pass.SetOpacity(HalfOpacity);
        pass.FillRect(new(0, 0, FrameSize, FrameSize), OpaqueRed);
        pass.ClearClip();
        pass.FillRect(new(FadedFillTop, HalfFrame, Quarter, Quarter), OpaqueBlue);
    }

    /// <summary>Fills a tile with a gradient so every pixel differs.</summary>
    /// <param name="target">The tile pixels.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool FillTile(RenderTarget target)
    {
        for (var y = 0; y < target.Height; y++)
        {
            for (var x = 0; x < target.Width; x++)
            {
                var at = (y * target.Stride) + (x * BytesPerPixel);
                target.Pixels[at] = (byte)(x * Step);
                target.Pixels[at + GreenOffset] = (byte)(y * Step);
                target.Pixels[at + RedOffset] = Red;
                target.Pixels[at + AlphaOffset] = Opaque;
            }
        }

        return true;
    }
}
