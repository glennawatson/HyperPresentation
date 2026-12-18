// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockStore"/>, <see cref="BlockArrival"/>, <see cref="BlockPlace"/>, <see cref="BlockSetting"/>, <see cref="BlockListKey"/> and <see cref="WrapRun"/>.</summary>
public sealed class BlockStoreFuzzTests
{
    /// <summary>The most blocks a source holds in a case.</summary>
    private const int MostBlocks = 60;

    /// <summary>The largest group a source gives in a case.</summary>
    private const int MostGroupSize = 9;

    /// <summary>How far past the text a span is drawn.</summary>
    private const int Overshoot = 2;

    /// <summary>The farthest block a reach is drawn near.</summary>
    private const int FarthestBlock = 90;

    /// <summary>The most reaches a case asks for.</summary>
    private const int MostReaches = 8;

    /// <summary>The lines of text a wrap run is cut from.</summary>
    private const int MostText = 30;

    /// <summary>Gets a block index to ask for, near the blocks or any whole number.</summary>
    private static Gen<int> Indices { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-3, FarthestBlock]),
        (FuzzCounts.Rare, FuzzValues.Int));

    /// <summary>Gets a reach of two indices, in either order.</summary>
    private static Gen<Reach> Reaches { get; } = Gen.Select(Indices, Indices, static (first, last) => new Reach(first, last));

    /// <summary>Verifies that a store of a source that answers at once loads exactly the groups asked for, gives their blocks and nothing else, and never lists an evicted group as loaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Want_AnyReaches_LoadsTheGroupsOfTheSourceAndLetsGoOfTheFurthest()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[-1, MostGroupSize], Reaches.List[1, MostReaches]).Sample(
            (count, groupSize, reaches) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var blocks = BlockSamples.Blocks(count);
                var size = Math.Max(1, groupSize);
                using var store = new BlockStore(static () => { });
                store.Reset(new ListBlockSource(blocks, groupSize));
                var logger = new RecordingLogger();
                foreach (var reach in reaches)
                {
                    var evicted = new List<int>();
                    var arrived = new List<int>();
                    store.Want(reach.First, reach.Last, evicted);
                    store.Drain(arrived, logger);
                    if (!Consistent(store, blocks, size, evicted, arrived))
                    {
                        return false;
                    }
                }

                return store.Count == count && store.GroupSize == size && store.Loading == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a store with no source, or after it is reset or disposed, has nothing, loads nothing and answers no block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Reset_AnySourceOrNone_ForgetsEveryGroup()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[-1, MostGroupSize], Reaches).Sample(
            (count, groupSize, reach) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var store = new BlockStore(static () => { });
                store.Reset(new ListBlockSource(BlockSamples.Blocks(count), groupSize));
                var evicted = new List<int>();
                var arrived = new List<int>();
                store.Want(reach.First, reach.Last, evicted);
                store.Drain(arrived, new RecordingLogger());

                store.Reset(null);
                store.Want(reach.First, reach.Last, evicted);
                store.Drain(arrived, new RecordingLogger());
                var emptied = store.Count == 0 && store.GroupSize == 1 && store.Loaded.Count == 0 && store.Loading == 0 && store.Get(reach.First) is null;

                store.Reset(new ListBlockSource(BlockSamples.Blocks(count), groupSize));
                store.Dispose();
                return emptied && store.Count == 0 && store.GroupSize == 1 && store.Loaded.Count == 0 && store.Get(0) is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a group that fails to load is logged once, never loaded, and is not asked for again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Want_AGroupThatFails_IsLoggedOnceAndNeverAskedForAgain()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostBlocks], Gen.Int[1, MostGroupSize], Reaches.List[1, MostReaches]).Sample(
            (count, groupSize, reaches) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var source = new FailingBlockSource(count, groupSize);
                using var store = new BlockStore(static () => { });
                store.Reset(source);
                var logger = new RecordingLogger();
                foreach (var reach in reaches)
                {
                    store.Want(reach.First, reach.Last, []);
                    store.Drain([], logger);
                }

                return store.Loaded.Count == 0 && store.Loading == 0 && source.Asked.Count == source.Asked.Distinct().Count();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a wrap run keeps what it was given and records each line it is told to emit, refusing a span that is not inside the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Emit_AnySpan_RecordsTheLineOrRefusesASpanOutsideTheText()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var checkedCases = 0;
        Gen.Select(Gen.String[0, MostText], Gen.Int[-Overshoot, MostText + Overshoot], Gen.Int[-Overshoot, MostText + Overshoot], FuzzValues.Double, FuzzValues.Double).Sample(
            (text, start, end, width, gap) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var run = new WrapRun(look, text, default, width, gap);
                var inside = start >= 0 && end >= start && end <= text.Length;
                try
                {
                    run.Emit(start, end);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !inside && run.Lines.Count == 0 && run.Starts.Count == 0;
                }

                return inside && run.Lines.Count == 1 && run.Starts.Count == 1 && run.Lines[0] == text[start..end] && run.Starts[0] == start
                    && run.Look == look && run.Text == text && Same(run.Width, width) && Same(run.Gap, gap) && run.Style == default;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the block records read back what they were given, compare by value, and differ when a part differs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BlockRecords_AnyValues_ReadBackAndCompareByValue()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Double, FuzzValues.Double).Sample(
            (first, last, current, scrolled, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new BlockListKey(first, last, current, first, scrolled, width, scrolled);
                var place = new BlockPlace(default, first, scrolled);
                var setting = new BlockSetting(TextTypography.Default, width, current);
                var failure = new InvalidOperationException();
                var arrival = new BlockArrival(first, last, [], failure);
                return key.First == first && key.Last == last && key.Current == current && key.Version == first
                    && Same(key.Scrolled, scrolled) && Same(key.Width, width) && Same(key.Height, scrolled)
                    && key == new BlockListKey(first, last, current, first, scrolled, width, scrolled)
                    && key != key with { Current = unchecked(current + 1) }
                    && place.Step == first && Same(place.Top, scrolled) && place == new BlockPlace(default, first, scrolled) && place != place with { Step = unchecked(first + 1) }
                    && Same(setting.Width, width) && setting.TextSize == current && setting.Typography == TextTypography.Default
                    && setting != setting with { TextSize = unchecked(current + 1) }
                    && arrival.Group == first && arrival.Generation == last && arrival.Blocks.Length == 0 && arrival.Failure == failure
                    && arrival != arrival with { Group = unchecked(first + 1) };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether two numbers are the same, a not-a-number matching another.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns>Whether the numbers have the same bits.</returns>
    private static bool Same(double first, double second) => BitConverter.DoubleToInt64Bits(first) == BitConverter.DoubleToInt64Bits(second);

    /// <summary>Checks a store of a source of blocks answers what the source holds, lists no evicted group as loaded, and lists only loaded groups as arrived.</summary>
    /// <param name="store">The store.</param>
    /// <param name="blocks">The blocks of the source.</param>
    /// <param name="size">The blocks in a group.</param>
    /// <param name="evicted">The groups the last ask let go of.</param>
    /// <param name="arrived">The groups the last drain took in.</param>
    /// <returns>Whether the store is consistent with the source.</returns>
    private static bool Consistent(BlockStore store, TextBlock[] blocks, int size, List<int> evicted, List<int> arrived)
    {
        var groups = blocks.Length == 0 ? 0 : ((blocks.Length - 1) / size) + 1;
        foreach (var group in store.Loaded.Keys)
        {
            if (group < 0 || group >= groups || evicted.Contains(group))
            {
                return false;
            }

            for (var at = 0; at < store.Loaded[group].Length; at++)
            {
                if (store.Get((group * size) + at) != blocks[(group * size) + at])
                {
                    return false;
                }
            }
        }

        return arrived.TrueForAll(store.Loaded.ContainsKey) && store.Get(-1) is null && store.Get(blocks.Length) is null;
    }

    /// <summary>A source whose every group fails to load, and which notes each group it is asked for.</summary>
    /// <param name="count">The blocks it claims to hold.</param>
    /// <param name="groupSize">The blocks it claims in a group.</param>
    private sealed class FailingBlockSource(int count, int groupSize) : IBlockSource
    {
        /// <summary>Gets the groups asked for, in order.</summary>
        public List<int> Asked { get; } = [];

        /// <inheritdoc/>
        public int Count => count;

        /// <inheritdoc/>
        public int GroupSize => groupSize;

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken)
        {
            Asked.Add(group);
            return ValueTask.FromException<IReadOnlyList<TextBlock>>(new InvalidOperationException("The group cannot be read."));
        }
    }

    /// <summary>A reach of blocks to ask a store for.</summary>
    /// <param name="First">The first block.</param>
    /// <param name="Last">The last block.</param>
    private sealed record Reach(int First, int Last);
}
