// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a menu holds its items in order and tells watchers which element it opened on.</summary>
public sealed class MenuMemberTests
{
    /// <summary>Verifies that a menu lists its items vertically and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsVerticalAndEmpty()
    {
        using var menu = new Menu();

        using (Assert.Multiple())
        {
            await Assert.That(menu.Orientation).IsEqualTo(Orientation.Vertical);
            await Assert.That(menu.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that every watcher is told each element the menu opens on, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignalOpened_TellsWatchersTheTargetsInOrder()
    {
        using var menu = new Menu();
        using var first = new Label { Name = "first" };
        using var second = new Label { Name = "second" };
        var seen = new List<string>();
        using var watch = menu.Opened.SubscribeSafe(target => seen.Add(target.Name));

        menu.SignalOpened(first);
        menu.SignalOpened(second);

        await Assert.That(seen).IsEquivalentTo(["first", "second"]);
    }

    /// <summary>Verifies that disposing a menu, even twice, completes the opened signal once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheOpenedSignal()
    {
        var menu = new Menu();
        var completions = 0;
        using var watch = menu.Opened.SubscribeSafe(static _ => { }, static _ => { }, () => completions += 1);

        menu.Dispose();
        menu.Dispose();

        await Assert.That(completions).IsEqualTo(1);
    }

    /// <summary>Verifies that whatever is added and removed, the menu's items are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheItemsInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Menu())).IsTrue();

    /// <summary>Verifies that input never leaves an item detached from the menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryItemInTheMenu() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Menu(),
            static menu => menu.Children.All(child => ReferenceEquals(child.Parent, menu)))).IsTrue();
}
