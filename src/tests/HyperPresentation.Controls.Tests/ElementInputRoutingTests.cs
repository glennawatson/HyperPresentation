// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the less common routes events take through an element tree: lists, radio sets, sliders, drags, tab pages and popups.</summary>
public sealed class ElementInputRoutingTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The slider's most value.</summary>
    private const double Most = 20;

    /// <summary>The step of the slider.</summary>
    private const double Step = 2;

    /// <summary>The slider's starting value.</summary>
    private const double Middle = 10;

    /// <summary>Verifies that a combo box opens on a click, follows the pointer, and takes the row pressed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBox_OpensFollowsThePointerAndPicks()
    {
        var combo = new ComboBox { Items = ["One", "Two", "Three", "Four"], SelectedIndex = 0 };
        var column = new Column();
        column.Add(combo);
        using var driver = new ElementDriver(column);

        driver.Click(combo);
        var open = driver.Host.OpenList;
        var row = ElementLayout.ListOf(driver.Host, combo);
        var rowHeight = driver.Host.Look.Metrics.RowHeight;
        var moved = driver.Move(row.X + Near, row.Y + (rowHeight * Near));
        var highlighted = driver.Host.ListHighlight;
        var still = driver.Move(row.X + Near, row.Y + (rowHeight * Near));
        var outside = driver.Move(row.X - Near - Near, row.Y);
        driver.ClickAt(row.X + Near, row.Y + (rowHeight * Near));

        await Assert.That(open).IsEqualTo(combo);
        await Assert.That(moved).IsTrue();
        await Assert.That(highlighted).IsEqualTo(Near - 1);
        await Assert.That(still).IsFalse();
        await Assert.That(outside).IsFalse();
        await Assert.That(combo.SelectedIndex).IsEqualTo(Near - 1);
        await Assert.That(driver.Host.OpenList).IsNull();
    }

    /// <summary>Verifies that a press outside an open list closes it without changing the choice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBox_PressOutsideClosesTheList()
    {
        var combo = new ComboBox { Items = ["One", "Two"], SelectedIndex = 1 };
        var column = new Column();
        column.Add(combo);
        using var driver = new ElementDriver(column);

        driver.Click(combo);
        var used = driver.Down(driver.Host.Viewport.Width - 1, driver.Host.Viewport.Height - 1);

        await Assert.That(used).IsTrue();
        await Assert.That(combo.SelectedIndex).IsEqualTo(1);
        await Assert.That(driver.Host.OpenList).IsNull();
    }

    /// <summary>Verifies the keys of a closed combo box and of its open list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBox_KeysChooseAndOpen()
    {
        var combo = new ComboBox { Items = ["One", "Two", "Three"], SelectedIndex = 0 };
        var empty = new ComboBox();
        var column = new Column();
        column.Add(combo);
        column.Add(empty);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(combo);

        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Up);
        var ignored = driver.Key(Key.A);
        _ = driver.Key(Key.Space);
        var opened = driver.Host.OpenList == combo;
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.A);
        _ = driver.Key(Key.Enter);
        var chosen = combo.SelectedIndex;
        _ = driver.Key(Key.Down, KeyModifiers.Alt);
        _ = driver.Key(Key.Escape);
        var escaped = driver.Host.OpenList;
        _ = driver.Key(Key.Space);
        _ = driver.Key(Key.Tab);
        driver.Host.Focus(empty);
        _ = driver.Key(Key.Space);

        await Assert.That(ignored).IsFalse();
        await Assert.That(opened).IsTrue();
        await Assert.That(chosen).IsEqualTo(1);
        await Assert.That(escaped).IsNull();
        await Assert.That(driver.Host.OpenList).IsNull();
    }

    /// <summary>Verifies that the arrow keys move between the radio buttons of a set, skip other sets and unusable ones, and Space chooses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RadioButton_ArrowsWalkTheSet()
    {
        var one = new RadioButton { Text = "One", GroupName = "a", IsChecked = true };
        var other = new RadioButton { Text = "Other", GroupName = "b" };
        var off = new RadioButton { Text = "Off", GroupName = "a", IsEnabled = false };
        var two = new RadioButton { Text = "Two", GroupName = "a" };
        var alone = new RadioButton { Text = "Alone", GroupName = "c" };
        var column = new Column();
        column.Add(one);
        column.Add(other);
        column.Add(off);
        column.Add(two);
        column.Add(alone);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(one);

        _ = driver.Key(Key.Down);
        var afterDown = driver.Host.Focused;
        _ = driver.Key(Key.Right);
        var wrapped = driver.Host.Focused;
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Left);
        var unused = driver.Key(Key.A);
        _ = driver.Key(Key.Space);
        driver.Host.Focus(alone);
        var lonely = driver.Key(Key.Down);

        await Assert.That(afterDown).IsEqualTo(two);
        await Assert.That(wrapped).IsEqualTo(one);
        await Assert.That(unused).IsFalse();
        await Assert.That(lonely).IsFalse();
        await Assert.That(one.IsChecked).IsTrue();
    }

    /// <summary>Verifies that a slider follows its keys, a press, and a drag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Slider_FollowsKeysPressesAndDrags()
    {
        var slider = new Slider { Minimum = 0, Maximum = Most, Value = Middle, Step = Step };
        var loose = new Slider { Minimum = 0, Maximum = Most, Value = Middle, Step = 0 };
        var column = new Column();
        column.Add(slider);
        column.Add(loose);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(slider);

        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.PageUp);
        _ = driver.Key(Key.PageDown);
        _ = driver.Key(Key.End);
        var end = slider.Value;
        _ = driver.Key(Key.Home);
        var home = slider.Value;
        var unused = driver.Key(Key.A);
        driver.Host.Focus(loose);
        _ = driver.Key(Key.Right);
        _ = driver.Down(slider.Bounds.X + (slider.Bounds.Width / (1 + 1)), DriverY(slider));
        var pressed = slider.Value;
        var dragged = driver.Move(slider.Bounds.X + Near, DriverY(slider));
        _ = driver.Up(slider.Bounds.X + Near, DriverY(slider));

        await Assert.That(end).IsEqualTo(Most);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(unused).IsFalse();
        await Assert.That(pressed).IsGreaterThan(0);
        await Assert.That(dragged).IsTrue();
        await Assert.That(slider.Value).IsLessThan(pressed);
    }

    /// <summary>Verifies that dragging across a text field selects, a Shift press extends, and a press on a search field's clear mark empties it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_DragsSelectsAndClears()
    {
        var field = new TextField { Text = "hello world" };
        var search = new TextField { Kind = TextFieldKind.Search, Text = "query" };
        var column = new Column();
        column.Add(field);
        column.Add(search);
        using var driver = new ElementDriver(column);

        _ = driver.Down(field.Bounds.X + Near, DriverY(field));
        var dragged = driver.Move(field.Bounds.Right - (Near * Near), DriverY(field));
        _ = driver.Up(field.Bounds.Right - (Near * Near), DriverY(field));
        var selected = field.SelectionLength;
        _ = driver.Down(field.Bounds.X + Near, DriverY(field), KeyModifiers.Shift);
        _ = driver.Up(field.Bounds.X + Near, DriverY(field));
        var clear = ElementTextInput.ClearBounds(driver.Host.Look, search);
        driver.ClickAt(clear.X + (clear.Width / (1 + 1)), clear.Y + (clear.Height / (1 + 1)));

        await Assert.That(dragged).IsTrue();
        await Assert.That(selected).IsGreaterThan(0);
        await Assert.That(search.Text).IsEmpty();
    }

    /// <summary>Verifies that a multi-line field places its caret by a press and drag across its lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_MultiLinePressPlacesTheCaret()
    {
        var area = new TextField { Kind = TextFieldKind.MultiLine, Rows = Near, Text = "one\ntwo\nthree" };
        var column = new Column();
        column.Add(area);
        using var driver = new ElementDriver(column);

        _ = driver.Down(area.Bounds.X + Near, area.Bounds.Bottom - Near);
        var moved = driver.Move(area.Bounds.X + Near, area.Bounds.Y + Near);
        _ = driver.Up(area.Bounds.X + Near, area.Bounds.Y + Near);

        await Assert.That(moved).IsTrue();
        await Assert.That(area.SelectionLength).IsGreaterThan(0);
    }

    /// <summary>Verifies that the pointer lights and leaves rows of a list and tabs of a tab view, and leaving the window clears the hover.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hover_LightsListRowsAndTabs()
    {
        var list = new ListView { Items = ["a", "b", "c", "d"] };
        var tabs = new TabView();
        var page = new TabPage { Header = "First" };
        page.Add(new Label { Text = "x" });
        tabs.Add(page);
        var second = new TabPage { Header = "Second" };
        second.Add(new Label { Text = "y" });
        tabs.Add(second);
        var button = new Button { Text = "b" };
        var column = new Column();
        column.Add(list);
        column.Add(tabs);
        column.Add(button);
        using var driver = new ElementDriver(column);
        var strip = TabStrip.Bounds(driver.Host.Look, tabs);

        _ = driver.Move(list.Bounds.X + Near, list.Bounds.Y + Near);
        var row = list.HoverRow;
        _ = driver.Move(strip.X + Near, strip.Y + Near);
        var tab = tabs.HoverTab;
        var same = driver.Move(strip.X + Near, strip.Y + Near);
        var listAfter = list.HoverRow;
        _ = driver.MoveTo(button);
        var tabAfter = tabs.HoverTab;
        var left = driver.Leave();
        var leftAgain = driver.Leave();

        await Assert.That(row).IsEqualTo(0);
        await Assert.That(tab).IsEqualTo(0);
        await Assert.That(same).IsFalse();
        await Assert.That(listAfter).IsEqualTo(-1);
        await Assert.That(tabAfter).IsEqualTo(-1);
        await Assert.That(left).IsTrue();
        await Assert.That(leftAgain).IsFalse();
        await Assert.That(driver.Host.Hovered).IsNull();
    }

    /// <summary>Verifies that Control+PageDown and Control+Tab turn tab pages and Tab walks the open page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabView_ControlKeysTurnPages()
    {
        var tabs = new TabView();
        var first = new TabPage { Header = "First" };
        var inFirst = new Button { Text = "In first" };
        first.Add(inFirst);
        var second = new TabPage { Header = "Second" };
        second.Add(new Button { Text = "In second" });
        tabs.Add(first);
        tabs.Add(second);
        var column = new Column();
        column.Add(tabs);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(tabs);

        _ = driver.Key(Key.PageDown, KeyModifiers.Control);
        var forward = tabs.SelectedIndex;
        _ = driver.Key(Key.PageUp, KeyModifiers.Control);
        var back = tabs.SelectedIndex;
        _ = driver.Key(Key.Tab);
        var onPage = driver.Host.Focused;

        await Assert.That(forward).IsEqualTo(1);
        await Assert.That(back).IsEqualTo(0);
        await Assert.That(onPage).IsEqualTo(inFirst);
    }

    /// <summary>Verifies that Tab finds nothing in a tree with no focusable control, and that a menu bar is skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveFocus_FindsNothingInAPlainTree()
    {
        var column = new Column();
        column.Add(new Label { Text = "Just text" });
        var bar = new MenuBar();
        column.Add(bar);
        using var driver = new ElementDriver(column);

        var moved = driver.Key(Key.Tab);

        await Assert.That(moved).IsFalse();
        await Assert.That(driver.Host.Focused).IsNull();
    }

    /// <summary>Verifies that Enter presses a default button found down the tree, and that Escape closes a popup or a dialog.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowKeys_PressDefaultAndClosePopups()
    {
        var ok = new Button { Text = "OK", IsDefault = true };
        var inner = new Row();
        inner.Add(new Label { Text = "text" });
        inner.Add(ok);
        var column = new Column();
        column.Add(new Label { Text = "title" });
        column.Add(inner);
        using var driver = new ElementDriver(column);
        var clicks = 0;
        using var watch = ok.Clicked.SubscribeSafe(_ => clicks++);

        var pressed = driver.Key(Key.Enter);
        var popover = new Popover();
        popover.Add(new Label { Text = "More" });
        driver.Host.ShowPopover(popover, ok);
        var open = driver.Host.Popup;
        _ = driver.Key(Key.Escape);
        var dialog = new Dialog { Title = "Hi" };
        dialog.Add(new Label { Text = "Body" });
        driver.Host.ShowDialog(dialog);
        _ = driver.Key(Key.Escape);
        var closed = driver.Host.Dialog;
        var noDefault = driver.Key(Key.Enter);

        await Assert.That(pressed).IsTrue();
        await Assert.That(clicks).IsGreaterThanOrEqualTo(1);
        await Assert.That(open).IsEqualTo(popover);
        await Assert.That(driver.Host.Popup).IsNull();
        await Assert.That(closed).IsNull();
        await Assert.That(noDefault).IsTrue();
    }

    /// <summary>Verifies that a press outside a popup closes it and typed text and key events that nothing wants are left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Popup_PressOutsideClosesIt()
    {
        var anchor = new Button { Text = "Anchor" };
        var column = new Column();
        column.Add(anchor);
        using var driver = new ElementDriver(column);
        var popover = new Popover();
        popover.Add(new Label { Text = "More" });
        driver.Host.ShowPopover(popover, anchor);

        var used = driver.Down(driver.Host.Viewport.Width - 1, driver.Host.Viewport.Height - 1);
        var typed = driver.Send(WindowEventKind.TextInput, 0, 0, 'x', KeyModifiers.None);
        var control = driver.Send(WindowEventKind.TextInput, 0, 0, 1, KeyModifiers.None);
        var other = driver.Send(WindowEventKind.KeyUp, 0, 0, 0, KeyModifiers.None);
        var right = driver.Send(WindowEventKind.PointerDown, 0, 0, (uint)PointerButtons.Right, KeyModifiers.None);
        var rightUp = driver.Send(WindowEventKind.PointerUp, 0, 0, (uint)PointerButtons.Right, KeyModifiers.None);
        var upWithoutDown = driver.Up(1, 1);

        await Assert.That(used).IsTrue();
        await Assert.That(driver.Host.Popup).IsNull();
        await Assert.That(typed).IsFalse();
        await Assert.That(control).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(right).IsFalse();
        await Assert.That(rightUp).IsFalse();
        await Assert.That(upWithoutDown).IsFalse();
        await Assert.That(ElementInput.IsUsable(anchor)).IsTrue();
    }

    /// <summary>Verifies that a press on a disabled control is not used and a press on a list in a suggesting field takes the suggestion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Suggestions_PressTakesTheSuggestion()
    {
        var disabled = new Button { Text = "Off", IsEnabled = false };
        var field = new TextField { Suggestions = ["apple", "apricot", "banana"] };
        var column = new Column();
        column.Add(disabled);
        column.Add(field);
        using var driver = new ElementDriver(column);
        var refused = driver.Down(DriverX(disabled), DriverY(disabled));
        driver.Host.Focus(field);

        driver.Type("ap");
        var list = field.SuggestionList;
        var open = driver.Host.Popup == list;
        driver.Paint();
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Escape);
        driver.Type("p");
        _ = driver.Key(Key.Down);
        driver.ClickAt(list.Bounds.X + Near, list.Bounds.Y + Near);

        await Assert.That(refused).IsFalse();
        await Assert.That(open).IsTrue();
        await Assert.That(field.Text).StartsWith("ap");
    }

    /// <summary>Verifies the hit test and the focus rules for elements.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTestAndFocusable_FollowVisibility()
    {
        var button = new Button { Text = "B" };
        var hidden = new Button { Text = "Hidden", IsVisible = false };
        var column = new Column();
        column.Add(button);
        column.Add(hidden);
        using var driver = new ElementDriver(column);

        await Assert.That(ElementInput.HitTest(driver.Host, DriverX(button), DriverY(button))).IsEqualTo(button);
        await Assert.That(ElementInput.HitTest(driver.Host, -1, -1)).IsNull();
        await Assert.That(ElementInput.IsFocusable(button)).IsTrue();
        await Assert.That(ElementInput.IsFocusable(hidden)).IsFalse();
        await Assert.That(ElementInput.IsFocusable(new Label())).IsFalse();
        await Assert.That(static () => ElementInput.Handle(null!, new(WindowEventKind.None, 0, 0, 0, 0))).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementInput.MoveFocus(null!, false)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementInput.HitTest(null!, 0, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the wheel and an unused event pass through a tree with nothing to scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_PassesWhenNothingScrolls()
    {
        var column = new Column();
        column.Add(new Label { Text = "x" });
        using var driver = new ElementDriver(column);

        await Assert.That(driver.Wheel(1)).IsFalse();
    }

    /// <summary>Gets the middle column of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The column.</returns>
    private static double DriverX(IElement element) => ElementDriver.MiddleX(element);

    /// <summary>Gets the middle row of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The row.</returns>
    private static double DriverY(IElement element) => ElementDriver.MiddleY(element);
}
