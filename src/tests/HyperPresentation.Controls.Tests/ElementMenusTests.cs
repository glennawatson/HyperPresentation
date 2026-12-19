// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how open menus follow the pointer and the keyboard, and how shortcuts and bars behave at the edges.</summary>
public sealed class ElementMenusTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The row of the Export item.</summary>
    private const int ExportRow = 2;

    /// <summary>The row of the separator.</summary>
    private const int SeparatorRow = 3;

    /// <summary>The row of the heading.</summary>
    private const int HeadingRow = 4;

    /// <summary>The row of the disabled item.</summary>
    private const int OffRow = 5;

    /// <summary>The height of a small window with an overflowing popup.</summary>
    private const int ShortWindow = 90;

    /// <summary>The point size of large menu text.</summary>
    private const int LargeText = 21;

    /// <summary>Two, to halve a length.</summary>
    private const int Pair = 2;

    /// <summary>Checks that explicit menus ignore hover activation, replace the visible list and offer a usable Back row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitActivation_RequiresAChoiceAndOffersBack()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        using var reader = ElementAccessibility.Attach(driver.Host);
        driver.Host.OpenMenusOnHover = false;
        driver.Click(parts.File);
        var root = driver.Host.Menus[0];
        var export = ElementMenus.RowBounds(driver.Host.Look, root, ExportRow);
        _ = driver.MoveTo(parts.ViewMenu);
        var afterTitleHover = driver.Host.Menus[^1].Source;
        _ = driver.Move(export.X + 1, export.Y + 1);
        var afterRowHover = driver.Host.Menus.Count;
        _ = driver.Key(Key.Enter);
        var submenu = driver.Host.Menus[^1];
        var back = reader.Get(reader.FocusedId);
        var firstRow = reader.Get(reader.IdOf(submenu.Source))!.Children[0];
        var returned = reader.DoAction(reader.FocusedId, 0);

        await Assert.That(afterTitleHover).IsSameReferenceAs(parts.File);
        await Assert.That(afterRowHover).IsEqualTo(1);
        await Assert.That(submenu.Bounds.X).IsEqualTo(root.Bounds.X);
        await Assert.That(back?.Name).IsEqualTo("Back");
        await Assert.That(firstRow).IsEqualTo(back?.Id);
        await Assert.That(returned).IsTrue();
        await Assert.That(driver.Host.Menus[^1]).IsSameReferenceAs(root);
        driver.Click(parts.ViewMenu);
        await Assert.That(driver.Host.Menus[^1].Source).IsSameReferenceAs(parts.ViewMenu);
    }

    /// <summary>Verifies that an open menu swallows typing and releases, and leaves key releases and the pointer leaving the window to the tree, staying open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenMenu_TakesTypingAndReleasesOnly()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);

        var typed = driver.Send(WindowEventKind.TextInput, 0, 0, 'a', KeyModifiers.None);
        var released = driver.Send(WindowEventKind.PointerUp, 0, 0, (uint)PointerButtons.Left, KeyModifiers.None);
        var keyUp = driver.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.A, KeyModifiers.None);
        var left = driver.Leave();

        await Assert.That(typed).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(keyUp).IsFalse();
        await Assert.That(left).IsTrue();
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
    }

    /// <summary>Checks that wheel and keyboard navigation can reach the last row in a small window at large text size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overflow_ClipsToViewportAndReachesLastRow()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Host.Look = driver.Host.Look with { Metrics = ControlMetrics.For(1, LargeText) };
        driver.Host.OpenMenusOnHover = false;
        var quit = 0;
        using var watch = parts.Quit.Clicked.SubscribeSafe(_ => quit++);
        _ = driver.Key(Key.F10);
        driver.Resize(Width, ShortWindow);
        var open = driver.Host.Menus[^1];
        _ = driver.Key(Key.End);
        var end = driver.Host.MenuFocus;
        var last = ElementMenus.RowBounds(driver.Host.Look, open, open.Count - 1);
        _ = driver.Key(Key.Home);
        _ = driver.Move(open.Bounds.X + (open.Bounds.Width / (1 + 1)), open.Bounds.Y + (open.Bounds.Height / (1 + 1)));
        var scrolled = driver.Wheel(-LargeText);
        var wheelLast = ElementMenus.RowBounds(driver.Host.Look, open, open.Count - 1);
        driver.Paint();
        driver.ClickAt(wheelLast.X + 1, wheelLast.Bottom - 1);

        await Assert.That(open.Bounds.Bottom).IsLessThanOrEqualTo(ShortWindow);
        await Assert.That(end).IsSameReferenceAs(parts.Quit);
        await Assert.That(last.Bottom).IsLessThanOrEqualTo(open.Bounds.Bottom);
        await Assert.That(scrolled).IsTrue();
        await Assert.That(quit).IsEqualTo(1);
    }

    /// <summary>Verifies that access keys are underlined only when they are of use: not for a menu the pointer opened, and while Alt is held or a menu the keyboard opened is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AccessKeys_ShowOnlyForTheKeyboard()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        var start = driver.Host.AccessKeysShown;

        driver.Click(parts.File);
        var byPointer = driver.Host.AccessKeysShown;
        driver.Host.CloseMenus();
        _ = driver.Key(Key.F10);
        var byF10 = driver.Host.AccessKeysShown;
        _ = driver.Key(Key.Down);
        var stillOpen = driver.Host.AccessKeysShown;
        _ = driver.Key(Key.Escape);
        var closed = driver.Host.AccessKeysShown;
        _ = driver.Key(Key.F, KeyModifiers.Alt);
        var byAlt = driver.Host.AccessKeysShown;
        driver.Host.CloseMenus();
        _ = driver.Key(Key.Other);
        var released = driver.Host.AccessKeysShown;

        await Assert.That(start).IsFalse();
        await Assert.That(byPointer).IsFalse();
        await Assert.That(byF10).IsTrue();
        await Assert.That(stillOpen).IsTrue();
        await Assert.That(closed).IsFalse();
        await Assert.That(byAlt).IsTrue();
        await Assert.That(released).IsFalse();
    }

    /// <summary>Verifies that scrolling a menu moves the light with the rows: the row under the resting pointer is lit afterwards, not the row that was lit before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_LightsTheRowUnderThePointerAfterScrolling()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Host.Look = driver.Host.Look with { Metrics = ControlMetrics.For(1, LargeText) };
        driver.Host.OpenMenusOnHover = false;
        _ = driver.Key(Key.F10);
        driver.Resize(Width, ShortWindow);
        var open = driver.Host.Menus[^1];
        _ = driver.Key(Key.Home);
        var before = open.Highlight;
        var x = open.Bounds.X + (open.Bounds.Width / Pair);
        var y = open.Bounds.Y + (open.Bounds.Height / Pair);
        _ = driver.Move(x, y);

        _ = driver.Wheel(-LargeText);
        var look = driver.Host.Look;
        var lit = open.Highlight;
        var under = -1;
        for (var i = 0; i < open.Count; i++)
        {
            if (ElementMenus.RowBounds(look, open, i).Contains(x, y))
            {
                under = i;
            }
        }

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(lit).IsEqualTo(under);
        await Assert.That(lit).IsNotEqualTo(before);
    }

    /// <summary>Verifies that pointing at rows lights them, pointing at a submenu row opens it, and pointing elsewhere closes it again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_LightsRowsAndOpensSubmenus()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);
        var menu = driver.Host.Menus[0];
        var look = driver.Host.Look;
        var openRow = ElementMenus.RowBounds(look, menu, 0);
        var exportRow = ElementMenus.RowBounds(look, menu, ExportRow);
        var separator = ElementMenus.RowBounds(look, menu, SeparatorRow);

        _ = driver.Move(openRow.X + 1, openRow.Y + 1);
        var lit = menu.Highlight;
        var same = driver.Move(openRow.X + 1, openRow.Y + 1);
        _ = driver.Move(exportRow.X + 1, exportRow.Y + 1);
        var depth = driver.Host.Menus.Count;
        _ = driver.Move(separator.X + 1, separator.Y);
        var onSeparator = menu.Highlight;
        _ = driver.Move(openRow.X + 1, openRow.Y + 1);
        var closed = driver.Host.Menus.Count;
        _ = driver.Move(menu.Bounds.Right + (Width >> 1), Height - 1);
        var outside = driver.Host.IsMenuOpen;

        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(same).IsTrue();
        await Assert.That(depth).IsEqualTo(1 + 1);
        await Assert.That(onSeparator).IsEqualTo(-1);
        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(outside).IsTrue();
    }

    /// <summary>Verifies that moving along the bar with a menu open switches to the title under the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_SwitchesTheBarsMenu()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);

        _ = driver.MoveTo(parts.File);
        var same = driver.Host.Menus[0].Source;
        _ = driver.MoveTo(parts.ViewMenu);
        var switched = driver.Host.Menus[0].Source;
        _ = driver.Move(Width - 1, 1);

        await Assert.That(same).IsEqualTo(parts.File);
        await Assert.That(switched).IsEqualTo(parts.ViewMenu);
    }

    /// <summary>Verifies that pressing a separator, a heading, a disabled item or an item with a submenu behaves as the user expects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_HandlesSpecialRows()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);
        var menu = driver.Host.Menus[0];
        var look = driver.Host.Look;
        var separator = ElementMenus.RowBounds(look, menu, SeparatorRow);
        var heading = ElementMenus.RowBounds(look, menu, HeadingRow);
        var off = ElementMenus.RowBounds(look, menu, OffRow);
        var export = ElementMenus.RowBounds(look, menu, ExportRow);
        var offClicks = 0;
        using var watch = parts.Off.Clicked.SubscribeSafe(_ => offClicks++);

        _ = driver.Down(separator.X + 1, separator.Y);
        _ = driver.Down(heading.X + 1, heading.Y + 1);
        _ = driver.Down(off.X + 1, off.Y + 1);
        _ = driver.Down(export.X + 1, export.Y + 1);
        var depth = driver.Host.Menus.Count;
        var up = driver.Up(export.X + 1, export.Y + 1);

        await Assert.That(offClicks).IsEqualTo(0);
        await Assert.That(depth).IsEqualTo(1 + 1);
        await Assert.That(up).IsTrue();
    }

    /// <summary>Verifies that Up and Down wrap and skip what cannot be chosen, Space chooses, and Escape closes one menu at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_WrapChooseAndEscape()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        var saves = 0;
        using var watch = parts.Save.Clicked.SubscribeSafe(_ => saves++);

        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Up);
        var wrapped = driver.Host.MenuFocus;
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Space);
        var inSubmenu = driver.Host.Menus.Count;
        _ = driver.Key(Key.Escape);
        var afterEscape = driver.Host.Menus.Count;
        _ = driver.Key(Key.Left);
        var afterLeft = driver.Host.IsMenuOpen;
        _ = driver.Key(Key.Space);
        var closed = driver.Host.IsMenuOpen;
        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Space);
        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Escape);

        await Assert.That(wrapped).IsEqualTo(parts.Quit);
        await Assert.That(inSubmenu).IsEqualTo(1 + 1);
        await Assert.That(afterEscape).IsEqualTo(1);
        await Assert.That(afterLeft).IsTrue();
        await Assert.That(closed).IsFalse();
        await Assert.That(saves).IsEqualTo(1);
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that Left and Right from a menu at the top move across the bar, and that other keys are taken without effect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveAcrossTheBar()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);

        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Left);
        var wrapped = driver.Host.Menus[0].Source;
        _ = driver.Key(Key.Right);
        var back = driver.Host.Menus[0].Source;
        var other = driver.Key(Key.A);
        var unknown = ElementMenus.Key(driver.Host, (Key)ushort.MaxValue);

        await Assert.That(unknown).IsTrue();
        await Assert.That(wrapped).IsEqualTo(parts.ViewMenu);
        await Assert.That(back).IsEqualTo(parts.File);
        await Assert.That(other).IsTrue();
    }

    /// <summary>Verifies that a menu shown on its own ignores Left and Right, and a pointer and typed text over it are used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShownMenu_IgnoresBarKeys()
    {
        var column = new Column();
        column.Add(new Label { Text = "Body" });
        using var driver = new ElementDriver(column, Width, Height);
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Copy" });
        menu.Add(new MenuItem { Text = "Paste", Shortcut = "Ctrl+V" });
        driver.Host.ShowMenu(menu, 1, 1);

        var left = driver.Key(Key.Right);
        var typed = driver.Send(WindowEventKind.TextInput, 0, 0, 'x', KeyModifiers.None);
        var up = driver.Send(WindowEventKind.PointerUp, 1, 1, (uint)PointerButtons.Left, KeyModifiers.None);
        var scrolled = driver.Send(WindowEventKind.Scrolled, 1, 1, 0, KeyModifiers.None);
        driver.Paint();
        _ = driver.Key(Key.Escape);

        await Assert.That(left).IsTrue();
        await Assert.That(typed).IsTrue();
        await Assert.That(up).IsTrue();
        await Assert.That(scrolled).IsFalse();
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that a submenu opens to the left when there is no room on the right.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Submenu_OpensLeftWhenThereIsNoRoom()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        var menu = new Menu();
        var more = new MenuItem { Text = "More" };
        more.Add(new MenuItem { Text = "A very long item name to widen the menu" });
        menu.Add(more);
        driver.Host.ShowMenu(menu, Width, 1);

        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Right);

        await Assert.That(driver.Host.Menus.Count).IsEqualTo(1 + 1);
        await Assert.That(driver.Host.Menus[1].Bounds.X).IsLessThan(driver.Host.Menus[0].Bounds.X);
    }

    /// <summary>Verifies that shortcuts need the right keys and modifiers and a usable item, and that F10 needs a menu bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shortcut_NeedsAUsableMatchingItem()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        var plain = new Column();
        plain.Add(new Label { Text = "No bar" });
        using var bare = new ElementDriver(plain, Width, Height);

        var wrongKey = ElementMenus.Shortcut(driver.Host, Key.A, KeyModifiers.Control);
        var wrongModifier = ElementMenus.Shortcut(driver.Host, Key.S, KeyModifiers.Alt);
        var disabled = ElementMenus.Shortcut(driver.Host, Key.D, KeyModifiers.Control);
        var found = ElementMenus.Shortcut(driver.Host, Key.S, KeyModifiers.Control);
        var noBar = ElementMenus.OpenFirst(bare.Host);
        var noMenus = bare.Key(Key.F10);
        var chord = bare.Key(Key.S, KeyModifiers.Control);

        await Assert.That(wrongKey).IsFalse();
        await Assert.That(wrongModifier).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(found).IsTrue();
        await Assert.That(noBar).IsFalse();
        await Assert.That(noMenus).IsFalse();
        await Assert.That(chord).IsFalse();
        await Assert.That(static () => ElementMenus.Shortcut(null!, Key.S, KeyModifiers.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a bar with only unusable titles opens nothing, and a title with no menu closes the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bar_SkipsUnusableTitles()
    {
        var off = new MenuItem { Text = "Off", IsEnabled = false };
        off.Add(new MenuItem { Text = "Never" });
        var empty = new MenuItem { Text = "Empty" };
        var bar = new MenuBar();
        bar.Add(off);
        bar.Add(empty);
        var column = new Column();
        column.Add(bar);
        using var driver = new ElementDriver(column, Width, Height);

        var none = driver.Key(Key.F10);
        driver.Click(empty);
        driver.Click(off);
        var lastTitle = new MenuItem { Text = "Last" };
        lastTitle.Add(new MenuItem { Text = "One" });
        bar.Add(lastTitle);
        driver.Layout();
        ElementMenus.OpenFromBar(driver.Host, bar, lastTitle);
        _ = driver.Key(Key.Right);

        await Assert.That(none).IsFalse();
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
        await Assert.That(() => ElementMenus.OpenFromBar(null!, bar, empty)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementMenus.OpenFromBar(driver.Host, bar, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that menus and bars draw, with checked, radio, heading, disabled and shortcut rows and a hidden title.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ShowsEveryKindOfRow()
    {
        var parts = Window();
        var hidden = new MenuItem { Text = "Hidden", IsVisible = false };
        hidden.Add(new MenuItem { Text = "Never" });
        parts.Bar.Add(hidden);
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);

        driver.Paint();

        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(static () => ElementMenus.Draw(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementMenus.DrawBar(null!, null!, parts.Bar)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementMenus.DrawBar(null!, driver.Host, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a shortcut label is written from the key once and kept, and written again when the key changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShortcutOf_WritesAndKeepsTheLabel()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        var item = new MenuItem { Text = "Find", ShortcutKey = Key.F, ShortcutModifiers = KeyModifiers.Control };

        var first = ElementMenus.ShortcutOf(driver.Host, item);
        var again = ElementMenus.ShortcutOf(driver.Host, item);
        item.ShortcutKey = Key.G;
        var changed = ElementMenus.ShortcutOf(driver.Host, item);
        var written = ElementMenus.ShortcutOf(driver.Host, new MenuItem { Shortcut = "Ctrl+X" });
        var none = ElementMenus.ShortcutOf(driver.Host, new());

        await Assert.That(first).Contains("F");
        await Assert.That(again).IsEqualTo(first);
        await Assert.That(changed).Contains("G");
        await Assert.That(written).IsEqualTo("Ctrl+X");
        await Assert.That(none).IsEmpty();
    }

    /// <summary>Verifies that a layout keeps an open submenu beside its row, and closes it once its row is hidden, drawing the hidden row as nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reflow_KeepsASubmenuOnlyWhileItsRowShows()
    {
        var parts = Window();
        var export = (MenuItem)parts.File.Children[ExportRow];
        using var driver = new ElementDriver(parts.Window, Width, Height);
        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Right);
        var opened = driver.Host.Menus.Count;

        driver.Resize(Width, Height - 1);
        var kept = driver.Host.Menus.Count;
        export.IsVisible = false;
        driver.Layout();
        driver.Paint();

        await Assert.That(opened).IsEqualTo(1 + 1);
        await Assert.That(kept).IsEqualTo(1 + 1);
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a menu from a menu button, and one shown on its own, stay at their place when the window changes size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reflow_KeepsButtonAndShownMenusInPlace()
    {
        var button = new MenuButton { Text = "Options" };
        button.Add(new MenuItem { Text = "One" });
        var column = new Column();
        column.Add(button);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Click(button);
        var under = driver.Host.Menus[0].Bounds.Y;
        driver.Resize(Width, Height - 1);
        var afterButton = driver.Host.Menus[0].Bounds.Y;
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Copy" });
        driver.Host.ShowMenu(menu, 1, 1);
        driver.Resize(Width, Height);

        await Assert.That(afterButton).IsEqualTo(under);
        await Assert.That(driver.Host.Menus[0].Bounds.Y).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies a reader with menus open: a point off every menu finds no row, an item of a closed menu keeps its own box and cannot
    /// be chosen, and an item of an open submenu can.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_ReachesOnlyOpenRows()
    {
        var parts = Window();
        var export = (MenuItem)parts.File.Children[ExportRow];
        var pdf = (MenuItem)export.Children[0];
        var night = (MenuItem)parts.ViewMenu.Children[0];
        using var driver = new ElementDriver(parts.Window, Width, Height);
        using var reader = ElementAccessibility.Attach(driver.Host);
        driver.Click(parts.File);
        var exportRow = ElementMenus.RowBounds(driver.Host.Look, driver.Host.Menus[0], ExportRow);
        _ = driver.Move(exportRow.X + 1, exportRow.Y + 1);

        var off = ElementMenus.Hit(driver.Host, Width - 1, Height - 1);
        var closedBox = reader.Get(reader.IdOf(night))!.Bounds;
        var closedChosen = reader.DoAction(reader.IdOf(night), 0);
        var chosen = reader.DoAction(reader.IdOf(pdf), 0);

        await Assert.That(off).IsNull();
        await Assert.That(closedBox.Width).IsEqualTo((int)night.Bounds.Width);
        await Assert.That(closedChosen).IsFalse();
        await Assert.That(chosen).IsTrue();
        await Assert.That(driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that an empty menu, and the edge of any menu, has no row to find, and a pointer over a menu shown on its own keeps it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hit_FindsNoRowInAnEmptyMenuOrAnEdge()
    {
        var column = new Column();
        column.Add(new Label { Text = "Body" });
        using var driver = new ElementDriver(column, Width, Height);
        driver.Host.ShowMenu(new(), 1, 1);
        var bounds = driver.Host.Menus[0].Bounds;

        var middle = ElementMenus.Hit(driver.Host, bounds.X + (bounds.Width / Pair), bounds.Y + (bounds.Height / Pair));
        var edge = ElementMenus.Hit(driver.Host, bounds.X, bounds.Y);
        var moved = driver.Move(bounds.X + 1, bounds.Y + 1);

        await Assert.That(middle).IsNull();
        await Assert.That(edge).IsNull();
        await Assert.That(moved).IsTrue();
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
    }

    /// <summary>Verifies that a menu in a window with no room draws only its frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_WithNoRoom_DrawsNoRows()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);
        driver.Resize(0, Height);

        driver.Paint();

        await Assert.That(driver.Host.Menus[0].Bounds.Width).IsEqualTo(0);
    }

    /// <summary>Verifies that Right from the menu of a title taken off its bar opens the bar's next title from the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_FromARemovedTitle_StartAtTheFirst()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Click(parts.File);
        _ = parts.Bar.Remove(parts.File);

        _ = driver.Key(Key.Right);

        await Assert.That(driver.Host.Menus[0].Source).IsSameReferenceAs(parts.ViewMenu);
    }

    /// <summary>Verifies that Enter, Space and Right open a lit submenu, Enter and Space with nothing lit choose nothing, and Right on a plain row moves along the bar.</summary>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Enter)]
    [Arguments(Key.Space)]
    [Arguments(Key.Right)]
    public async Task Keys_OpenOnlyALitSubmenu(Key key)
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Width, Height);
        driver.Host.OpenMenusOnHover = false;
        ElementMenus.OpenFromBar(driver.Host, parts.Bar, parts.File);
        driver.Host.Menus[0].Highlight = -1;

        _ = driver.Key(key);
        var unlit = driver.Host.Menus.Count > 0 ? driver.Host.Menus[0].Source : null;
        ElementMenus.OpenFromBar(driver.Host, parts.Bar, parts.File);
        driver.Host.Menus[0].Highlight = 0;
        _ = driver.Key(key);
        var plain = driver.Host.IsMenuOpen ? driver.Host.Menus[0].Source : null;
        ElementMenus.OpenFromBar(driver.Host, parts.Bar, parts.File);
        driver.Host.Menus[0].Highlight = ExportRow;
        _ = driver.Key(key);

        await Assert.That(unlit).IsSameReferenceAs(key == Key.Right ? parts.ViewMenu : parts.File);
        await Assert.That(plain).IsSameReferenceAs(key == Key.Right ? parts.ViewMenu : null);
        await Assert.That(driver.Host.Menus[^1].Source).IsSameReferenceAs(parts.File.Children[ExportRow]);
    }

    /// <summary>Verifies that pointing at a disabled row with a submenu lights it but keeps its submenu shut, and moving off a menu shown on its own keeps it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_OnADisabledSubmenu_KeepsItShut()
    {
        var column = new Column();
        column.Add(new Label { Text = "Body" });
        using var driver = new ElementDriver(column, Width, Height);
        var menu = new Menu();
        var off = new MenuItem { Text = "More", IsEnabled = false };
        off.Add(new MenuItem { Text = "Inner" });
        menu.Add(off);
        driver.Host.ShowMenu(menu, 1, 1);
        var row = ElementMenus.RowBounds(driver.Host.Look, driver.Host.Menus[0], 0);

        _ = driver.Move(row.X + 1, row.Y + 1);
        var lit = driver.Host.Menus[0].Highlight;
        _ = driver.Move(Width - 1, Height - 1);

        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(1);
    }

    /// <summary>Builds a window with a File menu of every kind of row and a View menu.</summary>
    /// <returns>The parts.</returns>
    private static MenuWindow Window()
    {
        var open = new MenuItem { Text = "Open…", Shortcut = "Ctrl+O" };
        var save = new MenuItem { Text = "Save", ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };
        var off = new MenuItem { Text = "Off", IsEnabled = false, ShortcutKey = Key.D, ShortcutModifiers = KeyModifiers.Control };
        var export = new MenuItem { Text = "Export" };
        export.Add(new MenuItem { Text = "As PDF" });
        export.Add(new MenuItem { Text = "As text" });
        var quit = new MenuItem { Text = "Quit", Shortcut = "Ctrl+Q" };
        var file = new MenuItem { Text = "File" };
        file.Add(open);
        file.Add(save);
        file.Add(export);
        file.Add(new Separator());
        file.Add(new MenuItem { Text = "Section", IsHeading = true });
        file.Add(off);
        file.Add(new MenuItem { Text = "Checked", IsCheckable = true, IsChecked = true });
        file.Add(new MenuItem { Text = "Radio", Group = "g", IsChecked = true });
        file.Add(quit);
        var view = new MenuItem { Text = "View" };
        view.Add(new MenuItem { Text = "Night", IsCheckable = true });
        var bar = new MenuBar();
        bar.Add(file);
        bar.Add(view);
        var window = new Column();
        window.Add(bar);
        window.Add(new Label { Text = "A document" });
        return new(window, bar, file, view, save, off, quit);
    }
}
