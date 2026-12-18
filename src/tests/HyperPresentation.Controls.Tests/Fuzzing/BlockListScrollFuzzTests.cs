// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockListScroll"/>: any run of jumps, reveals, anchors, new sources and syncs keeps the list's place in range.</summary>
public sealed class BlockListScrollFuzzTests
{
    /// <summary>The most blocks a list has.</summary>
    private const int MostBlocks = 60;

    /// <summary>The most blocks in a group.</summary>
    private const int MostGroup = 7;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 12;

    /// <summary>The farthest a step's number reaches.</summary>
    private const int Reach = 5_000;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 5;

    /// <summary>The step that jumps to a block.</summary>
    private const int Jump = 0;

    /// <summary>The step that reveals a block.</summary>
    private const int Show = 1;

    /// <summary>The step that anchors at a place.</summary>
    private const int Anchor = 2;

    /// <summary>The step that replaces the source.</summary>
    private const int Replace = 3;

    /// <summary>Gets the steps of a run.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[-Reach, Reach], static (kind, number) => new Step(kind, number));

    /// <summary>Verifies that every step keeps the anchored block inside the list, that a jump clamps to it, and that a new source starts over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepsThePlaceInRange()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[1, MostGroup], Steps.Array[1, MostSteps]).Sample(
            (count, group, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new BlockListFixture(count, group);
                foreach (var step in steps)
                {
                    if (!Holds(fixture, step))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that every member refuses a missing list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingContent_IsRefused()
    {
        await Assert.That(static () => BlockListScroll.SetSource(null!, null)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.ScrollTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.Reveal(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.AnchorAt(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Carries out one step and checks what it promises, then syncs and checks the shown blocks.</summary>
    /// <param name="fixture">The list in its window.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether every promise held.</returns>
    private static bool Holds(BlockListFixture fixture, Step step)
    {
        var content = fixture.Content;
        var held = step.Kind switch
        {
            Jump => Jumps(content, step.Number),
            Show => Reveals(content, step.Number),
            Anchor => Anchors(content, step.Number),
            Replace => Replaces(content, step.Number),
            _ => Syncs(fixture),
        };
        fixture.Settle();
        return held && InRange(content, content.Store.Count) && content.ColumnWidth >= 0 && content.ColumnWidth <= Math.Max(0, fixture.View.Width);
    }

    /// <summary>Tells whether the anchored and shown blocks are blocks of the list.</summary>
    /// <param name="content">The list.</param>
    /// <param name="blocks">The blocks of the list.</param>
    /// <returns>Whether they are.</returns>
    private static bool InRange(BlockListContent content, int blocks) =>
        content.Anchor >= 0 && content.Anchor <= Math.Max(0, blocks - 1) && content.FirstShown >= -1 && content.LastShown < Math.Max(1, blocks);

    /// <summary>Jumps to a block and checks the anchor clamps to it.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block asked for.</param>
    /// <returns>Whether it did.</returns>
    private static bool Jumps(BlockListContent content, int index)
    {
        var count = content.Store.Count;
        BlockListScroll.ScrollTo(content, index);
        return content.Anchor == Math.Clamp(index, 0, Math.Max(0, count - 1)) && PainterRuns.Same(content.AnchorOffset, 0) && content.Programmatic;
    }

    /// <summary>Reveals a block and checks one outside the list changes nothing.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block asked for.</param>
    /// <returns>Whether it did.</returns>
    private static bool Reveals(BlockListContent content, int index)
    {
        var before = content.Anchor;
        BlockListScroll.Reveal(content, index);
        return index >= 0 && index < content.Flow.Count ? content.Anchor >= 0 : content.Anchor == before;
    }

    /// <summary>Anchors at a place and checks the anchor is the block there.</summary>
    /// <param name="content">The list.</param>
    /// <param name="place">The place.</param>
    /// <returns>Whether it did.</returns>
    private static bool Anchors(BlockListContent content, int place)
    {
        BlockListScroll.AnchorAt(content, place);
        var at = content.Anchor;
        return at == Math.Max(0, content.Flow.IndexAt(place)) && PainterRuns.Same(content.AnchorOffset, place - content.Flow.TopOf(at));
    }

    /// <summary>Replaces the source and checks the list starts over.</summary>
    /// <param name="content">The list.</param>
    /// <param name="number">The number the new source is made from.</param>
    /// <returns>Whether it did.</returns>
    private static bool Replaces(BlockListContent content, int number)
    {
        var version = content.Version;
        var size = Math.Abs(number % MostBlocks);
        BlockListScroll.SetSource(content, BlockSamples.Source(size, 1 + Math.Abs(number % MostGroup)));
        return content.Store.Count == size && content.Current == -1 && content.Anchor == 0 && content.Reported == 0 && content.Version > version;
    }

    /// <summary>Syncs the list with its window.</summary>
    /// <param name="fixture">The list in its window.</param>
    /// <returns><see langword="true"/>, as the checks after every step cover it.</returns>
    private static bool Syncs(BlockListFixture fixture)
    {
        BlockListScroll.Sync(fixture.Content, TestLook.For(fixture.Driver.Frame.Shapes), fixture.View);
        return true;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">What it does.</param>
    /// <param name="Number">The number it does it with.</param>
    private sealed record Step(int Kind, int Number);
}
