// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an item spinner steps through its items, stopping at the ends or wrapping round, as it is set to.</summary>
public sealed class ItemSpinnerMemberTests
{
    /// <summary>The number of months in the example tests.</summary>
    private const int Months = 12;

    /// <summary>The most items the fuzz test makes.</summary>
    private const int MostItems = 10;

    /// <summary>The largest step the fuzz test takes either way.</summary>
    private const int LargestStep = 40;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The first and last places in the example list of three seasons.</summary>
    private const int LastSeason = 2;

    /// <summary>The first season.</summary>
    private const string Spring = "Spring";

    /// <summary>The second season.</summary>
    private const string Summer = "Summer";

    /// <summary>The third season.</summary>
    private const string Autumn = "Autumn";

    /// <summary>Verifies that a new spinner has no items, no selection, and twelve columns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoItemsNoSelectionAndTwelveColumns()
    {
        using var spinner = new ItemSpinner();

        using (Assert.Multiple())
        {
            await Assert.That(spinner.Items.Count).IsEqualTo(0);
            await Assert.That(spinner.SelectedIndex).IsEqualTo(-1);
            await Assert.That(spinner.SelectedItem).IsEmpty();
            await Assert.That(spinner.Columns).IsEqualTo(Months);
        }
    }

    /// <summary>Verifies that a column count below one becomes one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Columns_BelowOne_BecomesOne()
    {
        using var spinner = new ItemSpinner { Columns = AtRunTime.Value(int.MinValue) };

        await Assert.That(spinner.Columns).IsEqualTo(1);
    }

    /// <summary>Verifies that stepping past the last item stops there when not wrapping, and comes round to the first when wrapping.</summary>
    /// <param name="wrapping">Whether the spinner wraps.</param>
    /// <param name="expected">The place expected after stepping once past the last season.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, LastSeason)]
    [Arguments(true, 0)]
    public async Task Step_PastTheLastItem_StopsOrWraps(bool wrapping, int expected)
    {
        using var spinner = new ItemSpinner { Items = [Spring, Summer, Autumn], IsWrapping = wrapping };
        spinner.Choose(LastSeason);

        spinner.Step(1);

        await Assert.That(spinner.SelectedIndex).IsEqualTo(expected);
    }

    /// <summary>Verifies that stepping back from the first item wraps to the last when wrapping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_BackFromTheFirstItem_WrapsToTheLast()
    {
        using var spinner = new ItemSpinner { Items = [Spring, Summer, Autumn], IsWrapping = true };
        spinner.Choose(0);

        spinner.Step(-1);

        using (Assert.Multiple())
        {
            await Assert.That(spinner.SelectedIndex).IsEqualTo(LastSeason);
            await Assert.That(spinner.SelectedItem).IsEqualTo(Autumn);
        }
    }

    /// <summary>Verifies that stepping with no items does nothing, and a choice is signalled only when it changes the selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_WithNoItems_DoesNothing_AndChoicesSignalOnlyChanges()
    {
        using var empty = new ItemSpinner();
        using var spinner = new ItemSpinner { Items = [Spring, Summer] };
        var seen = new List<int>();
        using var watch = spinner.SelectedIndexChanged.SubscribeSafe(seen.Add);

        empty.Step(1);
        spinner.Choose(1);
        spinner.Choose(1);

        using (Assert.Multiple())
        {
            await Assert.That(empty.SelectedIndex).IsEqualTo(-1);
            await Assert.That(seen).IsEquivalentTo([1]);
        }
    }

    /// <summary>Verifies that after any run of steps and choices the selection follows a plain model, and is on an item once one is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_FollowAPlainModel()
    {
        var action = Gen.Select(Gen.Bool, Gen.Int[-LargestStep, LargestStep], static (isStep, number) => new Move(isStep, number));
        var cases = 0;
        Gen.Select(Gen.Int[1, MostItems], Gen.Bool, action.Array[0, MostSteps]).Sample(
            (count, wrapping, moves) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var spinner = new ItemSpinner { Items = Enumerable.Range(0, count).Select(static index => $"Item {index}").ToArray(), IsWrapping = wrapping };
                var expected = -1;
                foreach (var move in moves)
                {
                    if (move.IsStep)
                    {
                        spinner.Step(move.Number);
                        var from = Math.Max(expected, 0);
                        expected = wrapping ? (((from + move.Number) % count) + count) % count : Math.Clamp(from + move.Number, 0, count - 1);
                    }
                    else
                    {
                        spinner.Choose(move.Number);
                        expected = Math.Clamp(move.Number, 0, count - 1);
                    }

                    if (spinner.SelectedIndex != expected || spinner.SelectedItem != $"Item {expected}")
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, clicks and wheel turns keep the selection on an item once one is selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectionOnAnItemOrNone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ItemSpinner { Items = [Spring, Summer, Autumn], IsWrapping = true },
            static spinner => spinner.SelectedIndex >= -1 && spinner.SelectedIndex < spinner.Items.Count)).IsTrue();

    /// <summary>One move: a step by an amount, or a choice of a place.</summary>
    /// <param name="IsStep">Whether it is a step rather than a choice.</param>
    /// <param name="Number">The steps taken, or the place chosen.</param>
    private sealed record Move(bool IsStep, int Number);
}
