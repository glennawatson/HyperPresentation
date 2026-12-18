// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the slots a pager shows for any page and page count, including pages outside the count and extreme counts.</summary>
public sealed class PagerSlotsFuzzTests
{
    /// <summary>The slot value of the previous arrow.</summary>
    private const int Previous = -1;

    /// <summary>The slot value of the next arrow.</summary>
    private const int Next = -2;

    /// <summary>The slot value of a gap.</summary>
    private const int Gap = 0;

    /// <summary>The most slots a pager shows.</summary>
    private const int Most = 9;

    /// <summary>The slots the two arrows take.</summary>
    private const int Arrows = 2;

    /// <summary>The most pages that show without a gap.</summary>
    private const int AllFit = 7;

    /// <summary>Gets a page number, ordinary or extreme, including pages before the first and after the last.</summary>
    private static Gen<int> Pages { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-3, 40]),
        (FuzzCounts.Rare, Gen.OneOf(int.MinValue, int.MaxValue, int.MaxValue - 1, 0, 1, -1)));

    /// <summary>Verifies that the slots always start with the previous arrow, end with the next arrow, and fit in nine.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPageAndCount_StartWithPreviousAndEndWithNext()
    {
        var checkedCases = 0;
        Gen.Select(Pages, Pages).Sample(
            (page, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Span<int> slots = stackalloc int[Most];
                var written = PagerSlots.Fill(page, count, slots);
                return written is >= Arrows and <= Most && slots[0] == Previous && slots[written - 1] == Next;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the page numbers rise, stay inside the count, keep the first, last and current page, and never show two gaps together.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPageAndCount_ShowRisingPagesAroundTheCurrentOne()
    {
        var checkedCases = 0;
        Gen.Select(Pages, Pages).Sample(
            (page, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Span<int> slots = stackalloc int[Most];
                var written = PagerSlots.Fill(page, count, slots);
                return ShowsRisingPages(slots[1..(written - 1)], Math.Max(count, 0), Math.Clamp(page, 1, Math.Max(count, 1)));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a count that fits shows every page and no gap, and a count of nothing shows only the arrows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ACountThatFits_ShowsEveryPage()
    {
        var checkedCases = 0;
        Gen.Select(Pages, Gen.Int[int.MinValue, AllFit]).Sample(
            (page, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Span<int> slots = stackalloc int[Most];
                var written = PagerSlots.Fill(page, count, slots);
                var pages = Math.Max(count, 0);
                if (written != pages + Arrows)
                {
                    return false;
                }

                for (var index = 0; index < pages; index++)
                {
                    if (slots[index + 1] != index + 1)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that slots too short for nine are refused rather than written past.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SlotsTooShort_AreRefused()
    {
        var refused = 0;
        Gen.Select(Pages, Pages, Gen.Int[0, Most - 1]).Sample(
            (page, count, length) =>
            {
                try
                {
                    _ = PagerSlots.Fill(page, count, new int[length]);
                    return false;
                }
                catch (ArgumentOutOfRangeException)
                {
                    _ = Interlocked.Increment(ref refused);
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(refused).IsGreaterThan(0);
    }

    /// <summary>Checks the page slots between the arrows.</summary>
    /// <param name="pages">The slots between the arrows.</param>
    /// <param name="count">The number of pages.</param>
    /// <param name="current">The current page, kept inside the count.</param>
    /// <returns><see langword="true"/> when they are right.</returns>
    private static bool ShowsRisingPages(ReadOnlySpan<int> pages, int count, int current)
    {
        if (count == 0)
        {
            return pages.IsEmpty;
        }

        // A gap stands for pages left out, so it never comes first, last or twice in a row.
        var ends = pages[0] == 1 && pages[^1] == count && pages.Contains(current);
        for (var index = 1; index < pages.Length && ends; index++)
        {
            ends = FollowsOn(pages, index, count);
        }

        return ends;
    }

    /// <summary>Checks one slot against the one before it: pages in a run count up by one, and a gap hides at least one page.</summary>
    /// <param name="pages">The slots between the arrows.</param>
    /// <param name="index">The slot to check, after the first.</param>
    /// <param name="count">The number of pages.</param>
    /// <returns><see langword="true"/> when the slot follows properly.</returns>
    private static bool FollowsOn(ReadOnlySpan<int> pages, int index, int count)
    {
        var before = pages[index - 1];
        var slot = pages[index];
        if (slot == Gap)
        {
            return before != Gap;
        }

        return before == Gap ? HidesPages(pages, index, count) : slot == before + 1 && slot <= count;
    }

    /// <summary>Checks that the gap before a page hides at least one page, and that the page is inside the count.</summary>
    /// <param name="pages">The slots between the arrows.</param>
    /// <param name="index">The page's place, which follows a gap.</param>
    /// <param name="count">The number of pages.</param>
    /// <returns><see langword="true"/> when the gap stands for pages left out.</returns>
    private static bool HidesPages(ReadOnlySpan<int> pages, int index, int count)
    {
        var gapAt = index - 1;
        return gapAt > 0 && pages[index] > pages[gapAt - 1] + 1 && pages[index] <= count;
    }
}
