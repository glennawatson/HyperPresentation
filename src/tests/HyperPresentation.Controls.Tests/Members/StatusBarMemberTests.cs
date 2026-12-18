// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a status bar holds its children in a row and keeps them when input arrives.</summary>
public sealed class StatusBarMemberTests
{
    /// <summary>The spacing in the example test.</summary>
    private const double WideSpacing = 12;

    /// <summary>Verifies that a status bar runs left to right and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsHorizontalAndEmpty()
    {
        using var bar = new StatusBar();

        using (Assert.Multiple())
        {
            await Assert.That(bar.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(bar.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the spacing set on a status bar is the one its panel state holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spacing_IsKeptInThePanelState()
    {
        using var bar = new StatusBar { Spacing = WideSpacing };

        await Assert.That(bar.PanelState.Spacing).IsEqualTo(WideSpacing);
    }

    /// <summary>Verifies that removing a child that is not in the status bar changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Remove_AChildOfAnotherBar_ReturnsFalse()
    {
        using var bar = new StatusBar();
        using var other = new StatusBar();
        var message = new Label { Text = "Ready" };
        other.Add(message);

        var removed = bar.Remove(message);

        using (Assert.Multiple())
        {
            await Assert.That(removed).IsFalse();
            await Assert.That(message.Parent).IsSameReferenceAs(other);
        }
    }

    /// <summary>Verifies that whatever is added and removed, the bar's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new StatusBar())).IsTrue();

    /// <summary>Verifies that input never leaves a child detached from the bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryChildInTheBar() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new StatusBar(),
            static bar => bar.Children.All(child => ReferenceEquals(child.Parent, bar)))).IsTrue();
}
