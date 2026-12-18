// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a menu button signals its main click only when it is split, and keeps its text, glyph and icon.</summary>
public sealed class MenuButtonMemberTests
{
    /// <summary>The text of the button in the example tests.</summary>
    private const string Paste = "Paste";

    /// <summary>Verifies that a plain menu button signals no click, as pressing it opens its menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_WhenNotSplit_SignalsNothing()
    {
        using var button = new MenuButton { Text = Paste };
        var clicks = 0;
        using var watch = button.Clicked.SubscribeSafe(_ => clicks++);

        button.Click();

        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Verifies that a split button signals its main click while enabled and not when disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_WhenSplit_SignalsWhileEnabled()
    {
        using var button = new MenuButton { Text = Paste, IsSplit = true };
        var clicks = 0;
        using var watch = button.Clicked.SubscribeSafe(_ => clicks++);

        button.Click();
        button.IsEnabled = false;
        button.Click();

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies that missing text and a missing icon name become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextAndIconName_NullBecomesEmpty()
    {
        using var button = new MenuButton { Text = Paste, IconName = "edit-paste" };

        button.Text = null!;
        button.IconName = null!;

        using (Assert.Multiple())
        {
            await Assert.That(button.Text).IsEmpty();
            await Assert.That(button.IconName).IsEmpty();
        }
    }

    /// <summary>Verifies that any text, icon name and glyph are kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextIconNameAndGlyph_AreKeptAsGiven()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, FuzzInputs.Text, Gen.Enum<GlyphKind>()).Sample(
            (text, iconName, glyph) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var button = new MenuButton { Text = text!, IconName = iconName!, Glyph = glyph };
                return button.Text == (text ?? string.Empty) && button.IconName == (iconName ?? string.Empty) && button.Glyph == glyph;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves a button's text and split setting alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTextAndSplitSettingAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new MenuButton { Text = Paste, IsSplit = true },
            static button => button.Text == Paste && button.IsSplit)).IsTrue();
}
