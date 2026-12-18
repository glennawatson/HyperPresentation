// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>One whole frame of an app's canvas: the canvas colour, a grid of cached tiles and a translucent selection fill.</summary>
internal static class CanvasFrame
{
    /// <summary>The frame width in pixels.</summary>
    internal const int FrameWidth = 1920;

    /// <summary>The frame height in pixels.</summary>
    internal const int FrameHeight = 1080;

    /// <summary>The tile edge in pixels, matching the canvas tile grid.</summary>
    internal const int TileEdge = 512;

    /// <summary>The tile columns that cover the frame.</summary>
    internal const int Columns = 4;

    /// <summary>The tile rows that cover the frame.</summary>
    internal const int Rows = 3;

    /// <summary>The opaque canvas colour behind the pages.</summary>
    internal const uint Canvas = 0xFF303030;

    /// <summary>The byte written into every channel of the tiles: opaque white paper, the common page tile.</summary>
    internal const byte Paper = 0xFF;

    /// <summary>The translucent selection colour.</summary>
    private const uint Selection = 0x663388FF;

    /// <summary>The left edge of the selection.</summary>
    private const double SelectionLeft = 200;

    /// <summary>The top edge of the selection.</summary>
    private const double SelectionTop = 300;

    /// <summary>The width of the selection.</summary>
    private const double SelectionWidth = 900;

    /// <summary>The height of the selection.</summary>
    private const double SelectionHeight = 24;

    /// <summary>Creates the tile grid of a backend and fills every tile with opaque white.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns>The tiles, row by row.</returns>
    internal static IRenderSurface[] CreateTiles(IRenderBackend backend)
    {
        var tiles = new IRenderSurface[Columns * Rows];
        for (var i = 0; i < tiles.Length; i++)
        {
            tiles[i] = backend.Surfaces.Create(TileEdge, TileEdge);
            _ = tiles[i].Write(0, static (target, in _) =>
            {
                target.Pixels.Fill(Paper);
                return true;
            });
        }

        return tiles;
    }

    /// <summary>Disposes every tile.</summary>
    /// <param name="tiles">The tiles.</param>
    internal static void DisposeTiles(IRenderSurface[] tiles)
    {
        foreach (var tile in tiles)
        {
            tile.Dispose();
        }
    }

    /// <summary>Draws one frame: a canvas colour, the tile grid and a selection.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tiles">The tiles, row by row.</param>
    /// <param name="scale">How much the tiles are stretched.</param>
    /// <param name="smooth">Whether stretched tiles are sampled smoothly.</param>
    /// <param name="canvas">The colour the frame is cleared to.</param>
    internal static void Draw(IRenderBackend backend, IRenderSurface[] tiles, double scale, bool smooth, uint canvas)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(canvas);
        var edge = TileEdge * scale;
        for (var i = 0; i < tiles.Length; i++)
        {
            var row = Math.DivRem(i, Columns, out var column);
            pass.DrawSurface(tiles[i], new(column * edge, row * edge, edge, edge), smooth);
        }

        pass.FillRect(new(SelectionLeft, SelectionTop, SelectionWidth, SelectionHeight), Selection);
    }
}
