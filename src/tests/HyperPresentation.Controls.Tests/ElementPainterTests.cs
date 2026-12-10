// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a tree draws each kind of element in its states, with its overlays over everything.</summary>
public sealed class ElementPainterTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 700;

    /// <summary>The viewport's height.</summary>
    private const int Height = 1400;

    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The fields of a long form.</summary>
    private const int Fields = 40;

    /// <summary>The width of a field wider than the view.</summary>
    private const int WideField = 3000;

    /// <summary>The height of a short box.</summary>
    private const int Short = 60;

    /// <summary>The height of a scrolled view.</summary>
    private const int ScrollHeight = 160;

    /// <summary>The width of a narrow window.</summary>
    private const int Narrow = 120;

    /// <summary>Verifies that a window of every kind of control draws, with a menu, a list, a tool tip and a toast over it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsEveryControlAndTheOverlays()
    {
        var parts = Everything();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        _ = driver.MoveTo(parts.Tip);
        driver.Host.ToolTipShown = true;
        driver.Host.ShowToast("Saved", InfoKind.Success);
        driver.Host.Focus(parts.Tip);
        driver.Host.FocusVisible = true;
        driver.Paint();
        var tipShown = driver.Host.ToolTipShown;
        driver.Click(parts.File);
        driver.Paint();
        driver.Host.CloseMenus();
        driver.Host.OpenList = parts.Combo;
        driver.Host.ListHighlight = 0;
        driver.Paint();

        await Assert.That(driver.Host.Toast).IsNotNull();
        await Assert.That(tipShown).IsTrue();
        await Assert.That(driver.Host.IsAnimating).IsTrue();
    }

    /// <summary>Verifies that a dialog with a title, a dialog with none, and a popup draw over the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsDialogsAndPopups()
    {
        var anchor = new Button { Text = "Anchor" };
        var column = new Column();
        column.Add(anchor);
        using var driver = new ElementDriver(column);
        var titled = new Dialog { Title = "Confirm" };
        titled.Add(new Label { Text = "Sure?" });
        driver.Host.ShowDialog(titled);
        driver.Paint();
        driver.Host.CloseDialog();
        var plain = new Dialog();
        plain.Add(new Label { Text = "Body" });
        driver.Host.ShowDialog(plain);
        driver.Paint();
        var popover = new Popover();
        popover.Add(new Label { Text = "More" });
        driver.Host.ShowPopover(popover, anchor);
        driver.Paint();

        await Assert.That(driver.Host.Popup).IsEqualTo(popover);
        await Assert.That(static () => ElementPainter.Paint(null!, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a tool tip near the bottom edge draws above its control.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_PlacesToolTipsInsideTheViewport()
    {
        var low = new Button { Text = "Low", ToolTip = "A hint that is long enough to be wide" };
        var spacer = new Spacer { Grow = 1 };
        var column = new Column();
        column.Add(spacer);
        column.Add(low);
        using var driver = new ElementDriver(column, Narrow, Narrow);
        _ = driver.MoveTo(low);
        driver.Host.ToolTipShown = true;

        driver.Paint();
        var hovered = driver.Host.Hovered;

        // A shown tip with nothing under the pointer, or over a control with no tip, draws no tip.
        driver.Host.Hovered = null;
        driver.Paint();
        driver.Host.Hovered = spacer;
        driver.Paint();

        await Assert.That(hovered).IsEqualTo(low);
    }

    /// <summary>Verifies the state an element is drawn in for each combination of hover, press, focus and use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateOf_FollowsPointerAndKeyboard()
    {
        var button = new Button { Text = "B" };
        var field = new TextField();
        var off = new Button { IsEnabled = false };
        var column = new Column();
        column.Add(button);
        column.Add(field);
        column.Add(off);
        using var driver = new ElementDriver(column);
        var host = driver.Host;

        var plain = ElementPainter.StateOf(host, button);
        _ = driver.MoveTo(button);
        var hovered = ElementPainter.StateOf(host, button);
        _ = driver.Down(ElementDriver.MiddleX(button), ElementDriver.MiddleY(button));
        var pressed = ElementPainter.StateOf(host, button);
        _ = driver.Up(ElementDriver.MiddleX(button), ElementDriver.MiddleY(button));
        host.Focus(field);
        var fieldFocus = ElementPainter.StateOf(host, field);
        host.Focus(button);
        host.FocusVisible = false;
        var hidden = ElementPainter.StateOf(host, button);
        host.FocusVisible = true;
        var shown = ElementPainter.StateOf(host, button);

        await Assert.That(plain).IsEqualTo(ControlState.None);
        await Assert.That(hovered).IsEqualTo(ControlState.Hovered);
        await Assert.That(pressed).IsEqualTo(ControlState.Hovered | ControlState.Pressed);
        await Assert.That(fieldFocus).IsEqualTo(ControlState.Focused);
        await Assert.That(hidden & ControlState.Focused).IsEqualTo(ControlState.None);
        await Assert.That(shown & ControlState.Focused).IsEqualTo(ControlState.Focused);
        await Assert.That(ElementPainter.StateOf(host, off)).IsEqualTo(ControlState.Disabled);
        await Assert.That(static () => ElementPainter.StateOf(null!, new Label())).Throws<ArgumentNullException>();
    }

    /// <summary>Builds a window of every kind of control.</summary>
    /// <returns>The parts.</returns>
    private static PainterWindow Everything()
    {
        var bar = new MenuBar();
        var file = new MenuItem { Text = "File" };
        file.Add(new MenuItem { Text = "Open" });
        bar.Add(file);
        var tools = new ToolBar();
        tools.Add(new ToolButton { Text = "Tool" });
        var tip = new Button { Text = "Tip", ToolTip = "A hint", IsDefault = true };
        var combo = new ComboBox { Items = ["One", "Two", "Three"], SelectedIndex = 1 };
        var column = new Column();
        column.Add(bar);
        column.Add(tools);
        column.Add(tip);
        column.Add(new Button { Text = "Off", IsEnabled = false });
        column.Add(new RadioButton { Text = "Radio", IsChecked = true });
        column.Add(new TextField { Kind = TextFieldKind.Search, Text = "find" });
        column.Add(new TextField { Text = "wrong", Error = "Not allowed" });
        column.Add(new TextField { Kind = TextFieldKind.MultiLine, Rows = Near, Text = "a\nb\nc\nd" });
        column.Add(new Slider { Value = 1, ShowTicks = true, Step = 1, Maximum = Near });
        column.Add(new Slider { Value = 1, IsVertical = true, Height = Short });
        column.Add(new ProgressBar { Value = 1 });
        column.Add(new ProgressBar { IsIndeterminate = true });
        column.Add(combo);
        column.Add(new Separator());
        column.Add(new ListView { Items = ["a", "b"], IsMultiSelect = true });
        AddContainers(column);
        return new(column, tip, combo, file);
    }

    /// <summary>Adds the panels of every kind to a column.</summary>
    /// <param name="column">The column.</param>
    private static void AddContainers(Column column)
    {
        var scroll = new ScrollView { Height = ScrollHeight };
        for (var i = 0; i < Fields; i++)
        {
            scroll.Add(new Label { Text = $"Line {i}" });
        }

        scroll.Add(new TextField { Placeholder = "Wide", Width = WideField });
        var card = new Card();
        card.Add(new Label { Text = "In a card" });
        var group = new Group { Title = "Group" };
        group.Add(new CheckBox { Text = "Mixed", IsIndeterminate = true });
        var untitled = new Group();
        untitled.Add(new CheckBox { Text = "On", IsChecked = true });
        var expander = new Expander { Header = "Open", IsExpanded = true };
        expander.Add(new Label { Text = "Inside" });
        var closed = new Expander { Header = "Closed" };
        closed.Add(new Label { Text = "Hidden" });
        var split = new SplitView { Height = Short };
        split.Add(new Label { Text = "A" });
        split.Add(new Label { Text = "B" });
        var menuButton = new MenuButton { Text = "Menu" };
        menuButton.Add(new MenuItem { Text = "One" });
        var tabs = new TabView();
        var page = new TabPage { Header = "Page" };
        page.Add(new Label { Text = "On the page" });
        tabs.Add(page);
        var status = new StatusBar();
        status.Add(new Label { Text = "Ready" });
        column.Add(scroll);
        column.Add(card);
        column.Add(group);
        column.Add(untitled);
        column.Add(expander);
        column.Add(closed);
        column.Add(split);
        column.Add(menuButton);
        column.Add(tabs);
        column.Add(status);
    }
}
