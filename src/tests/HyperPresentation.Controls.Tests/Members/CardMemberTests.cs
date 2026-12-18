// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a card holds its children in order, stacked vertically, with the padding and spacing it is given.</summary>
public sealed class CardMemberTests
{
    /// <summary>The padding in the example tests.</summary>
    private const double RoomyPadding = 16;

    /// <summary>The spacing in the example tests.</summary>
    private const double TightSpacing = 2;

    /// <summary>Verifies that a card stacks its children vertically.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsVerticalAndEmpty()
    {
        using var card = new Card();

        using (Assert.Multiple())
        {
            await Assert.That(card.Orientation).IsEqualTo(Orientation.Vertical);
            await Assert.That(card.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that padding and spacing set on a card read back from it and from its panel state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PaddingAndSpacing_ReadBack()
    {
        using var card = new Card { Padding = RoomyPadding, Spacing = TightSpacing };

        using (Assert.Multiple())
        {
            await Assert.That(card.Padding).IsEqualTo(RoomyPadding);
            await Assert.That(card.PanelState.Padding).IsEqualTo(RoomyPadding);
            await Assert.That(card.Spacing).IsEqualTo(TightSpacing);
            await Assert.That(card.PanelState.Spacing).IsEqualTo(TightSpacing);
        }
    }

    /// <summary>Verifies that adding a child puts it in the card and makes the card its parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_PutsTheChildInTheCard()
    {
        using var card = new Card();
        var title = new Label { Text = "Title" };

        card.Add(title);

        using (Assert.Multiple())
        {
            await Assert.That(card.Children.Count).IsEqualTo(1);
            await Assert.That(title.Parent).IsSameReferenceAs(card);
        }
    }

    /// <summary>Verifies that whatever is added and removed, the card's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Card())).IsTrue();

    /// <summary>Verifies that input never leaves a child detached from the card.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryChildInTheCard() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Card(),
            static card => card.Children.All(child => ReferenceEquals(child.Parent, card)))).IsTrue();
}
