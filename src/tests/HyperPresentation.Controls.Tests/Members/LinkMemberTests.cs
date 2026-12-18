// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a link keeps its text and target, and signals a click only while it is enabled.</summary>
public sealed class LinkMemberTests
{
    /// <summary>The address in the example tests.</summary>
    private const string Address = "https://example.org/help";

    /// <summary>The most clicks in one fuzz case.</summary>
    private const int MostClicks = 12;

    /// <summary>The clicks made while enabled in the click example.</summary>
    private const int EnabledClicks = 2;

    /// <summary>Verifies that the text and target read back, and missing ones become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextAndTarget_ReadBack_AndNullBecomesEmpty()
    {
        using var link = new Link { Text = "Help", Target = Address };
        var text = link.Text;
        var target = link.Target;

        link.Text = null!;
        link.Target = null!;

        using (Assert.Multiple())
        {
            await Assert.That(text).IsEqualTo("Help");
            await Assert.That(target).IsEqualTo(Address);
            await Assert.That(link.Text).IsEmpty();
            await Assert.That(link.Target).IsEmpty();
        }
    }

    /// <summary>Verifies that every click is signalled while enabled and none once disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_SignalsWhileEnabled_AndNotWhenDisabled()
    {
        using var link = new Link();
        var clicks = 0;
        using var watch = link.Clicked.SubscribeSafe(_ => clicks++);

        link.Click();
        link.Click();
        link.IsEnabled = false;
        link.Click();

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
                using var link = new Link();
                var clicks = 0;
                using var watch = link.Clicked.SubscribeSafe(_ => clicks++);
                foreach (var enabled in enabledAtClick)
                {
                    link.IsEnabled = enabled;
                    link.Click();
                }

                return clicks == enabledAtClick.Count(static enabled => enabled);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input never changes a link's text or target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTextAndTargetAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Link { Text = "Help", Target = Address },
            static link => link.Text == "Help" && link.Target == Address)).IsTrue();
}
