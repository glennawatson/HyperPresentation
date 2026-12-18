// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tool button toggles only when it is a toggle, signals every click, and names itself for a screen reader.</summary>
public sealed class ToolButtonMemberTests
{
    /// <summary>The most clicks in one fuzz case.</summary>
    private const int MostClicks = 14;

    /// <summary>The tip in the example tests.</summary>
    private const string Tip = "Bold text";

    /// <summary>The text in the example tests.</summary>
    private const string BoldText = "Bold";

    /// <summary>Verifies that the name a screen reader hears is the accessible name, else the text, else the tip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SpokenName_IsTheAccessibleNameThenTheTextThenTheTip()
    {
        using var button = new ToolButton { ToolTip = Tip };
        var tip = button.SpokenName;
        button.Text = BoldText;
        var text = button.SpokenName;
        button.AccessibleName = "Make bold";

        using (Assert.Multiple())
        {
            await Assert.That(tip).IsEqualTo(Tip);
            await Assert.That(text).IsEqualTo(BoldText);
            await Assert.That(button.SpokenName).IsEqualTo("Make bold");
        }
    }

    /// <summary>Verifies that the visible text is empty when the text is hidden.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisibleText_IsEmptyWhenTheTextIsHidden()
    {
        using var button = new ToolButton { Text = BoldText };
        var shown = button.VisibleText;

        button.ShowText = false;

        using (Assert.Multiple())
        {
            await Assert.That(shown).IsEqualTo(BoldText);
            await Assert.That(button.VisibleText).IsEmpty();
        }
    }

    /// <summary>Verifies that clicking a toggle flips it and signals the state, and clicking a plain button signals no state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_FlipsAToggle_ButNotAPlainButton()
    {
        using var toggle = new ToolButton { IsToggle = true };
        using var plain = new ToolButton();
        var states = new List<bool>();
        using var watch = toggle.IsCheckedChanged.SubscribeSafe(states.Add);
        using var plainWatch = plain.IsCheckedChanged.SubscribeSafe(states.Add);

        toggle.Click();
        toggle.Click();
        plain.Click();

        using (Assert.Multiple())
        {
            await Assert.That(states).IsEquivalentTo([true, false]);
            await Assert.That(plain.IsChecked).IsFalse();
        }
    }

    /// <summary>Verifies that for any run of clicks and enabling, the button's state and signals match a plain model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClicksAndEnabling_MatchAPlainModel()
    {
        var cases = 0;
        Gen.Select(Gen.Bool, Gen.Bool.Array[0, MostClicks]).Sample(
            (isToggle, enabledAtClick) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var button = new ToolButton { IsToggle = isToggle };
                var clicks = 0;
                using var watch = button.Clicked.SubscribeSafe(_ => clicks++);
                var expectedChecked = false;
                foreach (var enabled in enabledAtClick)
                {
                    button.IsEnabled = enabled;
                    button.Click();
                    expectedChecked ^= enabled && isToggle;
                }

                return clicks == enabledAtClick.Count(static enabled => enabled) && button.IsChecked == expectedChecked;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks a button that is not a toggle is never checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverChecksAPlainButton() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ToolButton { Text = BoldText },
            static button => !button.IsChecked)).IsTrue();
}
