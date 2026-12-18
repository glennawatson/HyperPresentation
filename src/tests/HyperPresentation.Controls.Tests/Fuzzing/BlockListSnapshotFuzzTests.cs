// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockListSnapshot"/>: <c>Empty</c>, <c>Build</c>, <c>Get</c> and <c>HitTest</c> over lists scrolled anywhere.</summary>
public sealed class BlockListSnapshotFuzzTests
{
    /// <summary>The most blocks a list has.</summary>
    private const int MostBlocks = 50;

    /// <summary>The most blocks in a group.</summary>
    private const int MostGroup = 6;

    /// <summary>The longest label.</summary>
    private const int LongestLabel = 8;

    /// <summary>The farthest a point or block number reaches.</summary>
    private const int Reach = 1_000;

    /// <summary>Verifies that a snapshot lists the shown blocks once each in order, finds each by its id, and hits only inside the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Build_AnyScrolledList_ListsTheShownBlocksAndHitsInside()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[1, MostGroup], Gen.Int[-Reach, Reach], Gen.Int[-Reach, Reach], Gen.String[0, LongestLabel], Gen.Int[-Reach, Reach]).Sample(
            (count, group, scrollTo, current, label, point) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new BlockListFixture(count, group);
                fixture.List.ScrollToItem(scrollTo);
                fixture.List.Current = current;
                fixture.Settle();
                var key = new BlockListKey(0, 0, current, 0, 0, 0, 0);
                var snapshot = BlockListSnapshot.Build(fixture.Content, fixture.View, label, key);
                return Sound(snapshot, fixture.Content, label, key, point);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the empty snapshot holds only its list, and answers no point or other id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Empty_AnyPointOrId_AnswersOnlyTheList()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, FuzzValues.Int).Sample(
            (x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var empty = BlockListSnapshot.Empty;
                return empty.Items.Length == 0 && empty.HitTest(x, y) == -1 && (empty.Get(x) is null || x == BlockListTree.Root) && empty.Get(BlockListTree.Root) == empty.List;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether a snapshot keeps its promises.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="content">The list it was made from.</param>
    /// <param name="label">The list's label.</param>
    /// <param name="key">The key it was made under.</param>
    /// <param name="point">A number to make a point and an id of.</param>
    /// <returns>Whether every promise held.</returns>
    private static bool Sound(BlockListSnapshot snapshot, BlockListContent content, string label, in BlockListKey key, int point)
    {
        var loaded = LoadedIds(content);
        int[] ids = [.. snapshot.Items.Select(static item => item.Id)];
        var focused = ids.Contains(BlockListTree.FirstItem + content.Current) ? BlockListTree.FirstItem + content.Current : -1;
        var hit = snapshot.HitTest(point, point);
        return snapshot.Key == key && snapshot.List.Id == BlockListTree.Root && snapshot.List.Name == label && ids.SequenceEqual(loaded)
            && snapshot.List.Children.SequenceEqual(ids) && snapshot.FocusedId == focused && Finds(snapshot)
            && (hit == -1 || snapshot.Get(hit) is not null);
    }

    /// <summary>Tells whether a snapshot finds every node it holds by the node's id.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>Whether it does.</returns>
    private static bool Finds(BlockListSnapshot snapshot) =>
        Array.TrueForAll(snapshot.Items, item => snapshot.Get(item.Id) == item) && snapshot.Get(BlockListTree.Root) == snapshot.List;

    /// <summary>Gives the ids of the shown blocks that have loaded, in order.</summary>
    /// <param name="content">The list.</param>
    /// <returns>The ids.</returns>
    private static int[] LoadedIds(BlockListContent content)
    {
        var first = Math.Max(0, content.FirstShown);
        return
        [
            .. Enumerable.Range(first, Math.Max(0, content.LastShown - first + 1))
                .Where(index => content.Store.Get(index) is not null)
                .Select(static index => BlockListTree.FirstItem + index),
        ];
    }
}
