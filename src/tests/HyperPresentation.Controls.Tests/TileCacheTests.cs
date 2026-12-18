// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the tile cache: lookups, replacement, eviction under a budget, and removal by document and page.</summary>
public sealed class TileCacheTests
{
    /// <summary>The bytes of one tile.</summary>
    private const long Tile = 100;

    /// <summary>The bytes of two tiles.</summary>
    private const long TwoTiles = Tile + Tile;

    /// <summary>The third column.</summary>
    private const int ThirdColumn = 2;

    /// <summary>The fourth column.</summary>
    private const int FourthColumn = 3;

    /// <summary>A budget that holds three tiles.</summary>
    private const long ThreeTiles = Tile + TwoTiles;

    /// <summary>A budget that holds four tiles.</summary>
    private const long FourTiles = TwoTiles + TwoTiles;

    /// <summary>The scale key of the test tiles.</summary>
    private const int Scale = 5;

    /// <summary>The first document.</summary>
    private const int Document = 1;

    /// <summary>The second document.</summary>
    private const int OtherDocument = 2;

    /// <summary>A third document.</summary>
    private const int ThirdDocument = 3;

    /// <summary>A sheet.</summary>
    private const int Sheet = 4;

    /// <summary>Another sheet.</summary>
    private const int OtherSheet = 6;

    /// <summary>The tone id of the test tiles.</summary>
    private const int Tone = 9;

    /// <summary>A tile bigger than any budget in the tests.</summary>
    private const long Huge = 10_000;

    /// <summary>The columns of a covered window.</summary>
    private const int LastColumn = 1;

    /// <summary>Verifies that the budget must be above zero, for the constructor and the setter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Budget_MustBePositive()
    {
        using var cache = new TileCache(ThreeTiles);

        await Assert.That(static () => new TileCache(AtRunTime.Value(0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => cache.BudgetBytes = AtRunTime.Value(0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(cache.BudgetBytes).IsEqualTo(ThreeTiles);
    }

    /// <summary>Verifies that a lookup finds a cached tile and misses one that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetAndContains_FindCachedTiles()
    {
        using var cache = new TileCache(ThreeTiles);
        var surface = new FakeSurface(Tile);
        var key = Key(Document, Sheet, 0, 0);
        cache.Add(key, surface);

        var hit = cache.TryGet(key, out var found);
        var miss = cache.TryGet(Key(Document, Sheet, 1, 0), out var none);

        await Assert.That(hit).IsTrue();
        await Assert.That(found).IsSameReferenceAs(surface);
        await Assert.That(miss).IsFalse();
        await Assert.That(none).IsNull();
        await Assert.That(cache.Contains(key)).IsTrue();
        await Assert.That(cache.Contains(Key(Document, Sheet, 1, 0))).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(1);
        await Assert.That(cache.CurrentBytes).IsEqualTo(Tile);
    }

    /// <summary>Verifies that adding without a surface is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_RefusesNoSurface()
    {
        using var cache = new TileCache(ThreeTiles);

        await Assert.That(() => cache.Add(Key(Document, Sheet, 0, 0), null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a window is covered only when every tile in it is cached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Covers_NeedsEveryTileOfTheWindow()
    {
        using var cache = new TileCache(FourTiles * FourTiles);
        var window = new TileWindow(0, LastColumn, 0, LastColumn);
        cache.Add(Key(Document, Sheet, 0, 0), new FakeSurface(Tile));
        cache.Add(Key(Document, Sheet, LastColumn, 0), new FakeSurface(Tile));
        cache.Add(Key(Document, Sheet, 0, LastColumn), new FakeSurface(Tile));
        var partial = cache.Covers(Key(Document, Sheet, 0, 0), window);
        cache.Add(Key(Document, Sheet, LastColumn, LastColumn), new FakeSurface(Tile));

        await Assert.That(partial).IsFalse();
        await Assert.That(cache.Covers(Key(Document, Sheet, 0, 0), window)).IsTrue();
    }

    /// <summary>Verifies that adding a tile under a key in use replaces the old surface and disposes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_ReplacesAndDisposesTheOldTile()
    {
        using var cache = new TileCache(ThreeTiles);
        var old = new FakeSurface(Tile);
        var key = Key(Document, Sheet, 0, 0);
        cache.Add(key, old);

        cache.Add(key, new FakeSurface(Tile));

        await Assert.That(old.IsDisposed).IsTrue();
        await Assert.That(cache.Count).IsEqualTo(1);
        await Assert.That(cache.CurrentBytes).IsEqualTo(Tile);
    }

    /// <summary>Verifies that the least recently used tile goes first when the budget is passed, and a tile looked up is given a second chance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_EvictsLeastRecentlyUsedAndSparesReferencedTiles()
    {
        using var cache = new TileCache(ThreeTiles);
        var first = new FakeSurface(Tile);
        var second = new FakeSurface(Tile);
        var third = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), first);
        cache.Add(Key(Document, Sheet, 1, 0), second);
        cache.Add(Key(Document, Sheet, ThirdColumn, 0), third);
        _ = cache.TryGet(Key(Document, Sheet, 0, 0), out _);

        cache.Add(Key(Document, Sheet, FourthColumn, 0), new FakeSurface(Tile));

        await Assert.That(first.IsDisposed).IsFalse();
        await Assert.That(second.IsDisposed).IsTrue();
        await Assert.That(third.IsDisposed).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(ThirdColumn + 1);
        await Assert.That(cache.CurrentBytes).IsEqualTo(ThreeTiles);
    }

    /// <summary>Verifies that a tile bigger than the whole budget evicts itself rather than looping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_EvictsATileBiggerThanTheBudget()
    {
        using var cache = new TileCache(ThreeTiles);
        var huge = new FakeSurface(Huge);

        cache.Add(Key(Document, Sheet, 0, 0), huge);

        await Assert.That(huge.IsDisposed).IsTrue();
        await Assert.That(cache.Count).IsEqualTo(0);
        await Assert.That(cache.CurrentBytes).IsEqualTo(0);
    }

    /// <summary>Verifies that previews are kept apart: they count in the bytes, are trimmed beyond half the budget first, and go last of all.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Previews_AreTrimmedToTheirShareThenLast()
    {
        using var cache = new TileCache(FourTiles);
        var tile = new FakeSurface(Tile);
        var firstPreview = new FakeSurface(Tile);
        var secondPreview = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), tile);
        cache.Add(TileKey.Preview(Document, Sheet, Tone), firstPreview);
        cache.Add(TileKey.Preview(Document, OtherSheet, Tone), secondPreview);
        var held = cache.PreviewBytes;

        var third = new FakeSurface(Tile);
        cache.Add(TileKey.Preview(Document, Sheet + OtherSheet, Tone), third);

        await Assert.That(held).IsEqualTo(TwoTiles);
        await Assert.That(firstPreview.IsDisposed).IsTrue();
        await Assert.That(secondPreview.IsDisposed).IsFalse();
        await Assert.That(third.IsDisposed).IsFalse();
        await Assert.That(tile.IsDisposed).IsFalse();
        await Assert.That(cache.PreviewBytes).IsEqualTo(TwoTiles);
    }

    /// <summary>Verifies that when the byte counts disagree with the tiles held, eviction takes a preview when no plain tile is left and stops when nothing is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_TakesAPreviewWhenNoTileIsLeftAndStopsWhenNothingIs()
    {
        using var cache = new TileCache(ThreeTiles);

        // The surface reports a huge size when counted into the total and a small one into the previews.
        var preview = new FakeSurface(Huge, Tile);

        cache.Add(TileKey.Preview(Document, Sheet, Tone), preview);

        await Assert.That(preview.IsDisposed).IsTrue();
        await Assert.That(cache.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that lowering the budget trims at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Budget_LoweredTrimsAtOnce()
    {
        using var cache = new TileCache(FourTiles);
        cache.Add(Key(Document, Sheet, 0, 0), new FakeSurface(Tile));
        cache.Add(Key(Document, Sheet, 1, 0), new FakeSurface(Tile));
        cache.Add(Key(Document, Sheet, ThirdColumn, 0), new FakeSurface(Tile));

        cache.BudgetBytes = Tile;

        await Assert.That(cache.Count).IsEqualTo(1);
        await Assert.That(cache.CurrentBytes).IsEqualTo(Tile);
    }

    /// <summary>Verifies that removing a document drops its tiles and previews and keeps the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveDocument_DropsOnlyThatDocument()
    {
        using var cache = new TileCache(FourTiles * FourTiles);
        var mine = new FakeSurface(Tile);
        var myPreview = new FakeSurface(Tile);
        var other = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), mine);
        cache.Add(TileKey.Preview(Document, Sheet, Tone), myPreview);
        cache.Add(Key(OtherDocument, Sheet, 0, 0), other);

        cache.RemoveDocument(Document);

        await Assert.That(mine.IsDisposed).IsTrue();
        await Assert.That(myPreview.IsDisposed).IsTrue();
        await Assert.That(other.IsDisposed).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that removing a page drops it under either document id, and only that page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovePage_DropsThePageUnderEitherDocument()
    {
        using var cache = new TileCache(FourTiles * FourTiles);
        var first = new FakeSurface(Tile);
        var second = new FakeSurface(Tile);
        var elsewhere = new FakeSurface(Tile);
        var third = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), first);
        cache.Add(Key(OtherDocument, Sheet, 0, 0), second);
        cache.Add(Key(Document, OtherSheet, 0, 0), elsewhere);
        cache.Add(Key(ThirdDocument, Sheet, 0, 0), third);

        cache.RemovePage(Document, OtherDocument, Sheet);
        cache.RemovePage(ThirdDocument, Sheet);

        await Assert.That(first.IsDisposed).IsTrue();
        await Assert.That(second.IsDisposed).IsTrue();
        await Assert.That(third.IsDisposed).IsTrue();
        await Assert.That(elsewhere.IsDisposed).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that clearing and disposing remove every tile and preview.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClearAndDispose_RemoveEverything()
    {
        var cache = new TileCache(FourTiles * FourTiles);
        var tile = new FakeSurface(Tile);
        var preview = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), tile);
        cache.Add(TileKey.Preview(Document, Sheet, Tone), preview);
        cache.Clear();
        var cleared = cache.Count;
        var later = new FakeSurface(Tile);
        cache.Add(Key(Document, Sheet, 0, 0), later);

        cache.Dispose();

        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(tile.IsDisposed).IsTrue();
        await Assert.That(preview.IsDisposed).IsTrue();
        await Assert.That(later.IsDisposed).IsTrue();
        await Assert.That(cache.CurrentBytes).IsEqualTo(0);
        await Assert.That(cache.PreviewBytes).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that the newest tile is offered for eviction only while it is still listed: not when there is no newest tile, as
    /// when the budget shrinks, and not once it was evicted already.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StillListed_OffersOnlyAListedTile()
    {
        var list = new LinkedList<int>();
        var listed = list.AddFirst(Sheet);
        var evicted = list.AddFirst(Document);
        list.Remove(evicted);

        using (Assert.Multiple())
        {
            await Assert.That(TileCache.StillListed<int>(null)).IsNull();
            await Assert.That(TileCache.StillListed(evicted)).IsNull();
            await Assert.That(TileCache.StillListed(listed)).IsSameReferenceAs(listed);
        }
    }

    /// <summary>Makes a tile key.</summary>
    /// <param name="document">The document.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="column">The column.</param>
    /// <param name="row">The row.</param>
    /// <returns>The key.</returns>
    private static TileKey Key(int document, int sheet, int column, int row) =>
        new(document, sheet, Scale, Tone, (short)column, (short)row);
}
