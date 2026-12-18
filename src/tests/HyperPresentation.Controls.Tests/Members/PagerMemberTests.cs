// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a pager keeps its page from the first to the last page, and signals the pages the user goes to.</summary>
public sealed class PagerMemberTests
{
    /// <summary>The number of pages in the example tests.</summary>
    private const int Pages = 9;

    /// <summary>A page in the middle of the example pages.</summary>
    private const int Middle = 5;

    /// <summary>A smaller page count that cuts off the middle page.</summary>
    private const int Fewer = 3;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>What a step sets.</summary>
    private enum Target
    {
        /// <summary>The number of pages.</summary>
        PageCount = 0,

        /// <summary>The page, from code.</summary>
        Page = 1,

        /// <summary>A move, as the user would make it.</summary>
        GoTo = 2,
    }

    /// <summary>Verifies that a new pager has one page and shows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasOnePageAndShowsIt()
    {
        using var pager = new Pager();

        using (Assert.Multiple())
        {
            await Assert.That(pager.PageCount).IsEqualTo(1);
            await Assert.That(pager.Page).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a page count below one becomes one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageCount_BelowOne_BecomesOne()
    {
        using var pager = new Pager { PageCount = AtRunTime.Value(int.MinValue) };

        await Assert.That(pager.PageCount).IsEqualTo(1);
    }

    /// <summary>Verifies that fewer pages than the current one move the page back to the last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageCount_ReducedBelowThePage_MovesBackToTheLastPage()
    {
        using var pager = new Pager { PageCount = Pages, Page = Middle };

        pager.PageCount = Fewer;

        await Assert.That(pager.Page).IsEqualTo(Fewer);
    }

    /// <summary>Verifies that going to a page signals it once, going to the same page signals nothing, and a page past the end goes to the last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoTo_SignalsEachNewPage_AndHoldsPastTheEndsToThem()
    {
        using var pager = new Pager { PageCount = Pages };
        var seen = new List<int>();
        using var watch = pager.PageChanged.SubscribeSafe(seen.Add);

        pager.GoTo(Middle);
        pager.GoTo(Middle);
        pager.GoTo(Pages * Pages);
        pager.GoTo(-Pages);

        await Assert.That(seen).IsEquivalentTo([Middle, Pages, 1]);
    }

    /// <summary>Verifies that a disabled pager does not change page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoTo_WhenDisabled_DoesNothing()
    {
        using var pager = new Pager { PageCount = Pages, IsEnabled = false };

        pager.GoTo(Middle);

        await Assert.That(pager.Page).IsEqualTo(1);
    }

    /// <summary>Verifies that after any run of page counts, pages and moves, the page is from 1 to the page count.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettingsAndMoves_KeepThePageInRange()
    {
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, static (which, number) => new Step(which, number));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var pager = new Pager();
                foreach (var step in steps)
                {
                    switch (step.Which)
                    {
                        case Target.PageCount:
                        {
                            pager.PageCount = step.Number;
                            break;
                        }

                        case Target.Page:
                        {
                            pager.Page = step.Number;
                            break;
                        }

                        default:
                        {
                            pager.GoTo(step.Number);
                            break;
                        }
                    }

                    if (pager.PageCount < 1 || pager.Page < 1 || pager.Page > pager.PageCount)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the page from 1 to the page count.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsThePageInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Pager { PageCount = Pages, Page = Middle },
            static pager => pager.Page >= 1 && pager.Page <= pager.PageCount)).IsTrue();

    /// <summary>One step: what it sets and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Step(Target Which, int Number);
}
