// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a combo box keeps its selection on one of its items, or on none, whatever happens to the list.</summary>
public sealed class ComboBoxMemberTests
{
    /// <summary>The most items the fuzz test makes.</summary>
    private const int MostItems = 8;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>A place in the list of fruit.</summary>
    private const int CherryPlace = 2;

    /// <summary>The first fruit.</summary>
    private const string Apple = "Apple";

    /// <summary>The second fruit.</summary>
    private const string Banana = "Banana";

    /// <summary>The third fruit.</summary>
    private const string Cherry = "Cherry";

    /// <summary>What a step sets.</summary>
    private enum Target
    {
        /// <summary>A new list of items.</summary>
        Items = 0,

        /// <summary>The selected index, from code.</summary>
        SelectedIndex = 1,

        /// <summary>A choice, as the user would make it.</summary>
        Choose = 2,
    }

    /// <summary>Verifies that a new combo box has no items and no selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoItemsAndNoSelection()
    {
        using var box = new ComboBox();

        using (Assert.Multiple())
        {
            await Assert.That(box.Items.Count).IsEqualTo(0);
            await Assert.That(box.SelectedIndex).IsEqualTo(-1);
            await Assert.That(box.SelectedText).IsEmpty();
        }
    }

    /// <summary>Verifies that choosing an item selects it, shows its text, and signals once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheItemAndShowsItsText()
    {
        using var box = new ComboBox { Items = [Apple, Banana, Cherry] };
        var seen = new List<int>();
        using var watch = box.SelectedIndexChanged.SubscribeSafe(seen.Add);

        box.Choose(CherryPlace);
        box.Choose(CherryPlace);

        using (Assert.Multiple())
        {
            await Assert.That(box.SelectedText).IsEqualTo(Cherry);
            await Assert.That(seen).IsEquivalentTo([CherryPlace]);
        }
    }

    /// <summary>Verifies that a new list shorter than the selection moves the selection to the last item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_ReplacedWithAShorterList_MovesTheSelectionToTheLastItem()
    {
        using var box = new ComboBox { Items = [Apple, Banana, Cherry], SelectedIndex = CherryPlace };

        box.Items = ["Fig"];

        using (Assert.Multiple())
        {
            await Assert.That(box.SelectedIndex).IsEqualTo(0);
            await Assert.That(box.SelectedText).IsEqualTo("Fig");
        }
    }

    /// <summary>Verifies that an empty list leaves no selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_ReplacedWithNothing_ClearsTheSelection()
    {
        using var box = new ComboBox { Items = [Apple], SelectedIndex = 0 };

        box.Items = null!;

        await Assert.That(box.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that after any run of new lists, choices and settings the selection is -1 or an item, and the text is that item's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepTheSelectionOnAnItemOrNone()
    {
        var step = Gen.Select(Gen.Enum<Target>(), Gen.Int[0, MostItems], PropertyValues.Int, static (which, count, number) => new Step(which, count, number));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var box = new ComboBox();
                foreach (var step in steps)
                {
                    switch (step.Which)
                    {
                        case Target.Items:
                        {
                            box.Items = Enumerable.Range(0, step.Count).Select(static index => $"Item {index}").ToArray();
                            break;
                        }

                        case Target.SelectedIndex:
                        {
                            box.SelectedIndex = step.Number;
                            break;
                        }

                        default:
                        {
                            box.Choose(step.Number);
                            break;
                        }
                    }

                    var selected = box.SelectedIndex;
                    var valid = selected >= -1 && selected < box.Items.Count;
                    if (!valid || box.SelectedText != (selected >= 0 ? box.Items[selected] : string.Empty))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the selection on an item or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectionOnAnItemOrNone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ComboBox { Items = [Apple, Banana, Cherry] },
            static box => box.SelectedIndex >= -1 && box.SelectedIndex < box.Items.Count)).IsTrue();

    /// <summary>One step: what it sets, the length of a new list, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Count">The number of items in a new list.</param>
    /// <param name="Number">The index.</param>
    private sealed record Step(Target Which, int Count, int Number);
}
