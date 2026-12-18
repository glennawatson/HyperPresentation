// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks radio buttons in a panel keep one choice for each group name, and signal each change the user makes.</summary>
public sealed class RadioButtonMemberTests
{
    /// <summary>The most radio buttons in a fuzz case.</summary>
    private const int MostButtons = 6;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>Verifies that choosing a button checks it and clears the checked one in the same group.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_ChecksTheButtonAndClearsTheOtherInItsGroup()
    {
        using var panel = new Column();
        var small = new RadioButton { Text = "Small", GroupName = "size" };
        var large = new RadioButton { Text = "Large", GroupName = "size" };
        panel.Add(small);
        panel.Add(large);
        var seen = new List<string>();
        using var smallWatch = small.IsCheckedChanged.SubscribeSafe(isChecked => seen.Add($"small {isChecked}"));
        using var largeWatch = large.IsCheckedChanged.SubscribeSafe(isChecked => seen.Add($"large {isChecked}"));

        small.Choose();
        large.Choose();

        using (Assert.Multiple())
        {
            await Assert.That(small.IsChecked).IsFalse();
            await Assert.That(large.IsChecked).IsTrue();
            await Assert.That(seen).IsEquivalentTo(["small True", "small False", "large True"]);
        }
    }

    /// <summary>Verifies that a button in another group is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_LeavesAButtonInAnotherGroupAlone()
    {
        using var panel = new Column();
        var size = new RadioButton { GroupName = "size" };
        var colour = new RadioButton { GroupName = "colour" };
        panel.Add(size);
        panel.Add(colour);

        size.Choose();
        colour.Choose();

        using (Assert.Multiple())
        {
            await Assert.That(size.IsChecked).IsTrue();
            await Assert.That(colour.IsChecked).IsTrue();
        }
    }

    /// <summary>Verifies that choosing a button that is already checked, or a disabled one, signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WhenAlreadyCheckedOrDisabled_SignalsNothing()
    {
        using var panel = new Column();
        var checkedButton = new RadioButton { IsChecked = true };
        var disabled = new RadioButton { IsEnabled = false };
        panel.Add(checkedButton);
        panel.Add(disabled);
        var signals = 0;
        using var firstWatch = checkedButton.IsCheckedChanged.SubscribeSafe(_ => signals += 1);
        using var secondWatch = disabled.IsCheckedChanged.SubscribeSafe(_ => signals += 1);

        checkedButton.Choose();
        disabled.Choose();

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(disabled.IsChecked).IsFalse();
        }
    }

    /// <summary>Verifies that a missing group name becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupName_NullBecomesEmpty()
    {
        using var button = new RadioButton { GroupName = null! };

        await Assert.That(button.GroupName).IsEmpty();
    }

    /// <summary>Verifies that after choosing buttons in any order, at most one in a group is checked and it is the last one chosen while enabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_LeaveOnlyTheLastEnabledChoiceChecked()
    {
        var step = Gen.Select(Gen.Int[0, MostButtons - 1], Gen.Bool, static (pick, enabled) => new Choice(pick, enabled));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            choices =>
            {
                _ = Interlocked.Increment(ref cases);
                using var panel = new Column();
                var buttons = new RadioButton[MostButtons];
                for (var index = 0; index < MostButtons; index++)
                {
                    buttons[index] = new() { GroupName = "options" };
                    panel.Add(buttons[index]);
                }

                var expected = -1;
                foreach (var choice in choices)
                {
                    buttons[choice.Pick].IsEnabled = choice.Enabled;
                    buttons[choice.Pick].Choose();
                    if (choice.Enabled)
                    {
                        expected = choice.Pick;
                    }

                    for (var index = 0; index < MostButtons; index++)
                    {
                        if (buttons[index].IsChecked != (index == expected))
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks never leave two buttons of one group checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverChecksTwoButtonsOfOneGroup() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () =>
            {
                var panel = new Column();
                for (var index = 0; index < MostButtons; index++)
                {
                    panel.Add(new RadioButton { Text = $"Option {index}", GroupName = "options" });
                }

                return panel;
            },
            static panel => panel.Children.OfType<RadioButton>().Count(static button => button.IsChecked) <= 1)).IsTrue();

    /// <summary>One choice: which button, and whether it is enabled when chosen.</summary>
    /// <param name="Pick">Which button.</param>
    /// <param name="Enabled">Whether the button is enabled when it is chosen.</param>
    private sealed record Choice(int Pick, bool Enabled);
}
