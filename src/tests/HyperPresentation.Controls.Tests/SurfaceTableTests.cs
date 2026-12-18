// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the table that keeps tiles by what they show, finds a kept tile without a lock and lets go of the idle ones.</summary>
public sealed class SurfaceTableTests
{
    /// <summary>The bytes each fake tile reports.</summary>
    private const int TileBytes = 8;

    /// <summary>The number that tells odd keys from even ones.</summary>
    private const int Parity = 2;

    /// <summary>The number of tiles a test makes before it clears the table.</summary>
    private const int Cleared = 2;

    /// <summary>The frames a tile may go unasked in the test of the allowance.</summary>
    private const int Allowed = 3;

    /// <summary>The number of keys the threads ask for.</summary>
    private const int Keys = 50;

    /// <summary>The number of threads that ask.</summary>
    private const int Threads = 8;

    /// <summary>The times each thread asks for every key.</summary>
    private const int Rounds = 100;

    /// <summary>The longest a held tile waits to be released.</summary>
    private static readonly TimeSpan HoldLimit = TimeSpan.FromSeconds(10);

    /// <summary>Verifies that a tile asked for twice is made once, and the same tile is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_AskedTwice_MakesOneTile()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();

        var first = table.Get(factory, Key(0), new(1, 1), Draw);
        var again = table.Get(factory, Key(0), new(1, 1), Draw);

        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(factory.Made.Length).IsEqualTo(1);
        await Assert.That(table.Count).IsEqualTo(1);
        await Assert.That(table.Bytes).IsEqualTo(TileBytes);
    }

    /// <summary>Verifies that tiles asked for from many threads are each made once, and every thread gets the same tile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_FromManyThreads_MakesEachTileOnce()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();
        var seen = new IRenderSurface[Threads][];
        var work = new Task[Threads];
        for (var thread = 0; thread < Threads; thread++)
        {
            var slot = thread;
            work[thread] = Task.Run(() => seen[slot] = Ask(table, factory));
        }

        await Task.WhenAll(work);

        await Assert.That(table.Count).IsEqualTo(Keys);
        await Assert.That(factory.Made.Length).IsEqualTo(Keys);
        foreach (var tiles in seen)
        {
            await Assert.That(tiles).IsEquivalentTo(seen[0]);
        }
    }

    /// <summary>Verifies that a thread which waited for the table's lock while another made the same tile is given that tile and makes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_WhileAnotherThreadMakesTheSameTile_GivesThatTileAfterWaiting()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var factory = new FakeSurfaceFactory(
            (_, _) =>
            {
                started.Set();
                _ = release.Wait(HoldLimit);
                return new FakeSurface(TileBytes);
            });
        var table = new SurfaceTable<GlyphKey>();
        var got = new IRenderSurface?[Cleared];
        var maker = new Thread(() => got[0] = table.Get(factory, Key(0), new(1, 1), Draw));
        var waiter = new Thread(() => got[1] = table.Get(factory, Key(0), new(1, 1), Draw));
        maker.Start();
        await Assert.That(await Condition.MetAsync(() => started.IsSet)).IsTrue();
        waiter.Start();

        // The waiter has nothing to block on before the table's lock, so a blocked waiter is one waiting for it.
        await Assert.That(await Condition.MetAsync(() => (waiter.ThreadState & ThreadState.WaitSleepJoin) != 0)).IsTrue();
        release.Set();
        await Assert.That(await Condition.MetAsync(() => !maker.IsAlive && !waiter.IsAlive)).IsTrue();

        await Assert.That(got[1]).IsSameReferenceAs(got[0]);
        await Assert.That(factory.Made.Length).IsEqualTo(1);
        await Assert.That(table.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a tile no frame asked for lately is disposed and forgotten, and a tile the current frame asked for stays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveIdle_LetsGoTilesTheCurrentFrameDidNotAskFor()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();
        var idle = table.Get(factory, Key(0), new(1, 1), Draw);
        var used = table.Get(factory, Key(1), new(1, 1), Draw);
        table.NextFrame();
        _ = table.Get(factory, Key(1), new(1, 1), Draw);

        var removed = table.RemoveIdle(1);

        await Assert.That(removed).IsEqualTo(1);
        await Assert.That(table.Count).IsEqualTo(1);
        await Assert.That(((FakeSurface)idle).IsDisposed).IsTrue();
        await Assert.That(((FakeSurface)used).IsDisposed).IsFalse();
        await Assert.That(table.Get(factory, Key(1), new(1, 1), Draw)).IsSameReferenceAs(used);
    }

    /// <summary>Verifies that a tile may be left idle for as many frames as the caller allows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveIdle_KeepsTilesAskedForWithinTheFrames()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();
        _ = table.Get(factory, Key(0), new(1, 1), Draw);
        table.NextFrame();
        table.NextFrame();

        var early = table.RemoveIdle(Allowed);
        table.NextFrame();
        var later = table.RemoveIdle(Allowed);

        await Assert.That(early).IsEqualTo(0);
        await Assert.That(later).IsEqualTo(1);
        await Assert.That(table.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a count of frames below one is refused.</summary>
    /// <param name="frames">The count.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task RemoveIdle_BelowOneFrame_IsRefused(int frames)
    {
        var table = new SurfaceTable<GlyphKey>();

        await Assert.That(() => table.RemoveIdle(frames)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that tiles whose keys match are disposed and forgotten, and the others stay.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveWhere_LetsGoMatchingTiles()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();
        var odd = table.Get(factory, Key(1), new(1, 1), Draw);
        var even = table.Get(factory, Key(Parity), new(1, 1), Draw);

        var removed = table.RemoveWhere(1U, static (key, remainder) => key.Color % Parity == remainder);

        await Assert.That(removed).IsEqualTo(1);
        await Assert.That(((FakeSurface)odd).IsDisposed).IsTrue();
        await Assert.That(((FakeSurface)even).IsDisposed).IsFalse();
        await Assert.That(table.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a test is needed to let tiles go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveWhere_WithoutATest_IsRefused()
    {
        var table = new SurfaceTable<GlyphKey>();

        await Assert.That(() => table.RemoveWhere(0, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that clearing disposes every tile, and the table can be used again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clear_DisposesEveryTile_AndTheTableIsUsableAfter()
    {
        var factory = Factory();
        var table = new SurfaceTable<GlyphKey>();
        _ = table.Get(factory, Key(0), new(1, 1), Draw);
        _ = table.Get(factory, Key(1), new(1, 1), Draw);

        table.Clear();
        _ = table.Get(factory, Key(0), new(1, 1), Draw);

        await Assert.That(table.Count).IsEqualTo(1);
        await Assert.That(factory.Made.Count(static tile => ((FakeSurface)tile).IsDisposed)).IsEqualTo(Cleared);
        await Assert.That(factory.Made.Length).IsEqualTo(Cleared + 1);
    }

    /// <summary>Makes a surface factory of fake tiles.</summary>
    /// <returns>The factory.</returns>
    private static FakeSurfaceFactory Factory() => new(static (_, _) => new FakeSurface(TileBytes));

    /// <summary>Makes a key from a number.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The key.</returns>
    private static GlyphKey Key(int number) => new(GlyphKind.Dot, 1, 1, (uint)number);

    /// <summary>Draws nothing; the fake tiles hold no pixels.</summary>
    /// <param name="target">The target.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Draw(RenderTarget target, in GlyphKey key) => true;

    /// <summary>Asks for every key, over and over, as the frame thread does.</summary>
    /// <param name="table">The table.</param>
    /// <param name="factory">The factory.</param>
    /// <returns>The tiles of the last round, by key.</returns>
    private static IRenderSurface[] Ask(SurfaceTable<GlyphKey> table, FakeSurfaceFactory factory)
    {
        var tiles = new IRenderSurface[Keys];
        for (var round = 0; round < Rounds; round++)
        {
            for (var key = 0; key < Keys; key++)
            {
                tiles[key] = table.Get(factory, Key(key), new(1, 1), Draw);
            }
        }

        return tiles;
    }
}
