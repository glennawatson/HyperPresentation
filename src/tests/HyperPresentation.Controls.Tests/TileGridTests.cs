// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how sheets are cut into tiles: scale keys, pixel sizes, tile counts and the tiles a region touches.</summary>
public sealed class TileGridTests
{
    /// <summary>The scale steps of a scale key.</summary>
    private const int Steps = 1024;

    /// <summary>The scale used by the key tests.</summary>
    private const float Scale = 1.5F;

    /// <summary>A pixel width that spans three tiles, the last one partly.</summary>
    private const int Width = 1100;

    /// <summary>A pixel height that spans two tiles, the last one partly.</summary>
    private const int Height = 600;

    /// <summary>The columns of the test sheet.</summary>
    private const int Columns = 3;

    /// <summary>The rows of the test sheet.</summary>
    private const int Rows = 2;

    /// <summary>The width of the last column's tile.</summary>
    private const int LastTileWidth = 76;

    /// <summary>The height of the last row's tile.</summary>
    private const int LastTileHeight = 88;

    /// <summary>A coordinate far beyond the sheet.</summary>
    private const double Far = 100_000;

    /// <summary>The width of a tile in pixels.</summary>
    private const int TileEdge = 512;

    /// <summary>The width of a preview in pixels.</summary>
    private const int PreviewEdge = 220;

    /// <summary>The most a sheet is zoomed.</summary>
    private const float MostZoom = 64F;

    /// <summary>The pixels in an inch.</summary>
    private const float PixelsPerInch = 96F;

    /// <summary>The points in an inch.</summary>
    private const float PointsPerInch = 72F;

    /// <summary>A width that does not fall on a whole pixel.</summary>
    private const float OddWidth = 10.2F;

    /// <summary>A height that does not fall on a whole pixel.</summary>
    private const float OddHeight = 20.1F;

    /// <summary>The pixels a width of <see cref="OddWidth"/> takes.</summary>
    private const int OddPixelWidth = 11;

    /// <summary>The pixels a height of <see cref="OddHeight"/> takes.</summary>
    private const int OddPixelHeight = 21;

    /// <summary>A sheet width in points.</summary>
    private const float PointWidth = 10;

    /// <summary>Half, as a scale.</summary>
    private const float Half = 0.5F;

    /// <summary>Two, as a multiplier of the preview width.</summary>
    private const float Doubled = 2;

    /// <summary>Verifies the constants of the grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constants_AreTheGridsFixedSizes()
    {
        await Assert.That(TileGrid.TileSize).IsEqualTo(TileEdge);
        await Assert.That(TileGrid.PreviewWidth).IsEqualTo(PreviewEdge);
        await Assert.That(TileGrid.MaxScale).IsEqualTo(MostZoom * PixelsPerInch / PointsPerInch);
    }

    /// <summary>Verifies that a scale survives the round trip through its key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScaleKey_RoundTrips()
    {
        var key = TileGrid.ToScaleKey(Scale);

        await Assert.That(key).IsEqualTo((int)(Scale * Steps));
        await Assert.That(TileGrid.FromScaleKey(key)).IsEqualTo(Scale);
    }

    /// <summary>Verifies the pixel size of a sheet rounds up and is never below one pixel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSheetPixelSize_RoundsUpAndKeepsAPixel()
    {
        TileGrid.GetSheetPixelSize(new(OddWidth, OddHeight), 1, out var width, out var height);
        TileGrid.GetSheetPixelSize(new(PointWidth, PointWidth), 0, out var tinyWidth, out var tinyHeight);

        await Assert.That(width).IsEqualTo(OddPixelWidth);
        await Assert.That(height).IsEqualTo(OddPixelHeight);
        await Assert.That(tinyWidth).IsEqualTo(1);
        await Assert.That(tinyHeight).IsEqualTo(1);
    }

    /// <summary>Verifies the preview scale fits the preview width, and is one for a sheet with no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPreviewScale_FitsThePreviewWidth()
    {
        await Assert.That(TileGrid.GetPreviewScale(new(TileGrid.PreviewWidth * Doubled, 1))).IsEqualTo(Half);
        await Assert.That(TileGrid.GetPreviewScale(new(0, 1))).IsEqualTo(1F);
    }

    /// <summary>Verifies that a sheet of a tiny, endless or missing width has a finite preview scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPreviewScale_OfAnOddWidth_IsFinite()
    {
        using (Assert.Multiple())
        {
            await Assert.That(TileGrid.GetPreviewScale(new(float.Epsilon, 1))).IsEqualTo(TileGrid.MaxScale);
            await Assert.That(TileGrid.GetPreviewScale(new(float.NaN, 1))).IsEqualTo(1F);
            await Assert.That(TileGrid.GetPreviewScale(new(float.PositiveInfinity, 1))).IsEqualTo(1F);
            await Assert.That(TileGrid.GetPreviewScale(new(-1, 1))).IsEqualTo(1F);
        }
    }

    /// <summary>Verifies the tile counts and the smaller tiles at the right and bottom edges.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_CoverTheSheetWithSmallerTilesAtTheEdges()
    {
        TileGrid.GetTileCounts(Width, Height, out var columns, out var rows);
        TileGrid.GetTileSize(Width, Height, 0, 0, out var firstWidth, out var firstHeight);
        TileGrid.GetTileSize(Width, Height, Columns - 1, Rows - 1, out var lastWidth, out var lastHeight);

        await Assert.That(columns).IsEqualTo(Columns);
        await Assert.That(rows).IsEqualTo(Rows);
        await Assert.That(firstWidth).IsEqualTo(TileGrid.TileSize);
        await Assert.That(firstHeight).IsEqualTo(TileGrid.TileSize);
        await Assert.That(lastWidth).IsEqualTo(LastTileWidth);
        await Assert.That(lastHeight).IsEqualTo(LastTileHeight);
    }

    /// <summary>Verifies that a region gives the window of tiles it touches, kept inside the sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetTileWindow_ClampsToTheSheet()
    {
        var inside = TileGrid.GetTileWindow(Width, Height, TileGrid.TileSize + 1, 1, TileGrid.TileSize + Rows, TileGrid.TileSize + Rows);
        var beyond = TileGrid.GetTileWindow(Width, Height, -Far, -Far, Far, Far);

        await Assert.That(inside).IsEqualTo(new(1, 1, 0, 1));
        await Assert.That(beyond).IsEqualTo(new(0, Columns - 1, 0, Rows - 1));
    }
}
