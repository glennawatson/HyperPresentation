// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a navigation view shows one page beside its pane, and keeps the pane in step with the pages.</summary>
public sealed class NavigationViewMemberTests
{
    /// <summary>The number of pages in the example tests.</summary>
    private const int Pages = 3;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Adds a page.</summary>
        AddPage = 0,

        /// <summary>Takes the last page out.</summary>
        RemoveLastPage = 1,

        /// <summary>Sets the selected index from code.</summary>
        SelectedIndex = 2,
    }

    /// <summary>Verifies that a new navigation view has an open pane, no pages and no page shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasAnOpenPaneAndNoPages()
    {
        using var view = new NavigationView();

        using (Assert.Multiple())
        {
            await Assert.That(view.IsPaneOpen).IsTrue();
            await Assert.That(view.PageCount).IsEqualTo(0);
            await Assert.That(view.SelectedPage).IsNull();
        }
    }

    /// <summary>Verifies that the index is held to the pages, and the page shown is the one at that index.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_IsHeldToThePages()
    {
        using var view = Make(Pages);

        view.SelectedIndex = Pages * Pages;
        var past = view.SelectedIndex;
        view.SelectedIndex = AtRunTime.Value(-Pages);

        using (Assert.Multiple())
        {
            await Assert.That(past).IsEqualTo(Pages - 1);
            await Assert.That(view.SelectedIndex).IsEqualTo(0);
            await Assert.That(view.SelectedPage).IsSameReferenceAs(view.PageAt(0));
        }
    }

    /// <summary>Verifies that only the pane and the selected page show.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shows_OnlyThePaneAndTheSelectedPage()
    {
        using var view = Make(Pages);
        view.SelectedIndex = 1;

        using (Assert.Multiple())
        {
            await Assert.That(view.Shows(view.Pane)).IsTrue();
            await Assert.That(view.Shows(view.PageAt(1)!)).IsTrue();
            await Assert.That(view.Shows(view.PageAt(0)!)).IsFalse();
        }
    }

    /// <summary>Verifies that choosing a row in the pane shows its page and signals it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChoosingInThePane_ShowsThePageAndSignals()
    {
        using var view = Make(Pages);
        view.SyncPane();
        var seen = new List<int>();
        using var watch = view.SelectedIndexChanged.SubscribeSafe(seen.Add);

        view.Pane.Choose(Pages - 1);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([Pages - 1]);
            await Assert.That(view.SelectedIndex).IsEqualTo(Pages - 1);
        }
    }

    /// <summary>Verifies that after any run of adding pages, removing them and choosing, the index is on a page once the pane is in step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepTheSelectionOnAPage()
    {
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, static (which, number) => new Step(which, number));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = new NavigationView();
                foreach (var step in steps)
                {
                    Apply(view, step);
                    view.SyncPane();
                    var onAPage = view.PageCount == 0 || (view.SelectedIndex >= 0 && view.SelectedIndex < view.PageCount && view.SelectedPage is not null);
                    if (!onAPage || view.Pane.Items.Count != view.PageCount)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the selection on a page, with the pane still the first child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectionOnAPage() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => Make(Pages),
            static view => view.SelectedIndex >= 0 && view.SelectedIndex < view.PageCount && ReferenceEquals(view.Children[0], view.Pane))).IsTrue();

    /// <summary>Makes a navigation view of labelled pages.</summary>
    /// <param name="count">The number of pages.</param>
    /// <returns>The navigation view.</returns>
    private static NavigationView Make(int count)
    {
        var view = new NavigationView();
        for (var index = 0; index < count; index++)
        {
            view.Add(new Label { Text = $"Page {index}" });
        }

        return view;
    }

    /// <summary>Does one step to a navigation view.</summary>
    /// <param name="view">The navigation view.</param>
    /// <param name="step">The step.</param>
    private static void Apply(NavigationView view, Step step)
    {
        switch (step.Which)
        {
            case Target.AddPage:
            {
                view.Add(new Label { Text = "Page" });
                break;
            }

            case Target.RemoveLastPage:
            {
                if (view.PageCount > 0)
                {
                    var last = view.Children[view.Children.Count - 1];
                    _ = view.Remove(last);
                    last.Dispose();
                }

                break;
            }

            default:
            {
                view.SelectedIndex = step.Number;
                break;
            }
        }
    }

    /// <summary>One step: what it does, and the index it is given.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Number">The index.</param>
    private sealed record Step(Target Which, int Number);
}
