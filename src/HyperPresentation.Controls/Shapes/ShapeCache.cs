// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// The anti-aliased pieces controls are drawn from: rounded corners, glyphs and soft shadows. Each piece is drawn once into a
/// surface of the render backend the cache was made for and then only placed, so a frame of controls is the backend's cheapest
/// work: solid rectangles and small cached pictures. A cache belongs to one backend; make a new one when the backend changes.
/// A piece that is already kept is found without a lock.
/// </summary>
[DebuggerDisplay("ShapeCache: {Count} tiles")]
public sealed class ShapeCache : IDisposable
{
    /// <summary>The tiles kept before <see cref="Trim"/> starts letting the ones no frame uses go, enough for every look of every control of a few schemes.</summary>
    private const int MostTiles = 1024;

    /// <summary>The frames a tile may go unasked before a trim lets it go first, so a look that comes back soon stays.</summary>
    private const int StaleFrames = 120;

    /// <summary>The corners.</summary>
    private readonly SurfaceTable<CornerKey> _corners = new();

    /// <summary>The glyphs.</summary>
    private readonly SurfaceTable<GlyphKey> _glyphs = new();

    /// <summary>The shadow pieces.</summary>
    private readonly SurfaceTable<ShadowKey> _shadows = new();

    /// <summary>The icons of a window's icon set.</summary>
    private readonly SurfaceTable<IconKey> _icons = new();

    /// <summary>Initializes a new instance of the <see cref="ShapeCache"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the controls are drawn with.</param>
    public ShapeCache(IRenderSurfaceFactory surfaces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        Surfaces = surfaces;
    }

    /// <summary>Gets the factory the tiles are made with.</summary>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <summary>Gets the number of tiles of icons kept.</summary>
    public int IconCount => _icons.Count;

    /// <summary>Gets the memory the tiles of icons use, in bytes.</summary>
    public long IconBytes => _icons.Bytes;

    /// <summary>Gets the number of tiles kept.</summary>
    public int Count => _corners.Count + _glyphs.Count + _shadows.Count + _icons.Count;

    /// <summary>Gets the tile of a corner.</summary>
    /// <param name="key">The corner.</param>
    /// <returns>The tile.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Corner(in CornerKey key) =>
        _corners.Get(Surfaces, in key, new(key.Radius, key.Radius), static (target, in corner) => CornerRaster.Write(target, in corner));

    /// <summary>Gets the tile of a glyph.</summary>
    /// <param name="key">The glyph.</param>
    /// <returns>The tile.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Glyph(in GlyphKey key) =>
        _glyphs.Get(Surfaces, in key, new(key.Size, key.Size), static (target, in glyph) => GlyphRaster.Write(target, in glyph));

    /// <summary>Gets the tile of an icon at a size and in a colour, drawn the first time it is asked for.</summary>
    /// <param name="key">The icon.</param>
    /// <returns>The tile.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Icon(in IconKey key) =>
        _icons.Get(Surfaces, in key, new(key.Size, key.Size), static (target, in icon) => IconRaster.Write(target, in icon));

    /// <summary>Lets go of every tile of an icon, at every size and colour.</summary>
    /// <param name="id">The identity of the icon's pixels.</param>
    /// <returns>The number of tiles let go.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int EvictIcon(long id) => _icons.RemoveWhere(id, static (key, wanted) => key.Image.Id == wanted);

    /// <summary>Gets the tile of a piece of a shadow.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The tile.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Shadow(in ShadowKey key) =>
        _shadows.Get(Surfaces, in key, ShadowRaster.SizeOf(in key), static (target, in piece) => ShadowRaster.Write(target, in piece));

    /// <summary>
    /// Ends the frame that was just drawn, and lets tiles go when more are kept than any steady set of looks needs, as when colours are
    /// animated. The tiles the frame placed always stay, so call it only after the frame is presented, never while a frame is being drawn.
    /// Tiles unasked for a long while go first, and only then the ones the frame did not use.
    /// </summary>
    /// <returns><see langword="true"/> when tiles were let go.</returns>
    public bool Trim()
    {
        var removed = 0;
        if (Count > MostTiles)
        {
            removed = RemoveIdle(StaleFrames);
            if (Count > MostTiles)
            {
                removed += RemoveIdle(1);
            }
        }

        _corners.NextFrame();
        _glyphs.NextFrame();
        _shadows.NextFrame();
        _icons.NextFrame();
        return removed > 0;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _corners.Clear();
        _glyphs.Clear();
        _shadows.Clear();
        _icons.Clear();
    }

    /// <summary>Lets go of the tiles no frame asked for lately.</summary>
    /// <param name="frames">How many frames, counting the current one, a tile may go unasked.</param>
    /// <returns>The number of tiles let go.</returns>
    private int RemoveIdle(int frames) =>
        _corners.RemoveIdle(frames) + _glyphs.RemoveIdle(frames) + _shadows.RemoveIdle(frames) + _icons.RemoveIdle(frames);
}
