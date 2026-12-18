// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the value behaviour of the application menu's names: equality over every part, copying with a change, text and deconstruction.</summary>
public sealed class NativeAppMenuTests
{
    /// <summary>The name of the hide others item.</summary>
    private const string HideOthersName = "Hide Others";

    /// <summary>The name of the show all item.</summary>
    private const string ShowAllName = "Show All";

    /// <summary>Verifies that a copy is equal and a change to any one part makes it different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_CoversEveryPart()
    {
        var menu = new NativeAppMenu("Hide", HideOthersName, ShowAllName, "Quit");
        NativeAppMenu[] changed =
        [
            menu with { Hide = "H" },
            menu with { HideOthers = "HO" },
            menu with { ShowAll = "SA" },
            menu with { Quit = "Q" },
            menu with { About = "A" },
            menu with { Services = "S" },
            menu with { Window = "W" },
            menu with { Minimize = "M" },
            menu with { Zoom = "Z" },
            menu with { BringAllToFront = "B" },
        ];

        await Assert.That(menu == (menu with { })).IsTrue();
        await Assert.That(menu.Equals((object)(menu with { }))).IsTrue();
        await Assert.That(menu.GetHashCode()).IsEqualTo((menu with { }).GetHashCode());
        await Assert.That(Array.TrueForAll(changed, other => other != menu && !other.Equals(menu))).IsTrue();
        await Assert.That(menu.Equals(new object())).IsFalse();
    }

    /// <summary>Verifies the words a menu has when the app gives none for the standard entries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StandardEntries_HaveWordsByDefault()
    {
        var menu = new NativeAppMenu("Hide", HideOthersName, ShowAllName, "Quit");

        using (Assert.Multiple())
        {
            await Assert.That(menu.About).IsEqualTo("About");
            await Assert.That(menu.Services).IsEqualTo("Services");
            await Assert.That(menu.Window).IsEqualTo("Window");
            await Assert.That(menu.Minimize).IsEqualTo("Minimize");
            await Assert.That(menu.Zoom).IsEqualTo("Zoom");
            await Assert.That(menu.BringAllToFront).IsEqualTo("Bring All to Front");
        }
    }

    /// <summary>Verifies the text and the parts of the names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToStringAndDeconstruct_ShowTheParts()
    {
        var menu = new NativeAppMenu("Hide", HideOthersName, ShowAllName, "Quit");

        var (hide, hideOthers, showAll, quit) = menu;

        await Assert.That(menu.ToString()).Contains("Quit");
        await Assert.That(hide).IsEqualTo("Hide");
        await Assert.That(hideOthers).IsEqualTo(HideOthersName);
        await Assert.That(showAll).IsEqualTo(ShowAllName);
        await Assert.That(quit).IsEqualTo("Quit");
    }
}
