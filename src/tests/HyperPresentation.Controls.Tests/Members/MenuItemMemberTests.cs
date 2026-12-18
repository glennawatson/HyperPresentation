// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a menu item turns over when checkable, keeps one choice in a group, and ignores headings, separators and parents.</summary>
public sealed class MenuItemMemberTests
{
    /// <summary>The number of items in the group fuzz test.</summary>
    private const int Choices = 4;

    /// <summary>The most clicks in one fuzz case.</summary>
    private const int MostClicks = 16;

    /// <summary>The group name in the tests.</summary>
    private const string Sort = "sort";

    /// <summary>Verifies that the access key is read from the text, and the text shown has no marker.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_WithAnAccessMarker_ShowsTheTextWithoutIt()
    {
        using var item = new MenuItem { Text = "Save _as" };

        await Assert.That(item.Access.Shown).IsEqualTo("Save as");
    }

    /// <summary>Verifies that clicking a checkable item turns it over and signals the state, and code setting it signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_ACheckableItem_TurnsItOverAndSignals()
    {
        using var item = new MenuItem { IsCheckable = true };
        var seen = new List<bool>();
        using var watch = item.IsCheckedChanged.SubscribeSafe(seen.Add);

        item.IsChecked = true;
        item.Click();
        item.Click();

        await Assert.That(seen).IsEquivalentTo([false, true]);
    }

    /// <summary>Verifies that clicking a plain item signals a click and changes no tick.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_APlainItem_SignalsAClickAndNoTick()
    {
        using var item = new MenuItem { Text = "Open" };
        var clicks = 0;
        using var watch = item.Clicked.SubscribeSafe(_ => clicks++);

        item.Click();

        using (Assert.Multiple())
        {
            await Assert.That(clicks).IsEqualTo(1);
            await Assert.That(item.IsChecked).IsFalse();
        }
    }

    /// <summary>Verifies that an item that is disabled, a heading, a separator or a parent of a submenu is not chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_ThatCannotBeChosen_SignalsNothing()
    {
        using var disabled = new MenuItem { IsEnabled = false };
        using var heading = new MenuItem { IsHeading = true };
        using var separator = new MenuItem { IsSeparator = true };
        using var parent = new MenuItem();
        parent.Add(new MenuItem { Text = "Child" });
        var clicks = 0;
        using var first = disabled.Clicked.SubscribeSafe(_ => clicks++);
        using var second = heading.Clicked.SubscribeSafe(_ => clicks++);
        using var third = separator.Clicked.SubscribeSafe(_ => clicks++);
        using var fourth = parent.Clicked.SubscribeSafe(_ => clicks++);

        disabled.Click();
        heading.Click();
        separator.Click();
        parent.Click();

        using (Assert.Multiple())
        {
            await Assert.That(clicks).IsEqualTo(0);
            await Assert.That(parent.HasSubmenu).IsTrue();
        }
    }

    /// <summary>Verifies that a click on an item tells the menu that holds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_TellsTheMenuThatHoldsTheItem()
    {
        using var menu = new MenuItem { Text = "File" };
        var open = new MenuItem { Text = "Open" };
        menu.Add(open);
        var chosen = new List<IElement>();
        using var watch = menu.ItemClicked.SubscribeSafe(chosen.Add);

        open.Click();

        await Assert.That(chosen.Count == 1 && ReferenceEquals(chosen[0], open)).IsTrue();
    }

    /// <summary>Verifies that after clicks on the items of a group in any order, only the last one clicked while enabled is ticked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClicksInAGroup_LeaveOnlyTheLastEnabledChoiceTicked()
    {
        var click = Gen.Select(Gen.Int[0, Choices - 1], Gen.Bool, static (pick, enabled) => new Click(pick, enabled));
        var cases = 0;
        click.Array[0, MostClicks].Sample(
            clicks =>
            {
                _ = Interlocked.Increment(ref cases);
                using var menu = new MenuItem();
                var items = new MenuItem[Choices];
                for (var index = 0; index < Choices; index++)
                {
                    items[index] = new() { Text = $"Sort {index}", Group = Sort };
                    menu.Add(items[index]);
                }

                var expected = -1;
                foreach (var click in clicks)
                {
                    items[click.Pick].IsEnabled = click.Enabled;
                    items[click.Pick].Click();
                    expected = click.Enabled ? click.Pick : expected;
                    if (items.Where((item, index) => item.IsChecked != (index == expected)).Any())
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks on a menu bar and its menus never leave two items of one group ticked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverTicksTwoItemsOfAGroup() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () =>
            {
                var menu = new MenuItem { Text = "View" };
                for (var index = 0; index < Choices; index++)
                {
                    menu.Add(new MenuItem { Text = $"Sort {index}", Group = Sort });
                }

                return menu;
            },
            static menu => menu.Children.OfType<MenuItem>().Count(static item => item.Group == Sort && item.IsChecked) <= 1)).IsTrue();

    /// <summary>One click: which item, and whether it is enabled when clicked.</summary>
    /// <param name="Pick">Which item.</param>
    /// <param name="Enabled">Whether the item is enabled when it is clicked.</param>
    private sealed record Click(int Pick, bool Enabled);
}
