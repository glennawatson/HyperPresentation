// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tab view keeps one tab selected, signals the tabs the user picks, and keeps the selected tab selected when tabs move.</summary>
public sealed class TabViewMemberTests
{
    /// <summary>The number of tabs in the example tests.</summary>
    private const int Tabs = 3;

    /// <summary>The most tabs the fuzz test makes.</summary>
    private const int MostTabs = 6;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The place of the last tab.</summary>
    private const int LastTab = Tabs - 1;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the selected index from code.</summary>
        SelectedIndex = 0,

        /// <summary>Chooses a tab as the user would.</summary>
        Choose = 1,

        /// <summary>Moves a tab to a new place.</summary>
        MoveTab = 2,
    }

    /// <summary>Verifies that a new tab view has no page and the first tab selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoPage()
    {
        using var view = new TabView();

        using (Assert.Multiple())
        {
            await Assert.That(view.SelectedIndex).IsEqualTo(0);
            await Assert.That(view.SelectedPage).IsNull();
        }
    }

    /// <summary>Verifies that an index past the tabs reads back as the last tab, and a negative one as the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_PastTheTabs_ReadsBackAsTheNearestTab()
    {
        using var view = Make(Tabs);

        view.SelectedIndex = Tabs * Tabs;
        var past = view.SelectedIndex;
        view.SelectedIndex = AtRunTime.Value(-Tabs);

        using (Assert.Multiple())
        {
            await Assert.That(past).IsEqualTo(LastTab);
            await Assert.That(view.SelectedIndex).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that choosing a tab selects it and signals once, and a tab that does not exist is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheTabAndSignalsOnce()
    {
        using var view = Make(Tabs);
        var seen = new List<int>();
        using var watch = view.SelectedIndexChanged.SubscribeSafe(seen.Add);

        view.Choose(LastTab);
        view.Choose(LastTab);
        view.Choose(Tabs);

        await Assert.That(seen).IsEquivalentTo([LastTab]);
    }

    /// <summary>Verifies that only a closable tab asks to be closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestClose_OnlyAsksForAClosableTab()
    {
        using var view = Make(Tabs);
        ((TabPage)view.Children[LastTab]).IsClosable = true;
        var asked = new List<TabPage>();
        using var watch = view.CloseRequested.SubscribeSafe(asked.Add);

        view.RequestClose(0);
        view.RequestClose(LastTab);

        await Assert.That(asked).IsEquivalentTo([(TabPage)view.Children[LastTab]]);
    }

    /// <summary>Verifies that moving a tab puts it in its new place and keeps the selected tab selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveTab_PutsTheTabInPlaceAndKeepsTheSelectedTab()
    {
        using var view = Make(Tabs);
        view.SelectedIndex = 1;
        var selected = view.SelectedPage;
        var first = (TabPage)view.Children[0];

        var moved = view.MoveTab(first, LastTab);

        using (Assert.Multiple())
        {
            await Assert.That(moved).IsTrue();
            await Assert.That(view.Children[LastTab]).IsSameReferenceAs(first);
            await Assert.That(view.SelectedPage).IsSameReferenceAs(selected);
        }
    }

    /// <summary>Verifies that after any run of settings, choices and moves, the selected index is on a tab and a move never changes which tab is selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepTheSelectionOnATab()
    {
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, Gen.Int[0, MostTabs], static (which, number, other) => new Step(which, number, other));
        var cases = 0;
        Gen.Select(Gen.Int[1, MostTabs], step.Array[0, MostSteps]).Sample(
            (count, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = Make(count);
                foreach (var step in steps)
                {
                    var before = view.SelectedPage;
                    Apply(view, step);
                    var onATab = view.SelectedIndex >= 0 && view.SelectedIndex < count && view.SelectedPage == view.Children[view.SelectedIndex];
                    if (!onATab || (step.Which == Target.MoveTab && !ReferenceEquals(before, view.SelectedPage)))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the selection on a tab.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectionOnATab() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => Make(Tabs),
            static view => view.SelectedIndex >= 0 && view.SelectedIndex < view.Children.Count)).IsTrue();

    /// <summary>Makes a tab view of pages.</summary>
    /// <param name="count">The number of tabs.</param>
    /// <returns>The tab view.</returns>
    private static TabView Make(int count)
    {
        var view = new TabView();
        for (var index = 0; index < count; index++)
        {
            var page = new TabPage { Header = $"Tab {index}" };
            page.Add(new Label { Text = $"Page {index}" });
            view.Add(page);
        }

        return view;
    }

    /// <summary>Does one step to a tab view.</summary>
    /// <param name="view">The tab view.</param>
    /// <param name="step">The step.</param>
    private static void Apply(TabView view, Step step)
    {
        switch (step.Which)
        {
            case Target.SelectedIndex:
            {
                view.SelectedIndex = step.Number;
                break;
            }

            case Target.Choose:
            {
                view.Choose(step.Number);
                break;
            }

            default:
            {
                var page = (TabPage)view.Children[Math.Abs(step.Other % view.Children.Count)];
                _ = view.MoveTab(page, step.Number);
                break;
            }
        }
    }

    /// <summary>One step: what it does, the index it is given, and which tab it moves.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Number">The index.</param>
    /// <param name="Other">Picks the tab to move.</param>
    private sealed record Step(Target Which, int Number, int Other);
}
