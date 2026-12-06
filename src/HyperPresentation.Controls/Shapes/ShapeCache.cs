// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// The anti-aliased pieces controls are drawn from: rounded corners, glyphs and soft shadows. Each piece is drawn once into a
/// surface of the render backend the cache was made for and then only placed, so a frame of controls is the backend's cheapest
/// work: solid rectangles and small cached pictures. A cache belongs to one backend; make a new one when the backend changes.
/// </summary>
[DebuggerDisplay("ShapeCache: {Count} tiles")]
public sealed class ShapeCache : IDisposable
{
    /// <summary>The tiles kept before <see cref="Trim"/> lets them all go, enough for every look of every control of a few schemes.</summary>
    private const int MostTiles = 1024;

    /// <summary>Guards the tables.</summary>
    private readonly Lock _gate = new();

    /// <summary>The corners.</summary>
    private readonly SurfaceTable<CornerKey> _corners = new();

    /// <summary>The glyphs.</summary>
    private readonly SurfaceTable<GlyphKey> _glyphs = new();

    /// <summary>The shadow pieces.</summary>
    private readonly SurfaceTable<ShadowKey> _shadows = new();

    /// <summary>Initializes a new instance of the <see cref="ShapeCache"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the controls are drawn with.</param>
    public ShapeCache(IRenderSurfaceFactory surfaces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        Surfaces = surfaces;
    }

    /// <summary>Gets the factory the tiles are made with.</summary>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <summary>Gets the number of tiles kept.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _corners.Count + _glyphs.Count + _shadows.Count;
            }
        }
    }

    /// <summary>Gets the tile of a corner.</summary>
    /// <param name="key">The corner.</param>
    /// <returns>The tile.</returns>
    public IRenderSurface Corner(in CornerKey key)
    {
        lock (_gate)
        {
            return _corners.Get(Surfaces, in key, new(key.Radius, key.Radius), static (target, in corner) => CornerRaster.Write(target, in corner));
        }
    }

    /// <summary>Gets the tile of a glyph.</summary>
    /// <param name="key">The glyph.</param>
    /// <returns>The tile.</returns>
    public IRenderSurface Glyph(in GlyphKey key)
    {
        lock (_gate)
        {
            return _glyphs.Get(Surfaces, in key, new(key.Size, key.Size), static (target, in glyph) => GlyphRaster.Write(target, in glyph));
        }
    }

    /// <summary>Gets the tile of a piece of a shadow.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The tile.</returns>
    public IRenderSurface Shadow(in ShadowKey key)
    {
        lock (_gate)
        {
            return _shadows.Get(Surfaces, in key, ShadowRaster.SizeOf(in key), static (target, in piece) => ShadowRaster.Write(target, in piece));
        }
    }

    /// <summary>
    /// Lets every tile go when more are kept than any steady set of looks needs, as when colours are animated. Call it between
    /// frames, never while a frame that placed the tiles is being drawn.
    /// </summary>
    /// <returns><see langword="true"/> when the tiles were let go.</returns>
    public bool Trim()
    {
        lock (_gate)
        {
            if (_corners.Count + _glyphs.Count + _shadows.Count <= MostTiles)
            {
                return false;
            }

            ClearAll();
            return true;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            ClearAll();
        }
    }

    /// <summary>Disposes every tile.</summary>
    private void ClearAll()
    {
        _corners.Clear();
        _glyphs.Clear();
        _shadows.Clear();
    }
}
