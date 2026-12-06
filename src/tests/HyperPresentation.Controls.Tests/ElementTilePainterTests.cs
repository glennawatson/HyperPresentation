// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how tile rows are drawn: selection and hover, pictures uploaded once, and surfaces let go of when their tiles are not drawn.</summary>
public sealed class ElementTilePainterTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 400;

    /// <summary>The tiles of a row.</summary>
    private const int Columns = 3;

    /// <summary>The side of a test tile's picture.</summary>
    private const int TileSide = 32;

    /// <summary>The side of a picture bigger than the tile it fills, so it is drawn smaller.</summary>
    private const int Big = 200;

    /// <summary>The height of the box a row is drawn in.</summary>
    private const int RowBox = 120;

    /// <summary>The ink of captions, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF202020;

    /// <summary>Verifies that a row uploads each picture once, and draws the selected and hovered tiles and tiles without a picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawRow_UploadsEachPictureOnce()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        using var tiles = new TileView
        {
            Tiles = [new("Selected", Picture(TileSide)), new("Hovered", Picture(Big)), new("Bare", null)],
            Columns = Columns,
            TileSize = TileSide,
            SelectedIndex = 0,
            HoverTile = 1,
        };

        DrawRow(frame, look, tiles);
        DrawRow(frame, look, tiles);

        await Assert.That(tiles.Surfaces.Count).IsEqualTo(Columns - 1);
        await Assert.That(tiles.Drawn.Count).IsEqualTo(Columns - 1);
    }

    /// <summary>Verifies that a picture that is not complete is not uploaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawRow_SkipsAnIncompletePicture()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        using var tiles = new TileView { Tiles = [new("Short", new(TileSide, TileSide, new byte[1]))], Columns = Columns, TileSize = TileSide };

        DrawRow(frame, look, tiles);

        await Assert.That(tiles.Surfaces.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that letting go disposes the surfaces of pictures that were not drawn since, and keeps those that were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LetGo_DropsSurfacesOfPicturesNotDrawn()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var kept = Picture(TileSide);
        var dropped = Picture(TileSide);
        using var tiles = new TileView { Tiles = [new("Kept", kept), new("Dropped", dropped)], Columns = Columns, TileSize = TileSide };
        DrawRow(frame, look, tiles);
        ElementTilePainter.LetGo(tiles);
        tiles.Tiles = [new("Kept", kept)];

        DrawRow(frame, look, tiles);
        ElementTilePainter.LetGo(tiles);

        await Assert.That(tiles.Surfaces.ContainsKey(kept)).IsTrue();
        await Assert.That(tiles.Surfaces.ContainsKey(dropped)).IsFalse();
        await Assert.That(tiles.Drawn.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that drawing with another surface maker throws the old surfaces away and uploads again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawRow_WithAnotherSurfaceMaker_UploadsAgain()
    {
        using var first = new CpuFrame(Side, Side);
        using var second = new CpuFrame(Side, Side);
        using var tiles = new TileView { Tiles = [new("Only", Picture(TileSide))], Columns = Columns, TileSize = TileSide };
        DrawRow(first, TestLook.For(first.Shapes), tiles);
        var old = tiles.Surfaces.Values.Single();

        DrawRow(second, TestLook.For(second.Shapes), tiles);

        await Assert.That(tiles.Surfaces.Values.Single()).IsNotSameReferenceAs(old);
        await Assert.That(tiles.SurfaceMaker).IsSameReferenceAs(second.Shapes.Surfaces);
    }

    /// <summary>Draws the first row of a tile view into a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The tile view.</param>
    private static void DrawRow(CpuFrame frame, Painting.ControlLook look, TileView tiles)
    {
        using var pass = frame.Backend.BeginFrame();
        ElementTilePainter.DrawRow(pass, look, tiles, 0, new(0, 0, Side, RowBox), Ink);
    }

    /// <summary>Makes a blank square picture.</summary>
    /// <param name="side">The side in pixels.</param>
    /// <returns>The picture.</returns>
    private static ImagePixels Picture(int side) => new(side, side, new byte[side * side * sizeof(uint)]);
}
