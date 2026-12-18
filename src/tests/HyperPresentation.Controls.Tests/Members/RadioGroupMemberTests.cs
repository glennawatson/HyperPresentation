// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a radio group reports which of its buttons is checked, and checks the one it is told to.</summary>
public sealed class RadioGroupMemberTests
{
    /// <summary>The number of buttons in the example tests.</summary>
    private const int Buttons = 3;

    /// <summary>The most buttons the fuzz test makes.</summary>
    private const int MostButtons = 6;

    /// <summary>Verifies that a group with nothing checked reports no selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_WithNothingChecked_IsMinusOne()
    {
        using var group = Make(Buttons);

        await Assert.That(group.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that setting the index checks that button and no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_Set_ChecksOnlyThatButton()
    {
        using var group = Make(Buttons);

        group.SelectedIndex = 1;

        bool[] checks = [.. group.Children.OfType<RadioButton>().Select(static button => button.IsChecked)];
        using (Assert.Multiple())
        {
            await Assert.That(checks).IsEquivalentTo([false, true, false]);
            await Assert.That(group.SelectedIndex).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that an index past the buttons checks none of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_PastTheButtons_ChecksNone()
    {
        using var group = Make(Buttons);
        group.SelectedIndex = 0;

        group.SelectedIndex = Buttons;

        await Assert.That(group.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that choosing a button in the group signals its place, and a button from elsewhere is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsThePlace_AndAForeignButtonIsRefused()
    {
        using var group = Make(Buttons);
        using var stranger = new RadioButton();
        var seen = new List<int>();
        using var watch = group.SelectedIndexChanged.SubscribeSafe(seen.Add);

        ((RadioButton)group.Children[Buttons - 1]).Choose();

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([Buttons - 1]);
            await Assert.That(() => group.Chosen(stranger)).Throws<ArgumentException>();
        }
    }

    /// <summary>Verifies that any index set, in a group of any size, checks exactly that button when it exists, and none when it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndex_ChecksExactlyThatButtonOrNone()
    {
        var cases = 0;
        Gen.Select(Gen.Int[0, MostButtons], PropertyValues.Int).Sample(
            (count, index) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var group = Make(count);
                group.SelectedIndex = index;
                var exists = index >= 0 && index < count;
                var checkedCount = group.Children.OfType<RadioButton>().Count(static button => button.IsChecked);
                return group.SelectedIndex == (exists ? index : -1) && checkedCount == (exists ? 1 : 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks never leave two of the group's buttons checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverChecksTwoButtons() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => Make(Buttons),
            static group => group.Children.OfType<RadioButton>().Count(static button => button.IsChecked) <= 1)).IsTrue();

    /// <summary>Makes a group of radio buttons.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <returns>The group.</returns>
    private static RadioGroup Make(int count)
    {
        var group = new RadioGroup();
        for (var index = 0; index < count; index++)
        {
            group.Add(new RadioButton { Text = $"Choice {index}" });
        }

        return group;
    }
}
