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

/// <summary>Checks a button keeps its text, icon and glyph, and signals a click only while it is enabled.</summary>
public sealed class ButtonMemberTests
{
    /// <summary>The text of the button in the example tests.</summary>
    private const string SaveText = "Save";

    /// <summary>The most clicks in one fuzz case.</summary>
    private const int MostClicks = 12;

    /// <summary>The clicks made while enabled in the click example.</summary>
    private const int EnabledClicks = 2;

    /// <summary>Verifies that a new button has no text, glyph or icon, is not the default, and has no dialog action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTextGlyphIconOrDialogAction()
    {
        using var button = new Button();

        using (Assert.Multiple())
        {
            await Assert.That(button.Text).IsEmpty();
            await Assert.That(button.IconName).IsEmpty();
            await Assert.That(button.Glyph).IsEqualTo(GlyphKind.None);
            await Assert.That(button.IsDefault).IsFalse();
            await Assert.That(button.DialogAction).IsEqualTo(DialogAction.None);
        }
    }

    /// <summary>Verifies that missing text and a missing icon name become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextAndIconName_NullBecomesEmpty()
    {
        using var button = new Button { Text = SaveText, IconName = "document-save" };

        button.Text = null!;
        button.IconName = null!;

        using (Assert.Multiple())
        {
            await Assert.That(button.Text).IsEmpty();
            await Assert.That(button.IconName).IsEmpty();
        }
    }

    /// <summary>Verifies that every click is signalled while enabled and none once disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_SignalsWhileEnabled_AndNotWhenDisabled()
    {
        using var button = new Button { Text = SaveText };
        var clicks = 0;
        using var watch = button.Clicked.SubscribeSafe(_ => clicks++);

        button.Click();
        button.IsEnabled = false;
        button.Click();
        button.IsEnabled = true;
        button.Click();

        await Assert.That(clicks).IsEqualTo(EnabledClicks);
    }

    /// <summary>Verifies that for any run of clicks and enabling, the signals match the clicks made while enabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClicksAndEnabling_SignalOnlyTheEnabledClicks()
    {
        var cases = 0;
        Gen.Bool.Array[0, MostClicks].Sample(
            enabledAtClick =>
            {
                _ = Interlocked.Increment(ref cases);
                using var button = new Button();
                var clicks = 0;
                using var watch = button.Clicked.SubscribeSafe(_ => clicks++);
                foreach (var enabled in enabledAtClick)
                {
                    button.IsEnabled = enabled;
                    button.Click();
                }

                return clicks == enabledAtClick.Count(static enabled => enabled);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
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
                using var button = new Button { Text = text!, IconName = iconName!, Glyph = glyph };
                return button.Text == (text ?? string.Empty) && button.IconName == (iconName ?? string.Empty) && button.Glyph == glyph;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the button's text alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTextAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Button { Text = SaveText },
            static button => button.Text == SaveText)).IsTrue();
}
