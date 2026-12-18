// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a row of dialog buttons puts the default button on the side the order says and shares one width between its buttons.</summary>
public sealed class DialogButtonsMemberTests
{
    /// <summary>The window's width.</summary>
    private const int ViewWidth = 600;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 200;

    /// <summary>The longest button text the fuzz test makes.</summary>
    private const int LongestText = 20;

    /// <summary>The most buttons the fuzz test makes.</summary>
    private const int MostButtons = 5;

    /// <summary>The rounding allowed between widths, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that the order reads back both ways.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Order_ReadsBackBothWays()
    {
        using var buttons = new DialogButtons { Order = DialogButtonOrder.AffirmativeLast };
        var last = buttons.Order;

        buttons.Order = DialogButtonOrder.AffirmativeFirst;

        using (Assert.Multiple())
        {
            await Assert.That(last).IsEqualTo(DialogButtonOrder.AffirmativeLast);
            await Assert.That(buttons.Order).IsEqualTo(DialogButtonOrder.AffirmativeFirst);
        }
    }

    /// <summary>Verifies that the default button comes first or last in the row as the order says.</summary>
    /// <param name="order">The order of the buttons.</param>
    /// <param name="defaultComesFirst">Whether the default button is expected left of the other.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DialogButtonOrder.AffirmativeFirst, true)]
    [Arguments(DialogButtonOrder.AffirmativeLast, false)]
    public async Task Layout_PutsTheDefaultButtonOnTheSideTheOrderSays(DialogButtonOrder order, bool defaultComesFirst)
    {
        using var buttons = new DialogButtons { Order = order };
        var save = new Button { Text = "Save", IsDefault = true };
        var cancel = new Button { Text = "Cancel" };
        buttons.Add(save);
        buttons.Add(cancel);

        using var driver = new ElementDriver(buttons, ViewWidth, ViewHeight);

        await Assert.That(save.Bounds.X < cancel.Bounds.X).IsEqualTo(defaultComesFirst);
    }

    /// <summary>Verifies that buttons with any texts and either order get one width between them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTexts_GiveEveryButtonTheSameWidth()
    {
        var cases = 0;
        Gen.Select(Gen.Int[1, LongestText].Array[2, MostButtons], Gen.Enum<DialogButtonOrder>()).Sample(
            (lengths, order) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var buttons = new DialogButtons { Order = order };
                foreach (var length in lengths)
                {
                    buttons.Add(new Button { Text = new('m', length) });
                }

                using var driver = new ElementDriver(buttons, ViewWidth, ViewHeight);
                var first = buttons.Children[0].Bounds.Width;
                return buttons.Children.All(button => Math.Abs(button.Bounds.Width - first) <= Rounding);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that whatever is added and removed, the row's buttons are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheButtonsInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new DialogButtons())).IsTrue();

    /// <summary>Verifies that input never changes the order or detaches a button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheOrderAndButtons() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new DialogButtons { Order = DialogButtonOrder.AffirmativeLast },
            static buttons => buttons.Order == DialogButtonOrder.AffirmativeLast && buttons.Children.All(child => ReferenceEquals(child.Parent, buttons)))).IsTrue();
}
