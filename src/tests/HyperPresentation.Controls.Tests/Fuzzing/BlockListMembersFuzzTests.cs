// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockListContent"/>, <see cref="BlockListInput"/>, <see cref="BlockListTree"/>, the typesetter's step and the typography's bounds.</summary>
public sealed class BlockListMembersFuzzTests
{
    /// <summary>The most blocks in a list.</summary>
    private const int MostBlocks = 40;

    /// <summary>The blocks of a group.</summary>
    private const int Group = 5;

    /// <summary>The most events in a case.</summary>
    private const int MostEvents = 16;

    /// <summary>The farthest a number is drawn.</summary>
    private const int Farthest = 700;

    /// <summary>The tallest line.</summary>
    private const int TallestLine = 200;

    /// <summary>The signals a list ends: the tree's changes and its three own.</summary>
    private const int Signals = 4;

    /// <summary>The highest least value asked of the bounding, within its own ceiling.</summary>
    private const double LowestMost = 500;

    /// <summary>The kinds of input a list is sent: a press, a release, a key down and a key up.</summary>
    private const int Kinds = 4;

    /// <summary>The keys a list is sent.</summary>
    private static readonly Key[] Keys = [Key.Up, Key.Down, Key.PageUp, Key.PageDown, Key.Home, Key.End, Key.Enter, Key.A];

    /// <summary>Gets an event aimed at or around the list.</summary>
    private static Gen<SentRecord> Events { get; } = Gen.Select(
        Gen.Int[0, Kinds - 1],
        Gen.Int[0, Keys.Length - 1],
        Gen.Int[-1, Farthest],
        Gen.Int[-1, Farthest],
        Gen.Int[-1, MostBlocks],
        static (kind, key, x, y, index) => new SentRecord(kind, key, x, y, index));

    /// <summary>Verifies that any events and calls keep the current and chosen blocks in the list, and that a chosen block or a press is reported as such.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Events_AnySequence_KeepTheListsBlocksInRange()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Events.Array[1, MostEvents]).Sample(
            (count, events) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new BlockListFixture(count, Group);
                var content = fixture.Content;
                var chosen = new List<int>();
                using var watch = content.Chosen.SubscribeSafe(chosen.Add);
                foreach (var sent in events)
                {
                    if (!Holds(fixture, sent))
                    {
                        return false;
                    }
                }

                return chosen.TrueForAll(index => index >= 0 && index < count);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a list's tree acts only on blocks of the list, keeps its label, publishes to a watcher, and ends when the list is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TreeAndDispose_AnyIdsAndLabel_ActOnlyOnItsBlocksAndEnd()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[-1, MostBlocks + Group], Gen.Int[-1, 1], Gen.String).Sample(
            (count, id, action, label) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new BlockListFixture(count, Group);
                var content = fixture.Content;
                var tree = content.Tree;
                var ended = 0;
                var told = 0;
                using var changes = tree.Changes.SubscribeSafe(_ => told++, static _ => { }, () => ended++);
                using var current = content.CurrentChanged.SubscribeSafe(static _ => { }, static _ => { }, () => ended++);
                using var first = content.FirstVisibleChanged.SubscribeSafe(static _ => { }, static _ => { }, () => ended++);
                using var chosen = content.Chosen.SubscribeSafe(static _ => { }, static _ => { }, () => ended++);
                tree.Label = label;
                var index = id - BlockListTree.FirstItem;
                var inside = index >= 0 && index < count;
                var acted = tree.DoAction(id, action) == (inside && action == 0);
                var focused = tree.Focus(id) == inside && (!inside || content.Current == index);
                tree.Publish(fixture.View);
                var held = tree == content.Tree && tree.RootId == BlockListTree.Root && tree.Label == label && !tree.SetCaret(id, action)
                    && tree.Get(tree.RootId) is { } && (tree.FocusedId == -1 || tree.FocusedId >= BlockListTree.FirstItem) && tree.HitTest(-Farthest, -Farthest) == -1;
                content.Dispose();
                return acted && focused && held && ended == Signals;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that highlights are kept in order without the ones that mark nothing, and that the list keeps what is set on it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task HighlightsAndSettings_AnyValues_AreKept()
    {
        var checkedCases = 0;
        using var fixture = new BlockListFixture(MostBlocks, Group);
        var content = fixture.Content;
        Gen.Select(
            Gen.Select(Gen.Int[-1, MostBlocks], Gen.Int[-1, Farthest], Gen.Int[-1, Farthest], static (block, start, length) => new TextHighlight(block, start, length)).Array[0, MostEvents],
            FuzzValues.Double,
            FuzzValues.Int).Sample(
            (highlights, number, whole) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                content.SetHighlights(highlights);
                var marking = highlights.Count(static one => one is { Block: >= 0, Start: >= 0, Length: > 0 });
                var sorted = content.Highlights.Length == marking && content.Highlights.Select(static one => one.Block).SequenceEqual(content.Highlights.Select(static one => one.Block).Order());
                content.SetHighlights(null);
                content.Dimming = number;
                content.ColumnX = number;
                content.ScrolledTo = number;
                content.ClickedBlock = whole;
                content.ClickedAt = whole;
                content.Typography = TextTypography.Default.WithSize(number);
                return sorted && content.Highlights.Length == 0 && content.Pane == fixture.Pane && PainterRuns.Same(content.Dimming, number)
                    && PainterRuns.Same(content.ColumnX, number) && PainterRuns.Same(content.ScrolledTo, number) && content.ClickedBlock == whole && content.ClickedAt == whole
                    && content.Typography == TextTypography.Default.WithSize(number) && content.Laid is not null && content.Arrived.TrueForAll(static one => one >= 0)
                    && content.Evicted.TrueForAll(static one => one >= 0);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a line's step is the height times a spacing of at least one, rounded up, and that bounding takes any number into range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task StepAndBounded_AnyNumbers_StayInRange()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, TallestLine], FuzzValues.Double, Gen.Double[-Farthest, LowestMost]).Sample(
            (height, spacing, low) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var typography = TextTypography.Default with { LineSpacing = spacing };
                var step = BlockTypesetter.Step(height, typography);
                var bounded = TextTypography.Bounded(spacing, low, low);
                var most = TextTypography.Bounded(double.PositiveInfinity, 0, 0);
                return step == (int)Math.Ceiling(height * TextTypography.Bounded(spacing, 1, 1)) && step >= height
                    && bounded >= low && bounded <= Math.Max(most, low);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Sends one event and calls the input helpers, and checks what must hold after them.</summary>
    /// <param name="fixture">The list in its window.</param>
    /// <param name="sent">The event.</param>
    /// <returns>Whether it holds.</returns>
    private static bool Holds(BlockListFixture fixture, in SentRecord sent)
    {
        var content = fixture.Content;
        var view = fixture.View;
        var pointer = new PointerInput(sent.X, sent.Y, PointerButtons.Left, KeyModifiers.None);
        var key = new KeyInput(Keys[sent.Key], KeyModifiers.None);
        var handled = sent.Kind switch
        {
            0 => content.PointerDown(pointer, view),
            1 => content.PointerUp(pointer, view),
            1 + 1 => content.KeyDown(key, view),
            _ => ((ICanvasContent)content).KeyUp(key, view),
        };
        var pressed = sent.Kind != 0 || handled == view.Contains(sent.X, sent.Y);
        var released = sent.Kind != 1 || !content.Pressed;
        BlockListInput.Choose(content, sent.Index);
        BlockListInput.Move(content, sent.Index);
        BlockListInput.SetCurrent(content, content.Current);
        var at = BlockListInput.BlockAt(content, view, sent.Y);
        fixture.Settle();
        return pressed && released && InList(content, at) && !((ICanvasContent)content).KeyUp(key, view);
    }

    /// <summary>Tells whether a place names a block or none, and the current block does too.</summary>
    /// <param name="content">The list.</param>
    /// <param name="at">The block found at a place.</param>
    /// <returns>Whether they do.</returns>
    private static bool InList(BlockListContent content, int at)
    {
        var count = content.Store.Count;
        return at >= -1 && at < Math.Max(1, count) && content.Current >= -1 && content.Current < Math.Max(0, count);
    }

    /// <summary>One event a case sends.</summary>
    /// <param name="Kind">Which kind of event.</param>
    /// <param name="Key">Which key.</param>
    /// <param name="X">The pointer's place across.</param>
    /// <param name="Y">The pointer's place down.</param>
    /// <param name="Index">The block the helpers are asked for.</param>
    private readonly record struct SentRecord(int Kind, int Key, int X, int Y, int Index);
}
