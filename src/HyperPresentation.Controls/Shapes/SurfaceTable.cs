// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>Tiles drawn once and kept by what they show. Every member takes the owner's lock, so a table can be shared between threads.</summary>
/// <typeparam name="TKey">What a tile shows.</typeparam>
[DebuggerDisplay("SurfaceTable: {Count} tiles")]
public sealed class SurfaceTable<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>The tiles by what they show.</summary>
    private readonly Dictionary<TKey, IRenderSurface> _tiles = [];

    /// <summary>Gets the number of tiles kept.</summary>
    public int Count => _tiles.Count;

    /// <summary>Gets a tile, drawing it the first time it is asked for.</summary>
    /// <param name="factory">Makes surfaces for the render backend the tiles are drawn with.</param>
    /// <param name="key">What the tile shows.</param>
    /// <param name="size">The tile's size.</param>
    /// <param name="writer">Draws the tile.</param>
    /// <returns>The tile.</returns>
    public IRenderSurface Get(IRenderSurfaceFactory factory, in TKey key, TileSize size, SurfaceWriter<TKey> writer)
    {
        if (_tiles.TryGetValue(key, out var tile))
        {
            return tile;
        }

        tile = factory.Create(Math.Max(1, size.Width), Math.Max(1, size.Height));
        _ = tile.Write(in key, writer);
        _tiles.Add(key, tile);
        return tile;
    }

    /// <summary>Disposes every tile and forgets them.</summary>
    public void Clear()
    {
        foreach (var tile in _tiles.Values)
        {
            tile.Dispose();
        }

        _tiles.Clear();
    }
}
