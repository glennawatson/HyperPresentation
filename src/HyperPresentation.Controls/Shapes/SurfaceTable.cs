// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Tiles drawn once and kept by what they show. A tile that is already kept is found without taking a lock, so the thread that draws
/// frames pays nothing for it; making, letting go of and clearing tiles take the table's own lock. Each tile remembers the frame it was
/// last asked for in, so tiles no frame uses any more can be let go while the ones a frame just placed stay.
/// </summary>
/// <typeparam name="TKey">What a tile shows.</typeparam>
[DebuggerDisplay("SurfaceTable: {Count} tiles")]
public sealed class SurfaceTable<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>The tiles by what they show.</summary>
    private readonly ConcurrentDictionary<TKey, Held> _tiles = [];

    /// <summary>Guards making and letting go of tiles.</summary>
    private readonly Lock _gate = new();

    /// <summary>The number of tiles kept.</summary>
    private int _count;

    /// <summary>The number of the frame being drawn.</summary>
    private int _frame;

    /// <summary>Gets the number of tiles kept.</summary>
    public int Count => Volatile.Read(ref _count);

    /// <summary>Gets the memory the tiles use, in bytes.</summary>
    public long Bytes
    {
        get
        {
            var bytes = 0L;
            foreach (var (_, held) in _tiles)
            {
                bytes += held.Tile.ByteSize;
            }

            return bytes;
        }
    }

    /// <summary>Gets a tile, drawing it the first time it is asked for.</summary>
    /// <param name="factory">Makes surfaces for the render backend the tiles are drawn with.</param>
    /// <param name="key">What the tile shows.</param>
    /// <param name="size">The tile's size.</param>
    /// <param name="writer">Draws the tile.</param>
    /// <returns>The tile.</returns>
    public IRenderSurface Get(IRenderSurfaceFactory factory, in TKey key, TileSize size, SurfaceWriter<TKey> writer)
    {
        var frame = Volatile.Read(ref _frame);
        if (_tiles.TryGetValue(key, out var held))
        {
            held.LastFrame = frame;
            return held.Tile;
        }

        lock (_gate)
        {
            // Another thread may have made the tile while this one waited for the lock.
            if (_tiles.TryGetValue(key, out held))
            {
                held.LastFrame = frame;
                return held.Tile;
            }

            var tile = factory.Create(Math.Max(1, size.Width), Math.Max(1, size.Height));
            _ = tile.Write(in key, writer);
            _ = _tiles.TryAdd(key, new(tile, frame));
            _ = Interlocked.Increment(ref _count);
            return tile;
        }
    }

    /// <summary>Starts the next frame: tiles asked for from now on count as used in it.</summary>
    public void NextFrame() => _ = Interlocked.Increment(ref _frame);

    /// <summary>Disposes and forgets the tiles that were not asked for in the last frames, so the ones the current frame placed stay.</summary>
    /// <param name="frames">How many frames, counting the current one, a tile may go unasked; at least 1.</param>
    /// <returns>The number of tiles let go.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="frames"/> is below 1.</exception>
    public int RemoveIdle([Range(1, int.MaxValue)] int frames)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(frames, 1);
        return RemoveWhere(Volatile.Read(ref _frame) - frames, static (_, held, lastToKeep) => held.LastFrame <= lastToKeep);
    }

    /// <summary>Disposes and forgets the tiles whose keys match.</summary>
    /// <typeparam name="TState">The type of what the match needs.</typeparam>
    /// <param name="state">What the match needs.</param>
    /// <param name="matches">Says whether a key's tile goes.</param>
    /// <returns>The number of tiles let go.</returns>
    public int RemoveWhere<TState>(TState state, Func<TKey, TState, bool> matches)
    {
        ArgumentNullException.ThrowIfNull(matches);
        return RemoveWhere(new Match<TState>(matches, state), static (key, _, wanted) => wanted.Matches(key, wanted.State));
    }

    /// <summary>Disposes every tile and forgets them.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            foreach (var (_, held) in _tiles)
            {
                held.Tile.Dispose();
            }

            _tiles.Clear();
            Volatile.Write(ref _count, 0);
        }
    }

    /// <summary>Disposes and forgets the tiles a test says go.</summary>
    /// <typeparam name="TState">The type of what the test needs.</typeparam>
    /// <param name="state">What the test needs.</param>
    /// <param name="goes">Says whether a tile goes.</param>
    /// <returns>The number of tiles let go.</returns>
    private int RemoveWhere<TState>(TState state, Func<TKey, Held, TState, bool> goes)
    {
        lock (_gate)
        {
            var removed = 0;
            foreach (var (key, held) in _tiles)
            {
                if (!goes(key, held, state) || !_tiles.TryRemove(key, out _))
                {
                    continue;
                }

                held.Tile.Dispose();
                removed++;
            }

            _ = Interlocked.Add(ref _count, -removed);
            return removed;
        }
    }

    /// <summary>A key test and what it needs, passed together to the one loop that lets tiles go.</summary>
    /// <typeparam name="TState">The type of what the test needs.</typeparam>
    /// <param name="Matches">Says whether a key's tile goes.</param>
    /// <param name="State">What the test needs.</param>
    private readonly record struct Match<TState>(Func<TKey, TState, bool> Matches, TState State);

    /// <summary>A kept tile and the frame it was last asked for in.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="lastFrame">The frame the tile was last asked for in.</param>
    private sealed class Held(IRenderSurface tile, int lastFrame)
    {
        /// <summary>Gets the tile.</summary>
        internal IRenderSurface Tile { get; } = tile;

        /// <summary>Gets or sets the number of the frame the tile was last asked for in.</summary>
        internal int LastFrame { get; set; } = lastFrame;
    }
}
