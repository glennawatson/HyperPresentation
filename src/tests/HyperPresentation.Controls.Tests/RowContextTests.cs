// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the context menu of a view of rows, and of a tab view, is about the row or the tab it was asked for on.</summary>
public sealed class RowContextTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 480;

    /// <summary>The window's height.</summary>
    private const int Height = 360;

    /// <summary>The row and tab asked about.</summary>
    private const int Second = 1;

    /// <summary>The rows of each view.</summary>
    private static readonly string[] Texts = ["One", "Two", "Three"];

    /// <summary>Checks a right press makes the row under it current before the menu is signalled, and gives the view the keyboard.</summary>
    /// <param name="kind">The kind of view.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("list")]
    [Arguments("tree")]
    [Arguments("table")]
    [Arguments("tiles")]
    public async Task RightPress_MakesTheRowCurrentFirst(string kind)
    {
        var view = View(kind);
        view.ContextMenu = MenuOf("Open");
        using var column = new Column { Grow = 1 };
        column.Add(view);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Paint();
        var current = -1;
        using var watch = view.ContextMenu.Opened.SubscribeSafe(_ => current = CurrentOf(view));
        Choose(view, Second);
        var row = RowContext.Bounds(driver.Host.Look, view);
        Choose(view, 0);

        var used = RightPress(driver, row.X + 1, row.Y + (row.Height / (1 + 1)));

        await Assert.That(used).IsTrue();
        await Assert.That(current).IsEqualTo(Second);
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(driver.Host.Focused).IsSameReferenceAs(view);
    }

    /// <summary>Checks a right press in the empty room under the rows keeps the current row and still opens the menu.</summary>
    /// <param name="kind">The kind of view.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("list")]
    [Arguments("tree")]
    [Arguments("tiles")]
    public async Task RightPressUnderTheRows_KeepsTheCurrentRow(string kind)
    {
        var view = View(kind);
        view.ContextMenu = MenuOf("Add");
        using var column = new Column { Grow = 1 };
        column.Add(view);
        using var driver = new ElementDriver(column, Width, Height);
        Choose(view, 0);

        var used = RightPress(driver, view.Bounds.Right - 1 - 1, view.Bounds.Bottom - 1 - 1);

        await Assert.That(used).IsTrue();
        await Assert.That(CurrentOf(view)).IsEqualTo(0);
    }

    /// <summary>Checks the Menu key opens the menu under the current row rather than under the whole view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuKey_OpensBesideTheCurrentRow()
    {
        var list = new ListView { Items = Texts, Grow = 1, SelectedIndex = Second, ContextMenu = MenuOf("Open") };
        using var column = new Column { Grow = 1 };
        column.Add(list);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Host.Focus(list);

        _ = driver.Key(Key.Menu);

        var row = RowContext.Bounds(driver.Host.Look, list);
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(row.Bottom).IsLessThan(list.Bounds.Bottom);
        await Assert.That(driver.Host.Menus[0].Bounds.Y).IsEqualTo(row.Bottom).Within(1.0);
    }

    /// <summary>Checks a menu with nothing shown in it does not open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyMenu_DoesNotOpen()
    {
        var hidden = new Menu();
        hidden.Add(new MenuItem { Text = "Never", IsVisible = false });
        var list = new ListView { Items = Texts, Grow = 1, ContextMenu = hidden };
        using var column = new Column { Grow = 1 };
        column.Add(list);
        using var driver = new ElementDriver(column, Width, Height);

        var used = RightPress(driver, ElementDriver.MiddleX(list), list.Bounds.Y + 1 + 1);

        await Assert.That(used).IsFalse();
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Checks a tab view's menu opens on a tab, after the request that names the tab, and neither on the strip's empty room nor in a page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabViewsMenu_OpensOnItsTabsAlone()
    {
        using var tabs = Tabs();
        using var driver = new ElementDriver(tabs, Width, Height);
        var asked = new List<int>();
        using var watch = tabs.ContextRequested.SubscribeSafe(request => asked.Add(request.Index));
        var tab = TabStrip.TabBounds(driver.Host.Look, tabs, Second);

        var onTab = RightPress(driver, tab.X + 1, tab.Y + 1);
        var opened = driver.Host.IsMenuOpen;
        driver.Host.CloseMenus();
        var beside = RightPress(driver, tabs.Bounds.Right - 1, tab.Y + 1);
        var inPage = RightPress(driver, tabs.Bounds.Right - 1, tabs.Bounds.Bottom - 1);

        await Assert.That(onTab).IsTrue();
        await Assert.That(opened).IsTrue();
        await Assert.That(beside).IsFalse();
        await Assert.That(inPage).IsFalse();
        await Assert.That(asked).IsEquivalentTo([Second]);
    }

    /// <summary>Checks a right press in the open page finds what that page shows, not what a closed page had at the same place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedPages_AreNotUnderThePointer()
    {
        using var tabs = new TabView { Grow = 1 };
        var front = new ListView { Items = Texts, Grow = 1, ContextMenu = MenuOf("Front") };
        var back = new ListView { Items = Texts, Grow = 1, ContextMenu = MenuOf("Back") };
        var first = new TabPage { Header = "First" };
        var second = new TabPage { Header = "Second" };
        first.Add(front);
        second.Add(back);
        tabs.Add(first);
        tabs.Add(second);
        tabs.SelectedIndex = Second;
        using var driver = new ElementDriver(tabs, Width, Height);
        driver.Paint();
        tabs.SelectedIndex = 0;
        driver.Paint();

        var under = ElementContextMenus.Innermost(tabs, ElementDriver.MiddleX(front), ElementDriver.MiddleY(front));

        await Assert.That(under).IsSameReferenceAs(front);
    }

    /// <summary>Checks the Menu key asks for the open tab's menu, under its header.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuKeyOnTabs_AsksForTheOpenTab()
    {
        using var tabs = Tabs();
        tabs.SelectedIndex = Second;
        using var driver = new ElementDriver(tabs, Width, Height);
        var asked = new List<int>();
        using var watch = tabs.ContextRequested.SubscribeSafe(request => asked.Add(request.Index));
        driver.Host.Focus(tabs);

        _ = driver.Key(Key.Menu);

        var tab = TabStrip.TabBounds(driver.Host.Look, tabs, Second);
        await Assert.That(asked).IsEquivalentTo([Second]);
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(driver.Host.Menus[0].Bounds.Y).IsEqualTo(tab.Bottom).Within(1.0);
    }

    /// <summary>Makes a view of the rows.</summary>
    /// <param name="kind">The kind of view.</param>
    /// <returns>The view.</returns>
    private static IElement View(string kind) => kind switch
    {
        "tree" => new TreeView { Grow = 1, Roots = [.. Texts.Select(static text => new TreeNode(text))] },
        "table" => new Table { Grow = 1, Columns = ["Name"], Rows = [.. Texts.Select(static text => (IReadOnlyList<string>)[text])] },
        "tiles" => new TileView { Grow = 1, Tiles = [.. Texts.Select(static text => new Tile(text, null))] },
        _ => new ListView { Grow = 1, Items = Texts },
    };

    /// <summary>Makes a row current from code.</summary>
    /// <param name="view">The view.</param>
    /// <param name="row">The row.</param>
    private static void Choose(IElement view, int row)
    {
        switch (view)
        {
            case TileView tiles:
            {
                tiles.Choose(row);
                break;
            }

            case IRowView rows:
            {
                rows.ChooseRow(row);
                break;
            }

            case ListView list:
            {
                list.Choose(row);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Gets the current row.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The row.</returns>
    private static int CurrentOf(IElement view) => view switch
    {
        TileView tiles => tiles.SelectedIndex,
        IRowView rows => rows.CurrentRow,
        ListView list => list.SelectedIndex,
        _ => -1,
    };

    /// <summary>Makes a tab view with two pages and a menu.</summary>
    /// <returns>The tab view.</returns>
    private static TabView Tabs()
    {
        var tabs = new TabView { Grow = 1, ContextMenu = MenuOf("Close") };
        tabs.Add(new TabPage { Header = "First" });
        tabs.Add(new TabPage { Header = "Second" });
        return tabs;
    }

    /// <summary>Makes a menu with one item.</summary>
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
    private static bool RightPress(ElementDriver driver, double x, double y) =>
        driver.Send(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Right, KeyModifiers.None);
}
