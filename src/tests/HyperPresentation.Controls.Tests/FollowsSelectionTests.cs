// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a view of rows scrolls to a selection the app sets, and stays put otherwise.</summary>
public sealed class FollowsSelectionTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>A point over the first column of rows or tiles.</summary>
    private const int NearLeft = 60;

    /// <summary>The last row.</summary>
    private const int Last = ScrolledElements.Count - 1;

    /// <summary>Verifies that a view scrolls to the row the app selects, leaves a view the user scrolled alone, and follows the next selection.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TreeView))]
    [Arguments(nameof(TileView))]
    public async Task AppSelection_IsScrolledTo(string kind)
    {
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);
        var most = ElementScrollBars.Of(driver.Host.Look, element, Orientation.Vertical)!.Value.Most;

        ScrolledElements.Select(element, Last);
        driver.Paint();
        var end = ScrolledElements.ScrollOf(element);
        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(Side);
        driver.Paint();
        ScrolledElements.Select(element, Last);
        driver.Paint();
        var scrolled = ScrolledElements.ScrollOf(element);
        ScrolledElements.Select(element, Last - 1);
        driver.Paint();

        await Assert.That(end).IsEqualTo(most).Within(1);
        await Assert.That(scrolled).IsEqualTo(0);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsGreaterThan(Side);
    }

    /// <summary>Verifies that a view told not to follow stays where it is, and following again waits for the next selection.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TreeView))]
    [Arguments(nameof(TileView))]
    public async Task TurnedOff_StaysWhereItIs(string kind)
    {
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);

        Follow(element, false);
        ScrolledElements.Select(element, Last);
        driver.Paint();
        var off = ScrolledElements.ScrollOf(element);
        Follow(element, true);
        driver.Paint();
        var on = ScrolledElements.ScrollOf(element);
        ScrolledElements.Select(element, Last - 1);
        driver.Paint();

        await Assert.That(off).IsEqualTo(0);
        await Assert.That(on).IsEqualTo(0);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsGreaterThan(0);
    }

    /// <summary>Verifies that a row the user presses stays under the pointer, even one that shows only in part.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TreeView))]
    [Arguments(nameof(TileView))]
    public async Task PressedRow_DoesNotMove(string kind)
    {
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);

        driver.ClickAt(NearLeft, element.Bounds.Bottom - (1 + 1));
        driver.Paint();

        await Assert.That(ScrolledElements.ChosenIn(element)).IsGreaterThan(0);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsEqualTo(0);
    }

    /// <summary>Verifies that a selection set before the items is taken by the first to arrive, and one taken back is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionBeforeTheItems_WaitsForThem()
    {
        string[] names = ["One", "Two"];
        Tile[] pages = [new("One", null), new("Two", null)];
        string[][] rows = [["One"], ["Two"]];
        var list = new ListView { SelectedIndex = 1 };
        var tiles = new TileView { SelectedIndex = 1 };
        var table = new Table { Columns = ["Name"], SelectedIndex = 1 };
        var forgotten = new ListView { SelectedIndex = 1 };
        var early = list.SelectedIndex;
        var past = new ListView { SelectedIndex = Last };

        list.Items = [];
        list.Items = names;
        tiles.Tiles = pages;
        table.Rows = rows;
        forgotten.SelectedIndex = -1;
        forgotten.Items = names;
        past.Items = names;
        past.Choose(0);
        past.Items = [.. Enumerable.Repeat("More", ScrolledElements.Count)];

        await Assert.That(early).IsEqualTo(-1);
        await Assert.That(list.SelectedIndex).IsEqualTo(1);
        await Assert.That(tiles.SelectedIndex).IsEqualTo(1);
        await Assert.That(table.SelectedIndex).IsEqualTo(1);
        await Assert.That(forgotten.SelectedIndex).IsEqualTo(-1);
        await Assert.That(past.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Turns following on or off.</summary>
    /// <param name="element">The control.</param>
    /// <param name="follows">Whether it follows.</param>
    private static void Follow(IElement element, bool follows)
    {
        if (element is ListView list)
        {
            list.FollowsSelection = follows;
            return;
        }

        ((IRowView)element).FollowsSelection = follows;
    }
}
