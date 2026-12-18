// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="NeighbourPages"/>, <see cref="MemoryPressure"/> and <see cref="TileGrid"/> against plain versions of what they decide.</summary>
public sealed class SheetGridFuzzTests
{
    /// <summary>The most pages a case holds.</summary>
    private const int MostPages = 20;

    /// <summary>The most bytes a case's cache budget holds.</summary>
    private const int MostBudget = 4000;

    /// <summary>The most bytes a tile of a case holds.</summary>
    private const int MostTile = 1500;

    /// <summary>The most tiles a case puts in the cache.</summary>
    private const int MostTiles = 4;

    /// <summary>The percentage of its budget at which a cache counts as full.</summary>
    private const int FullPercent = 90;

    /// <summary>The percentage base.</summary>
    private const int Hundred = 100;

    /// <summary>The most pixels a case draws a sheet or a tile edge in.</summary>
    private const int MostPixels = 5000;

    /// <summary>The most a sheet's side is drawn in points.</summary>
    private const float MostPoints = 2000F;

    /// <summary>The pages a page number is drawn beyond the ends of the document.</summary>
    private const int Margin = 3;

    /// <summary>The finest step a scale key tells apart.</summary>
    private const float ScaleStep = 1F / 1024F;

    /// <summary>The relative error a float product may have.</summary>
    private const float Relative = 0.00001F;

    /// <summary>The pages ahead the window reaches.</summary>
    private const int AheadPages = 2;

    /// <summary>The most a scale is drawn.</summary>
    private const float MostScale = 8F;

    /// <summary>The farthest a window edge is drawn from the origin.</summary>
    private const double FarthestEdge = 6000;

    /// <summary>Gets a page number near the pages there are, or any whole number.</summary>
    private static Gen<int> Pages { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-Margin, MostPages + Margin]),
        (FuzzCounts.Rare, FuzzValues.Int));

    /// <summary>Verifies that the neighbour pages are the pages ahead and behind inside the document, nearest first in the direction of travel, and are the pages of the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Order_AnyPageAndDirection_ListsTheNeighboursInsideTheDocument()
    {
        var checkedCases = 0;
        Gen.Select(Pages, Gen.Int[0, MostPages], Gen.Bool).Sample(
            (current, count, backward) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var order = NeighbourPages.Order(current, count, backward);
                var inside = Array.TrueForAll(order, page => page >= 0 && page < count && page != current && NeighbourPages.IsInWindow(page, current));
                var wanted = Enumerable.Range(-NeighbourPages.Behind, NeighbourPages.Behind + NeighbourPages.Ahead + 1)
                    .Select(step => unchecked(current + step))
                    .Where(page => page != current && page >= 0 && page < count && NeighbourPages.IsInWindow(page, current));
                return inside && order.Length == order.Distinct().Count() && order.Order().SequenceEqual(wanted.Order()) && FirstIsNearest(order, current, backward);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(NeighbourPages.Behind).IsEqualTo(1);
        await Assert.That(NeighbourPages.Ahead).IsEqualTo(AheadPages);
    }

    /// <summary>Verifies that a page is in the window exactly when it is within the pages behind and ahead of the current one, and is not the current one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsInWindow_AnyPages_MatchesTheDistance()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            (page, current) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var distance = (long)page - current;
                return NeighbourPages.IsInWindow(page, current) == (distance >= -NeighbourPages.Behind && distance <= NeighbourPages.Ahead && distance != 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that memory is high exactly when a limit is set and the load reaches it, and that a short cache is a full one or a system under load.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MemoryPressure_AnyLoadAndCache_FollowsTheRules()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Long, Gen.Long, Gen.Int[1, MostBudget], Gen.Int[0, MostTile].Array[0, MostTiles], Gen.Bool).Sample(
            (load, high, budget, tiles, system) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var cache = new TileCache(budget);
                var key = 0;
                foreach (var size in tiles)
                {
                    cache.Add(new(key, 0, 0, 0, 0, 0), new FakeSurface(size));
                    key++;
                }

                var full = cache.CurrentBytes * Hundred >= cache.BudgetBytes * FullPercent;
                return MemoryPressure.IsHigh(load, high) == (high > 0 && load >= high)
                    && MemoryPressure.IsCacheFull(cache) == full
                    && MemoryPressure.IsShort(cache, () => system) == (full || system);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(static () => MemoryPressure.IsCacheFull(null!)).Throws<ArgumentNullException>();
        _ = MemoryPressure.IsSystemHigh();
    }

    /// <summary>Verifies that a scale key round-trips within one step, that a sheet is at least one pixel and the right ceiling, and that a preview scale makes it the preview width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TileGrid_AnyScaleAndSheet_SizesTheSheetInWholePixels()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Float[0, MostScale], Gen.Frequency((1, Gen.Const(0F)), (FuzzCounts.Common, Gen.Float[1, MostPoints])), Gen.Float[0, MostPoints]).Sample(
            (scale, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                TileGrid.GetSheetPixelSize(new(width, height), scale, out var pixelWidth, out var pixelHeight);
                var key = TileGrid.ToScaleKey(scale);
                var preview = TileGrid.GetPreviewScale(new(width, height));
                return pixelWidth >= 1 && pixelHeight >= 1 && pixelWidth >= (int)MathF.Floor(width * scale) && pixelHeight >= (int)MathF.Floor(height * scale)
                    && MathF.Abs(TileGrid.FromScaleKey(key) - scale) <= ScaleStep
                    && (width <= 0
                        ? MathF.Abs(preview - 1F) < float.Epsilon
                        : MathF.Abs((preview * width) - MathF.Min(TileGrid.PreviewWidth, TileGrid.MaxScale * width)) <= TileGrid.PreviewWidth * Relative);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(TileGrid.TileSize).IsGreaterThan(0);
        await Assert.That(TileGrid.PreviewWidth).IsGreaterThan(0);
        await Assert.That(TileGrid.MaxScale).IsGreaterThan(1F);
    }

    /// <summary>Verifies that the tile counts cover the sheet exactly, the last tile holds the rest, and a window never leaves the grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TileGrid_AnyPixelSize_CoversTheSheetWithTilesAndKeepsWindowsInside()
    {
        Gen.Select(
            Gen.Int[1, MostPixels],
            Gen.Int[1, MostPixels],
            Gen.Double[-FarthestEdge, FarthestEdge],
            Gen.Double[-FarthestEdge, FarthestEdge],
            Gen.Double[-FarthestEdge, FarthestEdge],
            Gen.Double[-FarthestEdge, FarthestEdge]).Sample(
            static (width, height, left, top, right, bottom) =>
            {
                TileGrid.GetTileCounts(width, height, out var columns, out var rows);
                var covers = columns * TileGrid.TileSize >= width && (columns - 1) * TileGrid.TileSize < width && rows * TileGrid.TileSize >= height && (rows - 1) * TileGrid.TileSize < height;
                TileGrid.GetTileSize(width, height, columns - 1, rows - 1, out var lastWidth, out var lastHeight);
                TileGrid.GetTileSize(width, height, 0, 0, out var firstWidth, out var firstHeight);
                var window = TileGrid.GetTileWindow(width, height, left, top, right, bottom);
                return covers && lastWidth > 0 && lastWidth <= TileGrid.TileSize && lastHeight > 0 && lastHeight <= TileGrid.TileSize
                    && firstWidth == Math.Min(TileGrid.TileSize, width) && firstHeight == Math.Min(TileGrid.TileSize, height)
                    && (((columns - 1) * TileGrid.TileSize) + lastWidth) == width && (((rows - 1) * TileGrid.TileSize) + lastHeight) == height
                    && window.FirstColumn >= 0 && window.LastColumn < columns && window.FirstRow >= 0 && window.LastRow < rows;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(TileGrid.TileSize).IsGreaterThan(0);
    }

    /// <summary>Tells whether the first neighbour listed is the one next in the direction of travel, when that page is in the document.</summary>
    /// <param name="order">The listed neighbours.</param>
    /// <param name="current">The current page.</param>
    /// <param name="backward">Whether the reader moved back.</param>
    /// <returns>Whether the first is right.</returns>
    private static bool FirstIsNearest(int[] order, int current, bool backward)
    {
        if (order.Length == 0)
        {
            return true;
        }

        var preferred = backward ? current - NeighbourPages.Behind : current + 1;
        return order[0] == preferred || Array.IndexOf(order, preferred) < 0;
    }
}
