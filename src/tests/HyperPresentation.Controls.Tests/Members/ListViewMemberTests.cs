// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a list view keeps its selection and its checked rows on rows that exist, and signals what the user does.</summary>
public sealed class ListViewMemberTests
{
    /// <summary>The most rows the fuzz test makes.</summary>
    private const int MostRows = 8;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The rows a new list view asks room for.</summary>
    private const int DefaultRows = 8;

    /// <summary>The place of the second row.</summary>
    private const int SecondRow = 1;

    /// <summary>The place of the third row.</summary>
    private const int ThirdRow = 2;

    /// <summary>The first row's text.</summary>
    private const string Inbox = "Inbox";

    /// <summary>The second row's text.</summary>
    private const string Drafts = "Drafts";

    /// <summary>The third row's text.</summary>
    private const string Sent = "Sent";

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Replaces the rows with a list of a new length.</summary>
        Items = 0,

        /// <summary>Sets the selected row from code.</summary>
        SelectedIndex = 1,

        /// <summary>Chooses a row as the user would.</summary>
        Choose = 2,

        /// <summary>Toggles a row's tick as the user would.</summary>
        Toggle = 3,
    }

    /// <summary>Verifies that a new list view has no rows, no selection, and asks room for eight rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoRowsNoSelectionAndEightVisibleRows()
    {
        using var list = new ListView();

        using (Assert.Multiple())
        {
            await Assert.That(list.Items.Count).IsEqualTo(0);
            await Assert.That(list.SelectedIndex).IsEqualTo(-1);
            await Assert.That(list.VisibleRows).IsEqualTo(DefaultRows);
            await Assert.That(list.IsMultiSelect).IsFalse();
        }
    }

    /// <summary>Verifies that a number of visible rows below one becomes one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisibleRows_BelowOne_BecomesOne()
    {
        using var list = new ListView { VisibleRows = AtRunTime.Value(int.MinValue) };

        await Assert.That(list.VisibleRows).IsEqualTo(1);
    }

    /// <summary>Verifies that choosing a row selects it and signals once, and a row that does not exist is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheRowAndSignalsOnce()
    {
        using var list = new ListView { Items = [Inbox, Drafts, Sent] };
        var seen = new List<int>();
        using var watch = list.SelectedIndexChanged.SubscribeSafe(seen.Add);

        list.Choose(SecondRow);
        list.Choose(SecondRow);
        list.Choose(ThirdRow + 1);
        list.Choose(-1);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([SecondRow]);
            await Assert.That(list.SelectedIndex).IsEqualTo(SecondRow);
        }
    }

    /// <summary>Verifies that the ticked rows come back in order, and only a multi-select list can be ticked by the user.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_TicksRowsInOrder_OnlyInAMultiSelectList()
    {
        using var single = new ListView { Items = [Inbox, Drafts, Sent] };
        using var multi = new ListView { Items = [Inbox, Drafts, Sent], IsMultiSelect = true };

        single.Toggle(0);
        multi.Toggle(ThirdRow);
        multi.Toggle(0);
        multi.Toggle(ThirdRow);

        using (Assert.Multiple())
        {
            await Assert.That(single.CheckedIndices.Count).IsEqualTo(0);
            await Assert.That(multi.CheckedIndices).IsEquivalentTo([0]);
        }
    }

    /// <summary>Verifies that ticks set from code keep only rows that exist, without repeats, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckedIndices_Set_KeepsOnlyExistingRowsInOrder()
    {
        using var list = new ListView { Items = [Inbox, Drafts, Sent] };

        list.CheckedIndices = [ThirdRow, -1, 0, ThirdRow, ThirdRow + 1];

        await Assert.That(list.CheckedIndices).IsEquivalentTo([0, ThirdRow]);
    }

    /// <summary>Verifies that replacing the rows with a shorter list drops the ticks of rows that are gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_Shorter_DropsTheTicksOfRowsThatAreGone()
    {
        using var list = new ListView { Items = [Inbox, Drafts, Sent] };
        list.CheckedIndices = [0, ThirdRow];

        list.Items = [Inbox, Drafts];

        await Assert.That(list.CheckedIndices).IsEquivalentTo([0]);
    }

    /// <summary>Verifies that activating needs a selected row and signals it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_SignalsTheSelectedRow_AndNeedsOne()
    {
        using var list = new ListView { Items = [Inbox, Drafts] };
        var seen = new List<int>();
        using var watch = list.Activated.SubscribeSafe(seen.Add);

        list.Activate();
        list.Choose(SecondRow);
        list.Activate();

        await Assert.That(seen).IsEquivalentTo([SecondRow]);
    }

    /// <summary>Verifies that after any run of new row lists, selections and choices, the selection is on a row that exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfNewListsAndChoices_KeepTheSelectionOnARow() =>
        await Assert.That(KeepsSelectionAndTicksOnRows(Gen.OneOf(Target.Items, Target.SelectedIndex, Target.Choose))).IsTrue();

    /// <summary>Verifies that after any run of selections, choices and ticks in a list of fixed length, every ticked row exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfChoicesAndTicks_KeepTicksOnRows() =>
        await Assert.That(KeepsSelectionAndTicksOnRows(Gen.OneOf(Target.SelectedIndex, Target.Choose, Target.Toggle))).IsTrue();

    /// <summary>Verifies that keys, clicks and wheel turns keep the selection and ticks on rows that exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsSelectionAndTicksOnExistingRows() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ListView { Items = [Inbox, Drafts, Sent], IsMultiSelect = true },
            static list => list.SelectedIndex >= -1 && list.SelectedIndex < list.Items.Count && list.CheckedIndices.All(row => row >= 0 && row < list.Items.Count))).IsTrue();

    /// <summary>Does one step to a list view.</summary>
    /// <param name="list">The list view.</param>
    /// <param name="step">The step.</param>
    private static void Apply(ListView list, Step step)
    {
        switch (step.Which)
        {
            case Target.Items:
            {
                list.Items = Enumerable.Range(0, step.Count).Select(static row => $"Row {row}").ToArray();
                break;
            }

            case Target.SelectedIndex:
            {
                list.SelectedIndex = step.Number;
                break;
            }

            case Target.Choose:
            {
                list.Choose(step.Number);
                break;
            }

            default:
            {
                list.Toggle(step.Number);
                break;
            }
        }
    }

    /// <summary>Runs random steps of the given kinds on a list view and checks the selection and ticks are on rows that exist after each.</summary>
    /// <param name="targets">The kinds of step to make.</param>
    /// <returns><see langword="true"/> once every case has kept them on rows.</returns>
    private static bool KeepsSelectionAndTicksOnRows(Gen<Target> targets)
    {
        var generated = Gen.Select(targets, Gen.Int[0, MostRows], PropertyValues.Int, static (which, count, number) => new Step(which, count, number));
        Gen.Select(Gen.Int[0, MostRows], generated.Array[0, MostSteps]).Sample(
            (rows, steps) =>
            {
                using var list = new ListView { IsMultiSelect = true, Items = Enumerable.Range(0, rows).Select(static row => $"Row {row}").ToArray() };
                foreach (var step in steps)
                {
                    Apply(list, step);
                    var count = list.Items.Count;
                    var ticks = list.CheckedIndices;
                    if (list.SelectedIndex < -1 || list.SelectedIndex >= count || ticks.Any(row => row < 0 || row >= count) || ticks.Distinct().Count() != ticks.Count)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);
        return true;
    }

    /// <summary>One step: what it does, the length of a new list, and the row or index it is given.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Count">The number of rows in a new list.</param>
    /// <param name="Number">The row or index.</param>
    private sealed record Step(Target Which, int Count, int Number);
}
