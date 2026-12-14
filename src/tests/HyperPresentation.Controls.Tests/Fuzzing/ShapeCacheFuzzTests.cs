// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the shape cache over any run of corner, glyph and shadow lookups and trims: a key gives the same tile until a trim lets
/// the tiles go, the count is the keys looked up, and a corner or glyph tile has its key's size, or one pixel for a size below it.
/// </summary>
public sealed class ShapeCacheFuzzTests
{
    /// <summary>The most lookups in one run.</summary>
    private const int MostSteps = 60;

    /// <summary>The largest radius, size or reach, small so keys repeat.</summary>
    private const int Largest = 12;

    /// <summary>The colours a key is drawn from, few so keys repeat.</summary>
    private static readonly uint[] Colours = [0, 0xFF000000, 0x80FF0000, 0xFFFFFFFF];

    /// <summary>What a step looks up.</summary>
    private enum ShapeKind
    {
        /// <summary>A corner.</summary>
        Corner = 0,

        /// <summary>A glyph.</summary>
        Glyph = 1,

        /// <summary>A piece of a shadow.</summary>
        Shadow = 2,

        /// <summary>Trims the cache.</summary>
        Trim = 3,
    }

    /// <summary>Gets one step: the shape, two sizes, a colour, and which corner, glyph or shadow piece.</summary>
    private static Gen<(ShapeKind Kind, int Size, int Line, uint Colour, int Part)> Steps { get; } =
        Gen.Select(Gen.Enum<ShapeKind>(), Gen.Int[-1, Largest], Gen.Int[-1, Largest >> 1], Gen.OneOf(Colours), Gen.Int[0, Largest]);

    /// <summary>Verifies the cache's promises after every lookup and trim of any run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLookups_KeepTheCachesPromises()
    {
        var checkedCases = 0;
        Steps.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a cache needs a surface factory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingFactory_IsRefused() =>
        await Assert.That(static () => new ShapeCache(null!)).Throws<ArgumentNullException>();

    /// <summary>Runs the steps and checks the cache after each.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool Run((ShapeKind Kind, int Size, int Line, uint Colour, int Part)[] steps)
    {
        using var cache = new ShapeCache(new CpuSurfaceFactory());
        var tiles = new Dictionary<object, IRenderSurface>();
        foreach (var (kind, size, line, colour, part) in steps)
        {
            if (kind == ShapeKind.Trim)
            {
                // Run steps are far fewer than the cache's limit, so a trim keeps every tile.
                if (cache.Trim())
                {
                    return false;
                }

                continue;
            }

            object key = kind switch
            {
                ShapeKind.Corner => new CornerKey(size, line, colour, colour ^ uint.MaxValue, (Corner)(part % (int)(Corner.BottomRight + 1))),
                ShapeKind.Glyph => new GlyphKey((GlyphKind)(part % Enum.GetValues<GlyphKind>().Length), size, line, colour),
                _ => new ShadowKey(size, line, colour, (ShadowPart)(part % Enum.GetValues<ShadowPart>().Length)),
            };
            if (!Look(cache, key, tiles))
            {
                return false;
            }
        }

        return cache.Count == tiles.Count;
    }

    /// <summary>Looks a key up and checks the tile it gives.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="key">The key.</param>
    /// <param name="tiles">The tiles given so far, by key.</param>
    /// <returns><see langword="true"/> when the tile is the one given before, or a new one of the right size.</returns>
    private static bool Look(ShapeCache cache, object key, Dictionary<object, IRenderSurface> tiles)
    {
        var tile = key switch
        {
            CornerKey corner => cache.Corner(corner),
            GlyphKey glyph => cache.Glyph(glyph),
            _ => cache.Shadow((ShadowKey)key),
        };

        if (tiles.TryGetValue(key, out var earlier))
        {
            return ReferenceEquals(earlier, tile);
        }

        tiles[key] = tile;

        // A tile has at least one pixel a side, however small its key asks for.
        var side = key switch
        {
            CornerKey corner => Math.Max(1, corner.Radius),
            GlyphKey glyph => Math.Max(1, glyph.Size),
            _ => -1,
        };
        return side < 0 || (tile.Width == side && tile.Height == side);
    }
}
