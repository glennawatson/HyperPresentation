// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list loads each group once, cancels groups that scroll out of reach, lets go of old ones and drops groups of a replaced source.</summary>
public sealed class BlockStoreTests
{
    /// <summary>The blocks of a source of several groups of two.</summary>
    private const int Blocks = 20;

    /// <summary>The blocks of a group.</summary>
    private const int Group = 2;

    /// <summary>A block far from the first.</summary>
    private const int Far = 16;

    /// <summary>The most groups the store keeps before it lets go of the furthest; the group that arrives after that may take it one over.</summary>
    private const int MostGroups = 8;

    /// <summary>The blocks a source of many groups holds.</summary>
    private const int Many = 100;

    /// <summary>The block the walk down a source of many ends on.</summary>
    private const int WalkEnd = Many / 2;

    /// <summary>The groups asked for around a screen of one block in the first group.</summary>
    private static readonly int[] NearGroups = [0, 1, 2];

    /// <summary>Checks the groups from the screen and a margin beyond are asked for once each, and the ones loaded give their blocks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Want_AsksForTheNearGroupsOnce()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        var wakes = 0;
        using var store = new BlockStore(() => Interlocked.Increment(ref wakes));
        store.Reset(source);
        var arrived = new List<int>();
        var evicted = new List<int>();

        store.Want(Group, Group + 1, evicted);
        store.Want(Group, Group + 1, evicted);
        var asked = source.Requested;
        _ = source.Open(1);
        var woke = await Condition.MetAsync(() => Volatile.Read(ref wakes) > 0);
        store.Drain(arrived, new RecordingLogger());

        await Assert.That(store.Count).IsEqualTo(Blocks);
        await Assert.That(store.GroupSize).IsEqualTo(Group);
        await Assert.That(asked).IsEquivalentTo(NearGroups);
        await Assert.That(woke).IsTrue();
        await Assert.That(arrived.Count).IsEqualTo(1);
        await Assert.That(arrived[0]).IsEqualTo(1);
        await Assert.That(store.Get(Group)!.Text).IsEqualTo(BlockSamples.Blocks(Blocks)[Group].Text);
        await Assert.That(store.Get(0)).IsNull();
        await Assert.That(store.Get(-1)).IsNull();
        await Assert.That(store.Get(Blocks)).IsNull();
        await Assert.That(store.Loading).IsEqualTo(1 + 1);
        await Assert.That(store.Loaded.Count).IsEqualTo(1);
    }

    /// <summary>Checks a group that scrolls out of reach before it arrives is cancelled, and a cancelled group never arrives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Want_CancelsGroupsOutOfReach()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        using var store = new BlockStore(static () => { });
        store.Reset(source);
        var arrived = new List<int>();
        var evicted = new List<int>();

        store.Want(0, 0, evicted);
        store.Want(Far, Far, evicted);
        var cancelled = await Condition.MetAsync(() => source.Cancelled.Length >= 1 + 1);
        _ = source.Open(0);
        store.Drain(arrived, new RecordingLogger());

        await Assert.That(cancelled).IsTrue();
        await Assert.That(source.Cancelled).Contains(0);
        await Assert.That(arrived).IsEmpty();
        await Assert.That(store.Get(0)).IsNull();
    }

    /// <summary>Checks the store keeps only a few groups, letting go of the ones furthest from the screen and saying which.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Want_LetsGoOfTheFurthestGroups()
    {
        using var store = new BlockStore(static () => { });
        store.Reset(BlockSamples.Source(Many, 1));
        var arrived = new List<int>();
        var evicted = new List<int>();
        var logger = new RecordingLogger();

        for (var block = 0; block < WalkEnd; block++)
        {
            store.Want(block, block, evicted);
            store.Drain(arrived, logger);
        }

        await Assert.That(store.Loaded.Count).IsLessThanOrEqualTo(MostGroups + 1);
        await Assert.That(evicted).IsNotEmpty();
        await Assert.That(evicted).DoesNotContain(WalkEnd - 1);
        await Assert.That(store.Get(WalkEnd - 1)).IsNotNull();
        await Assert.That(store.Get(0)).IsNull();
    }

    /// <summary>Checks a group that fails is reported, left out, and not asked for again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_ReportsAFailedGroupAndAsksNoMore()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        var wakes = 0;
        using var store = new BlockStore(() => Interlocked.Increment(ref wakes));
        store.Reset(source);
        var arrived = new List<int>();
        var evicted = new List<int>();
        var logger = new RecordingLogger();
        store.Want(0, 0, evicted);

        _ = source.Fail(0);
        _ = await Condition.MetAsync(() => Volatile.Read(ref wakes) > 0);
        store.Drain(arrived, logger);
        store.Want(0, 0, evicted);

        await Assert.That(arrived).IsEmpty();
        await Assert.That(logger.Entries.Length).IsEqualTo(1);
        await Assert.That(logger.Entries[0].Exception).IsNotNull();
        await Assert.That(source.Requested.Count(static group => group == 0)).IsEqualTo(1);
        await Assert.That(store.Get(0)).IsNull();
    }

    /// <summary>Checks a group asked of a source that was replaced is dropped when it arrives, and the new source starts clean.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reset_DropsWhatTheOldSourceGives()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        using var store = new BlockStore(static () => { });
        store.Reset(source);
        var arrived = new List<int>();
        var evicted = new List<int>();
        store.Want(0, 0, evicted);

        store.Reset(null);
        _ = source.Open(0);
        store.Drain(arrived, new RecordingLogger());
        store.Want(0, 0, evicted);

        await Assert.That(arrived).IsEmpty();
        await Assert.That(store.Count).IsEqualTo(0);
        await Assert.That(store.GroupSize).IsEqualTo(1);
        await Assert.That(store.Loading).IsEqualTo(0);
        await Assert.That(store.Get(0)).IsNull();
    }

    /// <summary>Checks a group that arrives after its source was replaced is told apart from the new source's groups.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_IgnoresAGroupOfAnEarlierSource()
    {
        var first = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        var second = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        var wakes = 0;
        using var store = new BlockStore(() => Interlocked.Increment(ref wakes));
        var arrived = new List<int>();
        var evicted = new List<int>();
        store.Reset(first);
        store.Want(0, 0, evicted);
        _ = first.Open(0);
        _ = await Condition.MetAsync(() => Volatile.Read(ref wakes) > 0);

        store.Reset(second);
        store.Drain(arrived, new RecordingLogger());

        await Assert.That(arrived).IsEmpty();
        await Assert.That(store.Get(0)).IsNull();
    }

    /// <summary>Checks a group that arrives late, from a source that ignores its cancel, is dropped whether its source was replaced or the group went out of reach.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_DropsALateGroupOfASourceThatIgnoresCancel()
    {
        var first = new GateBlockSource(BlockSamples.Blocks(Blocks), Group) { Obeys = false };
        var wakes = 0;
        using var store = new BlockStore(() => Interlocked.Increment(ref wakes));
        var arrived = new List<int>();
        var evicted = new List<int>();
        store.Reset(first);
        store.Want(0, 0, evicted);
        store.Want(Far, Far, evicted);

        _ = first.Open(0);
        var late = await Condition.MetAsync(() => Volatile.Read(ref wakes) > 0);
        store.Drain(arrived, new RecordingLogger());
        store.Reset(BlockSamples.Source(Blocks, Group));
        foreach (var group in first.Requested)
        {
            _ = first.Open(group);
        }

        _ = await Condition.MetAsync(() => Volatile.Read(ref wakes) > 1);
        store.Drain(arrived, new RecordingLogger());

        await Assert.That(late).IsTrue();
        await Assert.That(arrived).IsEmpty();
        await Assert.That(store.Loaded.Count).IsEqualTo(0);
    }

    /// <summary>Checks the last group of blocks that do not fill it gives nothing past its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_ReturnsNothingPastAShortGroup()
    {
        using var store = new BlockStore(static () => { });
        store.Reset(BlockSamples.Source(1 + 1 + 1, Group));
        var arrived = new List<int>();
        store.Want(0, 0, []);
        store.Drain(arrived, new RecordingLogger());

        await Assert.That(store.Get(1 + 1)).IsNotNull();
        await Assert.That(store.Get(1 + 1 + 1)).IsNull();
    }

    /// <summary>Checks a window of more groups than the store keeps lets go of none that are inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Want_KeepsEveryGroupInsideAWideWindow()
    {
        using var store = new BlockStore(static () => { });
        store.Reset(BlockSamples.Source(Many, 1));
        var arrived = new List<int>();
        var evicted = new List<int>();

        store.Want(0, WalkEnd, evicted);
        store.Drain(arrived, new RecordingLogger());
        store.Want(0, WalkEnd, evicted);

        await Assert.That(evicted).IsEmpty();
        await Assert.That(store.Loaded.Count).IsGreaterThan(MostGroups);
    }

    /// <summary>Checks a failure that no code can recover from is not turned into an arrival.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_LetsAFatalErrorEscape()
    {
        var source = new FatalBlockSource();
        var wakes = 0;
        using var store = new BlockStore(() => Interlocked.Increment(ref wakes));
        var arrived = new List<int>();
        store.Reset(source);

        store.Want(0, 0, []);
        store.Drain(arrived, new RecordingLogger());
        var woke = await Condition.HeldWithinAsync(() => Volatile.Read(ref wakes) > 0, 1 + 1 + 1);

        await Assert.That(woke).IsFalse();
        await Assert.That(arrived).IsEmpty();
    }

    /// <summary>Checks a store with no source or no blocks asks for nothing, and disposing it cancels what is loading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Want_NeedsBlocksAndDisposeCancels()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Blocks), Group);
        var evicted = new List<int>();
        var store = new BlockStore(static () => { });
        store.Want(0, 0, evicted);
        store.Reset(BlockSamples.Source(0, Group));
        store.Want(0, 0, evicted);
        store.Reset(source);
        store.Want(0, 0, evicted);

        store.Dispose();
        var cancelled = await Condition.MetAsync(() => source.Cancelled.Length >= 1 + 1);

        await Assert.That(cancelled).IsTrue();
        await Assert.That(store.Loading).IsEqualTo(0);
    }
}
