// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the scroll bar of every control that scrolls can be dragged, paged and pointed at.</summary>
public sealed class ElementScrollBarsTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>Past the bottom of the window.</summary>
    private const int FarDown = Side * 10;

    /// <summary>A scroll too small to see.</summary>
    private const double Still = 0.01;

    /// <summary>The size of a form inside another that scrolls.</summary>
    private const double Inner = 120;

    /// <summary>Verifies that dragging the thumb scrolls from one end to the other, follows a pointer that left the bar, and chooses nothing.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TreeView))]
    [Arguments(nameof(TileView))]
    [Arguments(nameof(ScrollView))]
    public async Task DraggingTheThumb_Scrolls(string kind)
    {
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);
        var bar = BarOf(driver, element);
        var thumb = bar.Thumb(driver.Host.Look);
        var x = Middle(thumb.X, thumb.Width);
        var y = Middle(thumb.Y, thumb.Height);

        var taken = driver.Down(x, y);
        _ = driver.Move(x, y);
        var held = ScrolledElements.ScrollOf(element);
        _ = driver.Move(1, FarDown);
        var end = ScrolledElements.ScrollOf(element);
        _ = driver.Move(1, 0);
        var start = ScrolledElements.ScrollOf(element);
        _ = driver.Move(x, Side >> 1);
        _ = driver.Up(x, Side >> 1);
        var left = ScrolledElements.ScrollOf(element);
        _ = driver.Move(1, FarDown);

        await Assert.That(taken).IsTrue();
        await Assert.That(held).IsEqualTo(0).Within(1);
        await Assert.That(end).IsEqualTo(bar.Most).Within(Still);
        await Assert.That(bar.Most).IsGreaterThan(Side);
        await Assert.That(start).IsEqualTo(0);
        await Assert.That(left).IsBetween(1, bar.Most - 1);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsEqualTo(left);
        await Assert.That(ScrolledElements.ChosenIn(element)).IsEqualTo(-1);
    }

    /// <summary>Verifies that a press on the track scrolls a page towards it, and holding it drags nothing.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TreeView))]
    [Arguments(nameof(TileView))]
    [Arguments(nameof(ScrollView))]
    public async Task PressingTheTrack_ScrollsAPage(string kind)
    {
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);
        var bar = BarOf(driver, element);
        var track = bar.Track.Bounds;
        var x = Middle(track.X, track.Width);

        _ = driver.Down(x, track.Bottom - 1);
        _ = driver.Move(x, track.Y);
        _ = driver.Up(x, track.Y);
        var down = ScrolledElements.ScrollOf(element);
        driver.ClickAt(x, track.Y + 1);

        await Assert.That(down).IsEqualTo(bar.Track.Shown).Within(Still);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsEqualTo(0);
        await Assert.That(ScrolledElements.ChosenIn(element)).IsEqualTo(-1);
    }

    /// <summary>Verifies that pointing at a bar lights it and no row, holding it presses it, and leaving it puts it out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointingAtABar_LightsItAndNoRow()
    {
        var list = (ListView)ScrolledElements.Make(nameof(ListView));
        using var driver = new ElementDriver(list, Side, Side);
        var track = BarOf(driver, list).Track.Bounds;
        var x = Middle(track.X, track.Width);
        _ = driver.Move(1 + 1, Side >> 1);
        var row = list.HoverRow;

        var changed = driver.Move(x, track.Y + 1);
        var again = driver.Move(x, track.Y + 1);
        var onBar = StateOf(driver, list);
        var rowOnBar = list.HoverRow;
        _ = driver.Down(x, track.Y + 1);
        var held = StateOf(driver, list);
        _ = driver.Up(x, track.Y + 1);
        _ = driver.Move(1 + 1, Side >> 1);
        var off = StateOf(driver, list);
        _ = driver.Move(x, track.Y + 1);
        _ = driver.Leave();

        await Assert.That(row).IsGreaterThanOrEqualTo(0);
        await Assert.That(changed).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(onBar).IsEqualTo(ControlState.Hovered);
        await Assert.That(rowOnBar).IsEqualTo(-1);
        await Assert.That(held).IsEqualTo(ControlState.Pressed);
        await Assert.That(off).IsEqualTo(ControlState.None);
        await Assert.That(StateOf(driver, list)).IsEqualTo(ControlState.None);
    }

    /// <summary>Verifies that a held bar lets go when the press is cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancelledPress_LetsGoOfTheThumb()
    {
        var tiles = (TileView)ScrolledElements.Make(nameof(TileView));
        using var driver = new ElementDriver(tiles, Side, Side);
        var thumb = BarOf(driver, tiles).Thumb(driver.Host.Look);
        _ = driver.Down(thumb.X + 1, thumb.Y + 1);

        _ = driver.Send(WindowEventKind.PointerCancelled, 0, 0, 0, KeyModifiers.None);
        _ = driver.Move(thumb.X + 1, Side - 1);

        await Assert.That(tiles.RowViewState.Scroll).IsEqualTo(0);
        await Assert.That(driver.Host.HeldBar).IsNull();
    }

    /// <summary>Verifies that a view wider than its box scrolls across by its other bar, and all the way down past it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollView_ScrollsBothWays()
    {
        var view = (ScrollView)ScrolledElements.Make(nameof(ScrollView));
        view.Add(new Button { Text = new('W', Side) });
        using var driver = new ElementDriver(view, Side, Side);
        var across = BarOf(driver, view, Orientation.Horizontal);
        var thumb = across.Thumb(driver.Host.Look);

        _ = driver.Down(thumb.X + 1, thumb.Y + 1);
        _ = driver.Move(FarDown, 0);
        _ = driver.Up(FarDown, 0);
        var most = view.ScrollAcross;
        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(-FarDown);

        await Assert.That(most).IsEqualTo(across.Most).Within(Still);
        await Assert.That(most).IsGreaterThan(0);
        await Assert.That(view.Scroll).IsEqualTo(BarOf(driver, view).Most).Within(Still);
    }

    /// <summary>Verifies that in a list inside a scrolled form, each bar scrolls its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NestedViews_EachScrollByTheirOwnBar()
    {
        var list = (ListView)ScrolledElements.Make(nameof(ListView));
        list.Grow = 0;
        list.Height = Inner;
        var form = new ScrollView { Grow = 1 };
        form.Add(list);
        for (var i = 0; i < ScrolledElements.Count; i++)
        {
            form.Add(new Button { Text = "Choose" });
        }

        using var driver = new ElementDriver(form, Side, Side);
        Page(driver, BarOf(driver, list).Track.Bounds);
        var inner = new Scrolls(list.Scroll, form.Scroll);
        Page(driver, BarOf(driver, form).Track.Bounds);

        await Assert.That(inner.List).IsGreaterThan(0);
        await Assert.That(inner.Form).IsEqualTo(0);
        await Assert.That(list.Scroll).IsEqualTo(inner.List);
        await Assert.That(form.Scroll).IsGreaterThan(0);
    }

    /// <summary>Verifies that a press goes to the row where there is no bar to press: one that is hidden, or a list that fits.</summary>
    /// <param name="visibility">When the bar shows.</param>
    /// <param name="fits">Whether every row fits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ScrollBarVisibility.Hidden, false)]
    [Arguments(ScrollBarVisibility.Always, true)]
    [Arguments(ScrollBarVisibility.Auto, true)]
    public async Task WithoutABarToPress_TheRowIsChosen(ScrollBarVisibility visibility, bool fits)
    {
        var list = (ListView)ScrolledElements.Make(nameof(ListView));
        list.BarVisibility = visibility;
        list.Items = fits ? ["One"] : list.Items;
        using var driver = new ElementDriver(list, Side, Side);
        var track = BarOf(driver, list).Track.Bounds;

        driver.ClickAt(Middle(track.X, track.Width), track.Y + 1);

        await Assert.That(list.SelectedIndex).IsEqualTo(0);
        await Assert.That(list.Scroll).IsEqualTo(0);
    }

    /// <summary>Verifies that the bar of a disabled list does nothing, and one disabled while its thumb is held stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledList_DoesNotScroll()
    {
        var list = (ListView)ScrolledElements.Make(nameof(ListView));
        using var driver = new ElementDriver(list, Side, Side);
        var thumb = BarOf(driver, list).Thumb(driver.Host.Look);
        _ = driver.Down(thumb.X + 1, thumb.Y + 1);
        list.IsEnabled = false;

        _ = driver.Move(thumb.X + 1, Side - 1);
        _ = driver.Up(thumb.X + 1, Side - 1);
        Page(driver, BarOf(driver, list).Track.Bounds);

        await Assert.That(list.Scroll).IsEqualTo(0);
    }

    /// <summary>Verifies that only a scrolled view has a bar across, and a control that does not scroll has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_GivesOnlyTheBarsThereAre()
    {
        var list = (ListView)ScrolledElements.Make(nameof(ListView));
        using var driver = new ElementDriver(list, Side, Side);
        var look = driver.Host.Look;

        await Assert.That(ElementScrollBars.Of(look, list, Orientation.Horizontal)).IsNull();
        await Assert.That(ElementScrollBars.Of(look, new Table(), Orientation.Horizontal)).IsNull();
        await Assert.That(ElementScrollBars.Of(look, new Button(), Orientation.Vertical)).IsNull();
        await Assert.That(ElementScrollBars.Of(look, new ListView(), Orientation.Vertical)!.Value.Span.Length).IsEqualTo(1);
    }

    /// <summary>Verifies that a menu taller than its window scrolls by its bar without choosing an item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongMenu_ScrollsByItsBar()
    {
        var menu = new Menu();
        for (var i = 0; i < ScrolledElements.Count; i++)
        {
            menu.Add(new MenuItem { Text = "Item" });
        }

        using var driver = new ElementDriver(new Column(), Side, Side);
        driver.Host.ShowMenu(menu, 1, 1);
        driver.Paint();
        var open = driver.Host.Menus[0];
        var area = ElementMenus.RowsArea(driver.Host.Look, open);
        var most = open.Extent - area.Height;
        var x = area.Right + 1;

        _ = driver.Down(x, area.Y + 1);
        var held = open.BarPress;
        driver.Paint();
        _ = driver.Move(1, FarDown);
        var end = open.Scroll;
        _ = driver.Up(1, FarDown);
        _ = driver.Up(1, FarDown);
        driver.ClickAt(x, area.Y + 1);
        var paged = open.Scroll;
        _ = driver.Down(x, area.Y + 1);
        _ = driver.Move(1, FarDown);
        driver.Paint();

        await Assert.That(held?.ThumbGrab).IsNotNull();
        await Assert.That(end).IsEqualTo(most).Within(Still);
        await Assert.That(paged).IsEqualTo(most - area.Height).Within(Still);
        await Assert.That(open.Scroll).IsLessThan(paged);
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
    }

    /// <summary>Presses the end of a track.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="track">The track.</param>
    private static void Page(ElementDriver driver, in LayoutRect track)
    {
        driver.ClickAt(Middle(track.X, track.Width), track.Bottom - 1);
        driver.Layout();
    }

    /// <summary>Gets a control's bar down.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="element">The control.</param>
    /// <returns>The bar.</returns>
    private static ElementScrollBar BarOf(ElementDriver driver, IElement element) => BarOf(driver, element, Orientation.Vertical);

    /// <summary>Gets one of a control's bars.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="element">The control.</param>
    /// <param name="axis">Which bar.</param>
    /// <returns>The bar.</returns>
    private static ElementScrollBar BarOf(ElementDriver driver, IElement element, Orientation axis) => ElementScrollBars.Of(driver.Host.Look, element, axis)!.Value;

    /// <summary>Gets the state a list's bar is drawn in.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="list">The list.</param>
    /// <returns>The state.</returns>
    private static ControlState StateOf(ElementDriver driver, ListView list) => ElementScrollBars.StateOf(driver.Host, list, Orientation.Vertical);

    /// <summary>Gets the middle of a side.</summary>
    /// <param name="start">Where it starts.</param>
    /// <param name="length">Its length.</param>
    /// <returns>The middle.</returns>
    private static double Middle(double start, double length) => start + (length / (1 + 1));

    /// <summary>How far a list and the form around it are scrolled.</summary>
    /// <param name="List">The list's scroll.</param>
    /// <param name="Form">The form's scroll.</param>
    private readonly record struct Scrolls(double List, double Form);
}
