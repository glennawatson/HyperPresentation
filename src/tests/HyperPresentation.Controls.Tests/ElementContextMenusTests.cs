// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a right click, the Menu key and Shift+F10 open the context menu of an element or of a panel above it.</summary>
public sealed class ElementContextMenusTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 480;

    /// <summary>The window's height.</summary>
    private const int Height = 360;

    /// <summary>The step recorded when a sheet view is told its menu's point.</summary>
    private const string PointStep = "point";

    /// <summary>The step recorded when a menu is signalled.</summary>
    private const string MenuStep = "menu";

    /// <summary>The text of the items after a separator.</summary>
    private const string AfterLine = "Paste here";

    /// <summary>Checks a right click on a child opens its panel's menu, and the menu names the child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightClick_OpensThePanelsMenuForAChild()
    {
        var button = new Button { Text = "Save" };
        using var column = new Column { Grow = 1 };
        column.Add(button);
        column.ContextMenu = MenuOf("Copy");
        using var driver = new ElementDriver(column, Width, Height);
        var opened = new List<IElement>();
        using var watch = column.ContextMenu.Opened.SubscribeSafe(opened.Add);

        var used = RightClick(driver, ElementDriver.MiddleX(button), ElementDriver.MiddleY(button));

        await Assert.That(used).IsTrue();
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(opened.Count).IsEqualTo(1);
        await Assert.That(opened[0]).IsSameReferenceAs(button);
    }

    /// <summary>Checks an element's own menu wins over its panel's, and the panel's opens on its empty room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OwnMenu_WinsOverThePanels()
    {
        var button = new Button { Text = "Save", ContextMenu = MenuOf("Own") };
        using var column = new Column { Grow = 1, ContextMenu = MenuOf("Panel") };
        column.Add(button);
        using var driver = new ElementDriver(column, Width, Height);
        IElement? panelTarget = null;
        using var panelWatch = column.ContextMenu.Opened.SubscribeSafe(target => panelTarget = target);
        IElement? ownTarget = null;
        using var ownWatch = button.ContextMenu.Opened.SubscribeSafe(target => ownTarget = target);

        _ = RightClick(driver, ElementDriver.MiddleX(button), ElementDriver.MiddleY(button));
        driver.Host.CloseMenus();
        _ = RightClick(driver, Width - 1, Height - 1);

        await Assert.That(ElementContextMenus.Find(button)).IsSameReferenceAs(button.ContextMenu);
        await Assert.That(ownTarget).IsSameReferenceAs(button);
        await Assert.That(panelTarget).IsSameReferenceAs(column);
    }

    /// <summary>
    /// Checks a sheet view is told the sheet point its menu is for before the menu is signalled: the point under a right click, or
    /// the middle of the view from the keyboard; a disabled view is told nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetView_IsToldThePointBeforeTheMenuOpens()
    {
        using var view = new SheetView { Source = new ScriptedSource(1 + 1), Grow = 1, ContextMenu = MenuOf("Copy") };
        using var column = new Column { Grow = 1 };
        column.Add(view);
        using var driver = new ElementDriver(column, Width, Height);
        var order = new List<string>();
        var points = new List<Sheets.SheetPoint>();
        using var pointWatch = view.ContextRequested.SubscribeSafe(point =>
        {
            points.Add(point);
            order.Add(PointStep);
        });
        using var menuWatch = view.ContextMenu.Opened.SubscribeSafe(_ => order.Add(MenuStep));

        // The sheets are laid out as the view is first drawn.
        driver.Paint();
        var x = ElementDriver.MiddleX(view);
        var y = ElementDriver.MiddleY(view);
        var expected = ElementSheets.PointAt(view, x, y);

        _ = RightClick(driver, x, y);
        driver.Host.CloseMenus();
        driver.Host.Focus(view);
        _ = driver.Key(Key.Menu);
        driver.Host.CloseMenus();
        view.IsEnabled = false;
        view.AskContextAt(expected);

        await Assert.That(expected.IsOnSheet).IsTrue();
        await Assert.That(order).IsEquivalentTo([PointStep, MenuStep, PointStep, MenuStep], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(points).IsEquivalentTo([expected, expected], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Checks a separator item draws as a separator's height, is never chosen and is skipped by the keys, and reads as a separator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SeparatorItem_IsALineNeverChosen()
    {
        var first = new MenuItem { Text = "Copy" };
        var line = new MenuItem { IsSeparator = true };
        var last = new MenuItem { Text = AfterLine };
        var chosen = new List<string>();
        using var lineWatch = line.Clicked.SubscribeSafe(_ => chosen.Add("line"));
        using var lastWatch = last.Clicked.SubscribeSafe(_ => chosen.Add("last"));
        var menu = new Menu();
        menu.Add(first);
        menu.Add(line);
        menu.Add(last);
        var plain = new Menu();
        plain.Add(new MenuItem { Text = "Copy" });
        plain.Add(new Separator());
        plain.Add(new MenuItem { Text = AfterLine });
        using var label = new Label { Text = "Notes", ContextMenu = menu };
        using var other = new Label { Text = "Notes", ContextMenu = plain };
        using var column = new Column { Grow = 1 };
        column.Add(label);
        column.Add(other);
        using var driver = new ElementDriver(column, Width, Height);

        _ = RightClick(driver, ElementDriver.MiddleX(other), ElementDriver.MiddleY(other));
        var plainHeight = driver.Host.Menus[0].Bounds.Height;
        driver.Host.CloseMenus();
        _ = RightClick(driver, ElementDriver.MiddleX(label), ElementDriver.MiddleY(label));
        var height = driver.Host.Menus[0].Bounds.Height;
        line.Click();
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Enter);

        await Assert.That(height).IsEqualTo(plainHeight);
        await Assert.That(chosen).IsEquivalentTo(["last"]);
        await Assert.That(ElementAccessibility.RoleOf(line)).IsEqualTo(Core.Accessibility.AccessibleRole.Separator);
        await Assert.That(ElementAccessibility.RoleOf(last)).IsEqualTo(Core.Accessibility.AccessibleRole.MenuItem);
    }

    /// <summary>Checks the Menu key and Shift+F10 open the focused element's menu, and F10 alone does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_OpenTheFocusedElementsMenu()
    {
        var field = new TextField { ContextMenu = MenuOf("Paste") };
        using var column = new Column();
        column.Add(field);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Host.Focus(field);

        _ = driver.Key(Key.F10);
        var plainF10 = driver.Host.IsMenuOpen;
        _ = driver.Key(Key.Menu);
        var menuKey = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        _ = driver.Key(Key.F10, KeyModifiers.Shift);
        var shifted = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        driver.Host.Focus(null);
        var unfocused = ElementContextMenus.OpenForKey(driver.Host, Key.Menu, KeyModifiers.None);

        await Assert.That(plainF10).IsFalse();
        await Assert.That(menuKey).IsTrue();
        await Assert.That(shifted).IsTrue();
        await Assert.That(unfocused).IsFalse();
    }

    /// <summary>Checks nothing opens without a menu, on a disabled element, outside the tree, or while a combo box's list is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoMenu_OpensNothing()
    {
        var plain = new Button { Text = "Plain" };
        var off = new Button { Text = "Off", IsEnabled = false, ContextMenu = MenuOf("Never") };
        var combo = new ComboBox { Items = ["One", "Two"], ContextMenu = MenuOf("Never") };
        using var column = new Column();
        column.Add(plain);
        column.Add(off);
        column.Add(combo);
        using var driver = new ElementDriver(column, Width, Height);

        var none = RightClick(driver, ElementDriver.MiddleX(plain), ElementDriver.MiddleY(plain));
        var disabled = RightClick(driver, ElementDriver.MiddleX(off), ElementDriver.MiddleY(off));
        var outside = ElementContextMenus.OpenAt(driver.Host, -1, -1);
        driver.Click(combo);
        var listOpen = RightClick(driver, ElementDriver.MiddleX(combo), ElementDriver.MiddleY(combo));

        await Assert.That(none).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(outside).IsFalse();
        await Assert.That(listOpen).IsFalse();
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
        await Assert.That(static () => ElementContextMenus.Find(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementContextMenus.OpenAt(null!, 0, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementContextMenus.OpenForKey(null!, Key.Menu, KeyModifiers.None)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementContextMenus.Open(null!, plain, 0, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks a closed expander's hidden children are passed over, so its own menu opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedExpander_OpensItsOwnMenu()
    {
        using var expander = new Expander { Header = "More", IsExpanded = false, ContextMenu = MenuOf("Expand") };
        expander.Add(new Button { Text = "Hidden" });

        using var driver = new ElementDriver(expander, Width, Height);

        await Assert.That(ElementContextMenus.Innermost(expander, ElementDriver.MiddleX(expander), ElementDriver.MiddleY(expander))).IsSameReferenceAs(expander);
    }

    /// <summary>Checks an element disposes its context menu with itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheMenu()
    {
        var label = new Label { ContextMenu = MenuOf("Copy") };
        var completed = false;
        using var watch = label.ContextMenu.Opened.SubscribeSafe(static _ => { }, static _ => { }, () => completed = true);

        label.Dispose();

        await Assert.That(completed).IsTrue();
    }

    /// <summary>Makes a menu of one item.</summary>
    /// <param name="text">The item's text.</param>
    /// <returns>The menu.</returns>
    private static Menu MenuOf(string text)
    {
        var menu = new Menu();
        menu.Add(new MenuItem { Text = text });
        return menu;
    }

    /// <summary>Presses the right button at a point.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when the press was used.</returns>
    private static bool RightClick(ElementDriver driver, double x, double y) =>
        driver.Send(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Right, KeyModifiers.None);
}
