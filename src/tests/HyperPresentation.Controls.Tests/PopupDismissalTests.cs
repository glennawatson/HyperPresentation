// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a popover says why it closed.</summary>
public sealed class PopupDismissalTests
{
    /// <summary>The ways a popup is closed.</summary>
    private const int Ways = 4;

    /// <summary>Verifies Escape, a press outside and code each give their own reason, and Closed still signals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EachWayOfClosing_GivesItsReason()
    {
        var reasons = new List<PopupDismissal>();
        var closed = 0;
        var anchor = new Button { Text = "Anchor" };
        var column = new Column();
        column.Add(anchor);
        using var driver = new ElementDriver(column);
        var popover = new Popover();
        popover.Add(new Label { Text = "More" });
        using var watching = popover.Dismissed.SubscribeSafe(reasons.Add);
        using var counting = popover.Closed.SubscribeSafe(_ => closed++);

        driver.Host.ShowPopover(popover, anchor);
        _ = driver.Key(Key.Escape);
        driver.Host.ShowPopover(popover, anchor);
        _ = driver.Down(driver.Host.Viewport.Width - 1, driver.Host.Viewport.Height - 1);
        driver.Host.ShowPopover(popover, anchor);
        driver.Host.ClosePopup();
        driver.Host.ShowPopover(popover, anchor);
        driver.Host.CloseAllPopups(PopupDismissal.Escape);

        await Assert.That(reasons).IsEquivalentTo([PopupDismissal.Escape, PopupDismissal.OutsidePress, PopupDismissal.Closed, PopupDismissal.Escape]);
        await Assert.That(closed).IsEqualTo(Ways);
    }

    /// <summary>Fuzzes ways of closing in any order: each close is told once, with the reason it was made for.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyWays_GiveTheirReasons() =>
        Gen.Int[0, Ways - 1].Array[0, Ways * Ways].Sample(
            static ways =>
            {
                var anchor = new Button { Text = "Anchor" };
                var column = new Column();
                column.Add(anchor);
                using var driver = new ElementDriver(column);
                var popover = new Popover();
                popover.Add(new Label { Text = "More" });
                var reasons = new List<PopupDismissal>();
                using var watching = popover.Dismissed.SubscribeSafe(reasons.Add);
                var expected = new List<PopupDismissal>();
                foreach (var way in ways)
                {
                    driver.Host.ShowPopover(popover, anchor);
                    expected.Add(Close(driver, way));
                }

                return reasons.SequenceEqual(expected);
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Closes the open popup one way.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="way">Which way.</param>
    /// <returns>The reason the way gives.</returns>
    private static PopupDismissal Close(ElementDriver driver, int way)
    {
        switch (way)
        {
            case 0:
            {
                _ = driver.Key(Key.Escape);
                return PopupDismissal.Escape;
            }

            case 1:
            {
                _ = driver.Down(driver.Host.Viewport.Width - 1, driver.Host.Viewport.Height - 1);
                return PopupDismissal.OutsidePress;
            }

            case 1 + 1:
            {
                driver.Host.ClosePopup();
                return PopupDismissal.Closed;
            }

            default:
            {
                driver.Host.CloseAllPopups(PopupDismissal.Escape);
                return PopupDismissal.Escape;
            }
        }
    }
}
