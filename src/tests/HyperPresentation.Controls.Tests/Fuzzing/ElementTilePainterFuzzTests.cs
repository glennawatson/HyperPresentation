// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that tile views draw tiles with and without pictures, and hold pictures' surfaces only for pictures they still show.</summary>
public sealed class ElementTilePainterFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 160;

    /// <summary>The most pictures in the pool.</summary>
    private const int MostPictures = 6;

    /// <summary>The most tiles.</summary>
    private const int MostTiles = 12;

    /// <summary>The largest side of a picture, in pixels.</summary>
    private const int MostPixels = 12;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Gets a picture that is whole, or one whose bytes do not fill its size.</summary>
    private static Gen<ImagePixels> Pictures { get; } = Gen.Select(
        Gen.Int[0, MostPixels],
        Gen.Int[0, MostPixels],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))),
        static (width, height, whole) => new ImagePixels(width, height, new byte[whole ? width * height * BytesPerPixel : 1]));

    /// <summary>Verifies tiles draw whether or not they hold pictures, and after any change of tiles the view keeps surfaces only for pictures it still holds and forgets what it drew.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnyTilesAndPictures_KeepsSurfacesOnlyForPicturesStillHeld()
    {
        var checkedCases = 0;
        Gen.Select(Pictures.Array[1, MostPictures], Gen.Int[0, MostPictures].Array[0, MostTiles], Gen.Int[0, MostPictures].Array[0, MostTiles], Gen.Bool, Gen.Int[1, MostPixels << 2]).Sample(
            (pictures, first, second, multi, size) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tiles = new TileView { Tiles = TilesOf(pictures, first), IsMultiSelect = multi, TileSize = size };
                using var driver = new ElementDriver(tiles, Side, Side);
                driver.Paint();
                if (!Sound(tiles, pictures, first))
                {
                    return false;
                }

                tiles.Tiles = TilesOf(pictures, second);
                driver.Paint();
                return Sound(tiles, pictures, second);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a row drawn straight onto a frame draws whatever its index and box, and leaves the view's record of drawn pictures to be let go of.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DrawRow_AnyRowAndBox_IsDrawnAndThenLetGo()
    {
        var checkedCases = 0;
        Gen.Select(Pictures.Array[1, MostPictures], Gen.Int[0, MostPictures].Array[1, MostTiles], Gen.Int[-1, MostTiles], Gen.Double[0, Side], Gen.Double[0, Side], Gen.UInt).Sample(
            (pictures, order, row, width, height, ink) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tiles = new TileView { Tiles = TilesOf(pictures, order) };
                using var driver = new ElementDriver(tiles, Side, Side);
                using var pass = driver.Frame.Backend.BeginFrame();
                ElementTilePainter.DrawRow(pass, driver.Host.Look, tiles, Math.Clamp(row, 0, tiles.Tiles.Count), new(0, 0, width, height), ink);
                ElementTilePainter.LetGo(tiles);
                return Sound(tiles, pictures, order);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes tiles that hold pictures of the pool, by number; a number past the pool makes a tile with no picture.</summary>
    /// <param name="pictures">The pool.</param>
    /// <param name="order">Which picture each tile holds.</param>
    /// <returns>The tiles.</returns>
    private static Tile[] TilesOf(ImagePixels[] pictures, int[] order) =>
        [.. order.Select(index => new Tile($"Tile {index}", index < pictures.Length ? pictures[index] : null))];

    /// <summary>Checks the view's surfaces are for pictures its tiles hold and that it has forgotten what it drew.</summary>
    /// <param name="tiles">The view.</param>
    /// <param name="pictures">The pool.</param>
    /// <param name="order">Which picture each tile holds.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Sound(TileView tiles, ImagePixels[] pictures, int[] order) =>
        tiles.Drawn.Count == 0
        && tiles.Surfaces.Keys.All(held => Array.Exists(order, index => index < pictures.Length && ReferenceEquals(pictures[index], held) && held.IsComplete));
}
