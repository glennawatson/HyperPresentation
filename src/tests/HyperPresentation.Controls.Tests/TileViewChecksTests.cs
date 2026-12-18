// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Verifies that tile views check tiles: their state, the pointer and keys, the replacing of the tiles, painting and accessibility.</summary>
public sealed class TileViewChecksTests
{
    /// <summary>The third tile.</summary>
    private const int Third = 2;

    /// <summary>The fourth tile.</summary>
    private const int Fourth = 3;

    /// <summary>A tile well in view.</summary>
    private const int Middle = 4;

    /// <summary>The pixels scrolled in the tests that scroll.</summary>
    private const double Scrolled = 30;

    /// <summary>The checks the replacement tests make.</summary>
    private static readonly int[] Checks = [1, 5, 9];

    /// <summary>The checks that are left when the tiles past the sixth are gone.</summary>
    private static readonly int[] Kept = [1, 5];

    /// <summary>Verifies that tiles have no check boxes and refuse checks until the view is switched on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewView_IsNotCheckable()
    {
        var changes = new List<IReadOnlyList<int>>();
        using var view = new TileView { Tiles = CheckableTiles.Make(CheckableTiles.Count, 0), SelectedIndex = 1 };
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(changes.Add);

        view.Toggle(1);
        view.ToggleCurrent();
        view.CheckRange(0, Third);

        await Assert.That(view.IsMultiSelect).IsFalse();
        await Assert.That(view.CheckedIndices).IsEmpty();
        await Assert.That(view.CheckAnchor).IsEqualTo(-1);
        await Assert.That(changes).IsEmpty();
    }

    /// <summary>Verifies that turning a check over signals the sorted checked tiles, and a view that cannot be used or a tile that is not there changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_TurnsTheCheckOverAndSignals()
    {
        var changes = new List<int[]>();
        using var view = new TileView { Tiles = CheckableTiles.Make(CheckableTiles.Count, 0), IsMultiSelect = true, SelectedIndex = Third };
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(checks => changes.Add([.. checks]));

        view.Toggle(Fourth);
        view.Toggle(1);
        view.ToggleCurrent();
        view.Toggle(Fourth);
        view.Toggle(-1);
        view.Toggle(CheckableTiles.Count);
        view.IsEnabled = false;
        view.Toggle(0);

        await Assert.That(changes.Count).IsEqualTo(Fourth + 1);
        await Assert.That(changes[0]).IsEquivalentTo([Fourth]);
        await Assert.That(changes[1]).IsEquivalentTo([1, Fourth]);
        await Assert.That(changes[Third]).IsEquivalentTo([1, Third, Fourth]);
        await Assert.That(changes[Fourth]).IsEquivalentTo([1, Third]);
        await Assert.That(view.IsChecked(1)).IsTrue();
        await Assert.That(view.IsChecked(Fourth)).IsFalse();
        await Assert.That(view.CheckAnchor).IsEqualTo(Fourth);
    }

    /// <summary>Verifies that checks set from code signal nothing, keep only tiles that are there, and none clears them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckedIndices_SetFromCode_SignalsNothing()
    {
        var changes = 0;
        using var view = new TileView { Tiles = CheckableTiles.Make(CheckableTiles.Count, 0), IsMultiSelect = true };
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(_ => changes++);

        view.CheckedIndices = [Third, 1, Third, -1, CheckableTiles.Count];
        var kept = view.CheckedIndices;
        view.CheckedIndices = null!;

        await Assert.That(kept).IsEquivalentTo([1, Third]);
        await Assert.That(view.CheckedIndices).IsEmpty();
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Verifies that a range is checked in either direction, signals only when it adds a check, and starts the next range where it started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckRange_ChecksInclusivelyInEitherDirection()
    {
        var changes = 0;
        using var view = new TileView { Tiles = CheckableTiles.Make(CheckableTiles.Count, 0), IsMultiSelect = true };
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(_ => changes++);

        view.CheckRange(Fourth, 1);
        var backwards = view.CheckedIndices;
        view.CheckRange(Third, Fourth);
        view.CheckRange(Middle, CheckableTiles.Count);
        view.CheckRange(-1, 0);

        await Assert.That(backwards).IsEquivalentTo([1, Third, Fourth]);
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(view.CheckAnchor).IsEqualTo(Third);
    }

    /// <summary>Verifies that a click on a check box turns its check over and makes the tile current, and a click on the tile's body only makes it current.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_OnTheBox_TurnsTheCheckOver()
    {
        using var tiles = new CheckableTiles();
        var changes = new List<int[]>();
        using var watch = tiles.View.CheckedIndicesChanged.SubscribeSafe(checks => changes.Add([.. checks]));

        tiles.ClickBody(1, KeyModifiers.None);
        var bodyChecks = tiles.View.CheckedIndices.Count;
        var bodyCurrent = tiles.View.SelectedIndex;
        tiles.ClickBox(Third, KeyModifiers.None);
        tiles.ClickBox(Third, KeyModifiers.None);
        tiles.ClickBox(Fourth, KeyModifiers.None);

        await Assert.That(bodyChecks).IsEqualTo(0);
        await Assert.That(bodyCurrent).IsEqualTo(1);
        await Assert.That(changes.Count).IsEqualTo(Fourth);
        await Assert.That(changes[0]).IsEquivalentTo([Third]);
        await Assert.That(changes[1]).IsEmpty();
        await Assert.That(tiles.View.CheckedIndices).IsEquivalentTo([Fourth]);
        await Assert.That(tiles.View.SelectedIndex).IsEqualTo(Fourth);
    }

    /// <summary>Verifies that a click on a view without check boxes never checks, even where a box would be.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_WithoutCheckBoxes_ChecksNothing()
    {
        using var tiles = new CheckableTiles(false);

        tiles.ClickBox(1, KeyModifiers.None);
        tiles.ClickBox(Third, KeyModifiers.Shift);
        _ = tiles.Press(Key.Space, KeyModifiers.None);

        await Assert.That(tiles.View.CheckedIndices).IsEmpty();
        await Assert.That(tiles.View.SelectedIndex).IsEqualTo(Third);
    }

    /// <summary>Verifies that a click with Shift checks every tile from the last one turned over, forwards or backwards, and from the current tile when none was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShiftClick_ChecksARange()
    {
        using var tiles = new CheckableTiles();

        tiles.ClickBody(1, KeyModifiers.None);
        tiles.ClickBody(Third, KeyModifiers.Shift);
        var fromCurrent = tiles.View.CheckedIndices;
        tiles.ClickBox(Fourth, KeyModifiers.None);
        tiles.ClickBox(1, KeyModifiers.Shift);
        var backwards = tiles.View.CheckedIndices;
        tiles.ClickBody(Middle, KeyModifiers.Shift);

        await Assert.That(fromCurrent).IsEquivalentTo([1, Third]);
        await Assert.That(backwards).IsEquivalentTo([1, Third, Fourth]);
        await Assert.That(tiles.View.CheckedIndices).IsEquivalentTo([1, Third, Fourth, Middle]);
        await Assert.That(tiles.View.SelectedIndex).IsEqualTo(Middle);
    }

    /// <summary>Verifies that Space turns the current tile's check over, Shift with Space checks the range, and Space with no current tile is not used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_TurnsTheCurrentCheckOver()
    {
        using var tiles = new CheckableTiles();

        var none = tiles.Press(Key.Space, KeyModifiers.None);
        tiles.View.Choose(1);
        var first = tiles.Press(Key.Space, KeyModifiers.None);
        var checkedFirst = tiles.View.CheckedIndices;
        tiles.View.Choose(Third);
        var range = tiles.Press(Key.Space, KeyModifiers.Shift);
        var checkedRange = tiles.View.CheckedIndices;
        var again = tiles.Press(Key.Space, KeyModifiers.None);

        await Assert.That(none).IsFalse();
        await Assert.That(first).IsTrue();
        await Assert.That(range).IsTrue();
        await Assert.That(again).IsTrue();
        await Assert.That(checkedFirst).IsEquivalentTo([1]);
        await Assert.That(checkedRange).IsEquivalentTo([1, Third]);
        await Assert.That(tiles.View.CheckedIndices).IsEquivalentTo([1]);
    }

    /// <summary>Verifies that an arrow with Shift checks the tiles from the last one turned over to the new current tile, and an arrow alone checks nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShiftArrow_ExtendsTheChecks()
    {
        using var tiles = new CheckableTiles();
        tiles.View.Choose(1);

        var plain = tiles.Press(Key.Right, KeyModifiers.None);
        var unchecked_ = tiles.View.CheckedIndices.Count;
        tiles.View.Choose(1);
        var shifted = tiles.Press(Key.Right, KeyModifiers.Shift);
        var fromCurrent = tiles.View.CheckedIndices;
        var more = tiles.Press(Key.Right, KeyModifiers.Shift);

        await Assert.That(plain).IsTrue();
        await Assert.That(unchecked_).IsEqualTo(0);
        await Assert.That(shifted).IsTrue();
        await Assert.That(fromCurrent).IsEquivalentTo([1, Third]);
        await Assert.That(more).IsTrue();
        await Assert.That(tiles.View.CheckedIndices).IsEquivalentTo([1, Third, Fourth]);
    }

    /// <summary>Verifies that the key helper without modifiers acts as a key with none held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyHelper_WithoutModifiers_HoldsNone()
    {
        using var tiles = new CheckableTiles();
        tiles.View.Choose(1);

        var used = ElementRows.Key(tiles.Driver.Host, tiles.View, Key.Space);

        await Assert.That(used).IsTrue();
        await Assert.That(tiles.View.CheckedIndices).IsEquivalentTo([1]);
    }

    /// <summary>Verifies that Space is not used by a view that cannot check, and Enter still opens the current tile of one that can.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_IsLeftAloneWithoutCheckBoxes_AndEnterStillOpens()
    {
        var opened = new List<int>();
        using var plain = new CheckableTiles(false);
        using var checkable = new CheckableTiles();
        using var watch = checkable.View.Activated.SubscribeSafe(opened.Add);
        plain.View.Choose(1);
        checkable.View.Choose(1);

        var space = plain.Press(Key.Space, KeyModifiers.None);
        var enter = checkable.Press(Key.Enter, KeyModifiers.None);

        await Assert.That(space).IsFalse();
        await Assert.That(enter).IsTrue();
        await Assert.That(opened).IsEquivalentTo([1]);
    }

    /// <summary>
    /// Verifies that replacing the tiles with a list of the same length, as each lazily rendered picture arrives, keeps the checks, the
    /// current tile, the scroll and the keyboard, and the checks still turn over after.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacingTheTiles_WithTheSameLength_KeepsTheView()
    {
        using var tiles = new CheckableTiles();
        var view = tiles.View;
        view.CheckedIndices = Checks;
        view.Choose(Middle);
        view.Toggle(Middle);
        view.RowViewState.Scroll = ElementRows.ScrollBy(tiles.Driver.Host, view, Scrolled);
        var scroll = view.RowViewState.Scroll;
        int[] expected = [.. view.CheckedIndices];
        var anchor = view.CheckAnchor;

        for (var pictures = 1; pictures <= CheckableTiles.Count; pictures++)
        {
            view.Tiles = CheckableTiles.Make(CheckableTiles.Count, pictures);
            tiles.Driver.Paint();
        }

        int[] after = [.. view.CheckedIndices];
        var pressed = tiles.Press(Key.Space, KeyModifiers.None);

        await Assert.That(after).IsEquivalentTo(expected);
        await Assert.That(view.SelectedIndex).IsEqualTo(Middle);
        await Assert.That(view.RowViewState.Scroll).IsEqualTo(scroll);
        await Assert.That(view.CheckAnchor).IsEqualTo(anchor);
        await Assert.That(tiles.Driver.Host.Focused).IsSameReferenceAs(view);
        await Assert.That(pressed).IsTrue();
        await Assert.That(view.IsChecked(Middle)).IsFalse();
    }

    /// <summary>Verifies that a shorter list drops the checks and the anchor past its end, a longer one keeps them, and none clears all.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacingTheTiles_WithAnotherLength_DropsChecksPastTheEnd()
    {
        using var tiles = new CheckableTiles();
        var view = tiles.View;
        view.CheckedIndices = Checks;
        view.Toggle(Checks[^1]);

        view.Tiles = CheckableTiles.Make(CheckableTiles.Count + 1, 0);
        int[] longer = [.. view.CheckedIndices];
        view.Tiles = CheckableTiles.Make(Middle + 1 + 1, 0);
        int[] shorter = [.. view.CheckedIndices];
        var anchor = view.CheckAnchor;
        view.Tiles = null!;

        await Assert.That(longer).IsEquivalentTo(Kept);
        await Assert.That(shorter).IsEquivalentTo(Kept);
        await Assert.That(anchor).IsEqualTo(-1);
        await Assert.That(view.CheckedIndices).IsEmpty();
    }

    /// <summary>Verifies that a tile view without check boxes draws none, and one with them draws a box that shows whether the tile is checked and whether the view is enabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Painting_DrawsABoxOnlyWhenCheckable()
    {
        using var plain = new CheckableTiles(false);
        using var checkable = new CheckableTiles();
        checkable.View.Toggle(1);
        plain.Driver.Paint();
        checkable.Driver.Paint();
        var look = checkable.Driver.Host.Look;
        var empty = Centre(look, checkable, 0);
        var ticked = Centre(look, checkable, 1);
        var absent = Centre(look, plain, 1);
        checkable.View.IsEnabled = false;
        checkable.Driver.Paint();
        var disabled = Centre(look, checkable, 1);

        await Assert.That(ticked).IsNotEquivalentTo(empty);
        await Assert.That(absent).IsNotEquivalentTo(ticked);
        await Assert.That(absent).IsNotEquivalentTo(empty);
        await Assert.That(disabled).IsNotEquivalentTo(ticked);
    }

    /// <summary>Verifies that a checkable tile view tells readers the state of its current tile, how many are checked, and a toggle action that works.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_ReportsAndTogglesTheCheck()
    {
        using var tiles = new CheckableTiles();
        using var tree = ElementAccessibility.Attach(tiles.Driver.Host);
        var id = tree.IdOf(tiles.View);
        tiles.View.Choose(1);

        var before = tree.Get(id)!;
        var acted = tree.DoAction(id, 0);
        var after = tree.Get(id)!;
        var plain = new TileView { Tiles = CheckableTiles.Make(1, 0), SelectedIndex = 0 };

        await Assert.That(before.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.None);
        await Assert.That(before.States & AccessibleStates.Selectable).IsEqualTo(AccessibleStates.Selectable);
        await Assert.That(before.Actions).IsEquivalentTo(["toggle"]);
        await Assert.That(acted).IsTrue();
        await Assert.That(after.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
        await Assert.That(after.Name).IsEqualTo("Page 2");
        await Assert.That(ElementKinds.ValueOf(tiles.View)).IsEqualTo(1);
        await Assert.That(ElementKinds.Act(tiles.View)).IsTrue();
        await Assert.That(ElementKinds.ValueOf(plain)).IsNull();
        await Assert.That(ElementKinds.States(plain)).IsEqualTo(AccessibleStates.None);
        await Assert.That(ElementKinds.Actions(plain)).IsNull();
        await Assert.That(ElementKinds.Act(plain)).IsFalse();
    }

    /// <summary>Reads the pixels across the middle of a tile's check box in the last frame, so its outline and what is in it count.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The tiles.</param>
    /// <param name="index">The tile.</param>
    /// <returns>The pixels as 0xAARRGGBB.</returns>
    private static List<uint> Centre(Painting.ControlLook look, CheckableTiles tiles, int index)
    {
        var box = ElementRows.CheckBoxBounds(look, ElementRows.TileBounds(look, tiles.View, index));
        var row = (int)(box.Y + (box.Height / (1 + 1)));
        var pixels = new List<uint>();
        for (var x = (int)box.X; x < box.Right; x++)
        {
            pixels.Add(tiles.Driver.Frame.Pixel(x, row));
        }

        return pixels;
    }
}
