// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the keys that close the tab shown: Control+W and Control+F4 ask a closable tab to close and leave the rest alone.</summary>
public sealed class TabCloseKeysTests
{
    /// <summary>The width and height of the window the tabs are in.</summary>
    private const int Side = 240;

    /// <summary>Checks both keys signal a close request for the tab shown.</summary>
    /// <param name="key">The key pressed with Control.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.W)]
    [Arguments(Key.F4)]
    public async Task ControlKeys_AskTheTabShownToClose(Key key)
    {
        var tabs = new TabView();
        var first = new TabPage { Header = "First", IsClosable = true };
        var second = new TabPage { Header = "Second", IsClosable = true };
        tabs.Add(first);
        tabs.Add(second);
        tabs.Choose(1);
        using var driver = new ElementDriver(tabs, Side, Side);
        var closed = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(closed.Add);

        var taken = driver.Key(key, KeyModifiers.Control);

        await Assert.That(taken).IsTrue();
        await Assert.That(closed).IsEquivalentTo([second]);
    }

    /// <summary>Checks a tab that cannot be closed leaves the keys to the window.</summary>
    /// <param name="key">The key pressed with Control.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.W)]
    [Arguments(Key.F4)]
    public async Task ControlKeys_LeaveATabThatCannotCloseAlone(Key key)
    {
        var tabs = new TabView();
        tabs.Add(new TabPage { Header = "Pinned", IsClosable = false });
        using var driver = new ElementDriver(tabs, Side, Side);
        var closed = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(closed.Add);

        var taken = driver.Key(key, KeyModifiers.Control);

        await Assert.That(taken).IsFalse();
        await Assert.That(closed).IsEmpty();
    }

    /// <summary>Checks the keys with another modifier, and a window with no tabs, are left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKeysAndWindowsWithoutTabs_AreLeftAlone()
    {
        var tabs = new TabView();
        tabs.Add(new TabPage { Header = "Only", IsClosable = true });
        using var driver = new ElementDriver(tabs, Side, Side);
        var closed = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(closed.Add);
        using var bare = new ElementDriver(new Label { Text = "No tabs" }, Side, Side);

        var shifted = driver.Key(Key.W, KeyModifiers.Control | KeyModifiers.Shift);
        var plain = driver.Key(Key.W);
        var untabbed = bare.Key(Key.W, KeyModifiers.Control);

        await Assert.That(shifted).IsFalse();
        await Assert.That(plain).IsFalse();
        await Assert.That(untabbed).IsFalse();
        await Assert.That(closed).IsEmpty();
    }

    /// <summary>Checks both close keys are listed with the other tab keys, so a window's key table can change them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseKeys_AreListedAmongTheControlActions()
    {
        var found = new List<string>();
        foreach (var action in HyperPresentation.Controls.KeyBindings.ControlKeyActions.All)
        {
            if (action.Id.StartsWith("controls.closeTab", StringComparison.Ordinal))
            {
                found.Add(action.Id);
            }
        }

        await Assert.That(found).IsEquivalentTo(["controls.closeTab", "controls.closeTabFunction"]);
    }
}
