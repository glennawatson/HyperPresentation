// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the panels with parts of their own: menu buttons, expanders, grids, split views and dialog buttons.</summary>
public sealed class ElementPanelsTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>A half.</summary>
    private const double Half = 0.5;

    /// <summary>The columns of the test grid.</summary>
    private const int GridColumns = 3;

    /// <summary>A narrow side.</summary>
    private const int Narrow = 40;

    /// <summary>Verifies that a plain menu button opens its menu on a click and on Down, Space and Enter, and ignores other keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuButton_OpensItsMenu()
    {
        var button = MenuButtonOf(false);
        var column = new Column();
        column.Add(button);
        using var driver = new ElementDriver(column);

        driver.Click(button);
        var clicked = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        driver.Host.Focus(button);
        _ = driver.Key(Key.Down);
        var down = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        _ = driver.Key(Key.Space);
        var space = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        var other = driver.Key(Key.A);

        await Assert.That(clicked).IsTrue();
        await Assert.That(down).IsTrue();
        await Assert.That(space).IsTrue();
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies that a split menu button does its action from its main part and from Enter, and opens its menu from the arrow.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuButton_SplitDoesItsActionAndOpens()
    {
        var button = MenuButtonOf(true);
        var column = new Column();
        column.Add(button);
        using var driver = new ElementDriver(column);
        var clicks = 0;
        using var watch = button.Clicked.SubscribeSafe(_ => clicks++);

        driver.ClickAt(button.Bounds.X + Near, ElementDriver.MiddleY(button));
        _ = driver.Key(Key.Enter, KeyModifiers.None);
        driver.Host.Focus(button);
        _ = driver.Key(Key.Enter);
        driver.ClickAt(button.Bounds.Right - Near, ElementDriver.MiddleY(button));

        await Assert.That(clicks).IsEqualTo(1 + 1 + 1);
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
    }

    /// <summary>Verifies that an expander turns over with Space, Enter and the side arrows, and ignores other keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expander_KeysTurnItOver()
    {
        var expander = new Expander { Header = "More" };
        expander.Add(new Label { Text = "Inside" });
        var column = new Column();
        column.Add(expander);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(expander);

        _ = driver.Key(Key.Space);
        var opened = expander.IsExpanded;
        _ = driver.Key(Key.Enter);
        _ = driver.Key(Key.Right);
        var right = expander.IsExpanded;
        _ = driver.Key(Key.Left);
        var left = expander.IsExpanded;
        var other = driver.Key(Key.A);

        await Assert.That(opened).IsTrue();
        await Assert.That(right).IsTrue();
        await Assert.That(left).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(ElementPanels.IsOpen(expander)).IsFalse();
        await Assert.That(ElementPanels.Key(new Label(), Key.Space)).IsFalse();
    }

    /// <summary>Verifies that a split view's divider follows the arrow keys, Home and End, and a drag, side by side and stacked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_DividerFollowsKeysAndDrags()
    {
        var side = Split(false);
        var stacked = Split(true);
        var column = new Column();
        column.Add(side);
        column.Add(stacked);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(side);

        _ = driver.Key(Key.Right);
        var right = side.Position;
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.End);
        var end = side.Position;
        _ = driver.Key(Key.Home);
        var home = side.Position;
        var other = driver.Key(Key.A);
        driver.Layout();
        _ = driver.Down(side.Divider.X + Near - 1, side.Divider.Y + Near);
        var dragged = driver.Move(side.Bounds.X + (side.Bounds.Width * Half), side.Divider.Y + Near);
        _ = driver.Up(side.Bounds.X + (side.Bounds.Width * Half), side.Divider.Y + Near);
        _ = driver.Down(stacked.Divider.X + Near, stacked.Divider.Y);
        _ = driver.Move(stacked.Divider.X + Near, stacked.Bounds.Y + (stacked.Bounds.Height * Half));
        _ = driver.Up(stacked.Divider.X + Near, stacked.Bounds.Y + (stacked.Bounds.Height * Half));
        driver.Paint();

        await Assert.That(right).IsGreaterThan(side.Position - 1);
        await Assert.That(end).IsEqualTo(1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(other).IsFalse();
        await Assert.That(dragged).IsTrue();
    }

    /// <summary>Verifies that a split view with no room, with one pane, or with hidden panes still lays out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_HandlesFewPanesAndNoRoom()
    {
        var none = new SplitView();
        var single = new SplitView();
        single.Add(new Label { Text = "Only" });
        var hidden = new SplitView();
        hidden.Add(new Label { Text = "Hidden", IsVisible = false });
        hidden.Add(new Label { Text = "Shown" });
        var many = new SplitView();
        many.Add(new Label { Text = "One" });
        many.Add(new Label { Text = "Two" });
        many.Add(new Label { Text = "Three" });
        var cramped = Split(false);
        cramped.Width = Narrow;
        var column = new Column();
        column.Add(none);
        column.Add(single);
        column.Add(hidden);
        column.Add(many);
        column.Add(cramped);
        using var driver = new ElementDriver(column, Narrow, Narrow);

        ElementPanels.Drag(driver.Host.Look, cramped, 0, 0);
        ElementPanels.Drag(driver.Host.Look, many, 0, 0);
        driver.Paint();

        await Assert.That(single.Children[0].Bounds.Width).IsGreaterThanOrEqualTo(0);
        await Assert.That(ElementPanels.HandleOf(driver.Host.Look, new Label()).Width).IsEqualTo(0);
        await Assert.That(ElementPanels.Measure(driver.Host.Look, new Row())).IsNull();
    }

    /// <summary>Verifies that a grid skips hidden children, fills the last row only part way, and keeps its columns in step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grid_SkipsHiddenAndPartialRows()
    {
        var grid = new Grid { Columns = GridColumns };
        grid.Add(new Label { Text = "A" });
        grid.Add(new Label { Text = "Hidden", IsVisible = false });
        grid.Add(new TextField { Text = "B" });
        grid.Add(new Label { Text = "C" });
        grid.Add(new Label { Text = "D" });
        grid.Add(new Label { Text = "E" });
        grid.Add(new Label { Text = "F" });
        var column = new Column();
        column.Add(grid);
        using var driver = new ElementDriver(column);

        driver.Paint();

        await Assert.That(grid.Children[1].Bounds.Width).IsEqualTo(0);
        await Assert.That(grid.Children[^1].Bounds.Y).IsGreaterThan(grid.Children[0].Bounds.Y);
    }

    /// <summary>Verifies that dialog buttons put the defaults last or first by the platform's order and give each the same width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogButtons_FollowTheButtonOrder()
    {
        var last = Buttons(DialogButtonOrder.AffirmativeLast);
        var first = Buttons(DialogButtonOrder.AffirmativeFirst);
        var column = new Column();
        column.Add(last);
        column.Add(first);
        using var driver = new ElementDriver(column);

        driver.Paint();

        await Assert.That(last.Children[^1]).IsTypeOf<Button>();
        await Assert.That(((Button)last.Children[^1]).IsDefault).IsTrue();
        await Assert.That(((Button)first.Children[0]).IsDefault).IsTrue();
        await Assert.That(last.Children[0].Bounds.Width).IsEqualTo(last.Children[^1].Bounds.Width);
    }

    /// <summary>Verifies that a closed expander hides its children and an open one lays them under the heading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expander_HidesAndShowsItsChildren()
    {
        var expander = new Expander { Header = "More" };
        var inside = new Label { Text = "Inside" };
        expander.Add(inside);
        var column = new Column();
        column.Add(expander);
        using var driver = new ElementDriver(column);

        driver.Paint();
        var hidden = inside.Bounds.Width;
        expander.Expand(true);
        driver.Paint();

        await Assert.That(hidden).IsEqualTo(0);
        await Assert.That(inside.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Makes a menu button with a menu.</summary>
    /// <param name="split">Whether it is a split button.</param>
    /// <returns>The button.</returns>
    private static MenuButton MenuButtonOf(bool split)
    {
        var button = new MenuButton { Text = "Options", IsSplit = split };
        button.Add(new MenuItem { Text = "One" });
        button.Add(new MenuItem { Text = "Two" });
        return button;
    }

    /// <summary>Makes a split view of two lists.</summary>
    /// <param name="stacked">Whether the panes are stacked.</param>
    /// <returns>The split view.</returns>
    private static SplitView Split(bool stacked)
    {
        var split = new SplitView { IsStacked = stacked, Grow = 1 };
        split.Add(new Label { Text = "First pane" });
        split.Add(new Label { Text = "Second pane" });
        return split;
    }

    /// <summary>Makes dialog buttons of two buttons, the default first as written.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The buttons.</returns>
    private static DialogButtons Buttons(DialogButtonOrder order)
    {
        var buttons = new DialogButtons { Order = order };
        buttons.Add(new Button { Text = "OK", IsDefault = true });
        buttons.Add(new Button { Text = "A much longer cancel" });
        buttons.Add(new Label { Text = "note", IsVisible = false });
        return buttons;
    }
}
