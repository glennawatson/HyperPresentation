// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Testing;

/// <summary>Frames that make a GPU backend take the paths the parity frame does not: changing samplers and clips, reused or changed tiles, and big frames.</summary>
internal static class GpuEdgeFrames
{
    /// <summary>The side of the frames in pixels.</summary>
    internal const int FrameSide = 32;

    /// <summary>The side of a tile in pixels.</summary>
    private const int TileSide = 4;

    /// <summary>The opaque white used to clear the frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>An opaque red.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>The byte value tiles are filled with.</summary>
    private const byte Fill = 0x7F;

    /// <summary>The offset of a second rectangle from the first.</summary>
    private const double Offset = 12;

    /// <summary>The width and height of a clip.</summary>
    private const double ClipSide = 10;

    /// <summary>Draws three frames over one tile: runs that alternate smooth and nearest sampling under different clips, the same tile again unchanged, and the tile after it was written to.</summary>
    /// <param name="backend">The backend, sized to <see cref="FrameSide"/>.</param>
    internal static void DrawMixedRuns(IRenderBackend backend)
    {
        using var tile = backend.Surfaces.Create(TileSide, TileSide);
        _ = tile.Write(0, static (target, in _) => FillWith(target.Pixels, Fill));
        MixedFrame(backend, tile);
        MixedFrame(backend, tile);
        _ = tile.Write(0, static (target, in _) => FillWith(target.Pixels, 0));
        MixedFrame(backend, tile);
    }

    /// <summary>Draws a frame with more rectangles than the first vertex buffer holds.</summary>
    /// <param name="backend">The backend, sized to <see cref="FrameSide"/>.</param>
    /// <param name="count">The number of rectangles.</param>
    internal static void DrawManyRects(IRenderBackend backend, int count)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(White);
        for (var i = 0; i < count; i++)
        {
            pass.FillRect(new(i % FrameSide, i % TileSide, 1, 1), Red);
        }
    }

    /// <summary>Draws a frame with a tile of its own for each of many tiles, more than the first view heap holds.</summary>
    /// <param name="backend">The backend, sized to <see cref="FrameSide"/>.</param>
    /// <param name="count">The number of tiles.</param>
    internal static void DrawManyTiles(IRenderBackend backend, int count)
    {
        var tiles = new List<IRenderSurface>(count);
        try
        {
            for (var i = 0; i < count; i++)
            {
                var tile = backend.Surfaces.Create(1, 1);
                tiles.Add(tile);
                _ = tile.Write(0, static (target, in _) => FillWith(target.Pixels, Fill));
            }

            using var pass = backend.BeginFrame();
            pass.Clear(White);
            foreach (var tile in tiles)
            {
                pass.DrawSurface(tile, new(0, 0, 1, 1), smooth: false);
            }
        }
        finally
        {
            foreach (var tile in tiles)
            {
                tile.Dispose();
            }
        }
    }

    /// <summary>
    /// Draws a frame with a red tile over a white clear and disposes the tile before the frame ends, as a tile owner on another thread can.
    /// The frame must show the white clear alone.
    /// </summary>
    /// <param name="backend">The backend, sized to <see cref="FrameSide"/>.</param>
    /// <param name="uploadedBefore">Whether an earlier frame draws the tile first, so it already has its GPU objects when it is disposed.</param>
    internal static void DrawTileDisposedBeforeTheFrameEnds(IRenderBackend backend, bool uploadedBefore)
    {
        var tile = backend.Surfaces.Create(TileSide, TileSide);
        try
        {
            _ = tile.Write(0, static (target, in _) => FillRed(target.Pixels));
            if (uploadedBefore)
            {
                DrawRedTile(backend, tile, dispose: false);
            }

            DrawRedTile(backend, tile, dispose: true);
        }
        finally
        {
            tile.Dispose();
        }
    }

    /// <summary>Draws a frame with a red tile over a white clear.</summary>
    /// <param name="backend">The backend, sized to <see cref="FrameSide"/>.</param>
    internal static void DrawLiveRedTile(IRenderBackend backend)
    {
        using var tile = backend.Surfaces.Create(TileSide, TileSide);
        _ = tile.Write(0, static (target, in _) => FillRed(target.Pixels));
        DrawRedTile(backend, tile, dispose: false);
    }

    /// <summary>Draws one frame of alternating samplers and clips over a tile.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    private static void MixedFrame(IRenderBackend backend, IRenderSurface tile)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(White);
        pass.DrawSurface(tile, new(0, 0, TileSide, TileSide), smooth: true);
        pass.DrawSurface(tile, new(TileSide, 0, TileSide, TileSide), smooth: false);
        pass.DrawSurface(tile, new(0, TileSide, TileSide, TileSide), smooth: false);
        pass.SetClip(new(0, 0, ClipSide, ClipSide));
        pass.FillRect(new(0, Offset, ClipSide, ClipSide), Red);
        pass.DrawSurface(tile, new(Offset, Offset, TileSide, TileSide), smooth: true);
        pass.SetClip(new(Offset, 0, ClipSide, ClipSide));
        pass.DrawSurface(tile, new(Offset, 0, TileSide, TileSide), smooth: true);
        pass.ClearClip();
        pass.FillRect(new(Offset, Offset, TileSide, TileSide), Red);
    }

    /// <summary>Draws a frame with a tile in its top left corner over a white clear.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="dispose">Whether to dispose the tile after it is drawn and before the frame ends.</param>
    private static void DrawRedTile(IRenderBackend backend, IRenderSurface tile, bool dispose)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(White);
        pass.DrawSurface(tile, new(0, 0, TileSide, TileSide), smooth: false);
        if (dispose)
        {
            tile.Dispose();
        }
    }

    /// <summary>Fills premultiplied BGRA pixels with opaque red.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool FillRed(Span<byte> pixels)
    {
        const int blue = 0;
        const int green = 1;
        const int red = 2;
        const int alpha = 3;
        const int bytesPerPixel = 4;
        for (var at = 0; at + alpha < pixels.Length; at += bytesPerPixel)
        {
            pixels[at + blue] = 0;
            pixels[at + green] = 0;
            pixels[at + red] = byte.MaxValue;
            pixels[at + alpha] = byte.MaxValue;
        }

        return true;
    }

    /// <summary>Fills pixels with one byte value.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool FillWith(Span<byte> pixels, byte value)
    {
        pixels.Fill(value);
        return true;
    }
}
