// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Opens, draws and drives menus: the menus of a menu bar, menus shown on their own, and the submenus of either. The pointer
/// lights rows and opens submenus, a click chooses an item and a click outside closes them all; the arrows move along a menu
/// and in and out of submenus and across a bar's titles, Enter or Space chooses, and Escape closes one menu.
/// </summary>
public static class ElementMenus
{
    /// <summary>The parts of the narrowest button a menu is at least as wide as.</summary>
    private const int NarrowestParts = 2;

    /// <summary>Draws the open menus over the window, the first opened first.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    public static void Draw(IFramePass pass, ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var look = host.Look;
        foreach (var open in host.Menus)
        {
            MenuPainter.Popup(pass, look, open.Bounds);
            var items = open.Source.Children;
            for (var i = 0; i < items.Count; i++)
            {
                var row = RowBounds(look, open, i);
                if (items[i] is not MenuItem item)
                {
                    MenuPainter.Separator(pass, look, row);
                    continue;
                }

                var state = ElementInput.IsUsable(item) ? ControlState.None : ControlState.Disabled;
                state |= i == open.Highlight ? ControlState.Hovered : ControlState.None;
                state |= item.IsChecked ? ControlState.Checked : ControlState.None;
                MenuPainter.Row(pass, look, row, RowOf(host, item), state);
            }
        }
    }

    /// <summary>Draws a menu bar: the header strip and its titles, the open one pressed.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="bar">The bar.</param>
    public static void DrawBar(IFramePass pass, ElementHost host, MenuBar bar)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(bar);
        SurfacePainter.HeaderBar(pass, host.Look, bar.Bounds);
        var open = host.MenuBarOpen == bar && host.Menus.Count > 0 ? host.Menus[0].Source : null;
        for (var i = 0; i < bar.Children.Count; i++)
        {
            if (bar.Children[i] is not MenuItem title || !title.IsVisible)
            {
                continue;
            }

            var state = ElementPainter.StateOf(host, title) | (title == open ? ControlState.Checked : ControlState.None);
            ToolButtonPainter.Draw(pass, host.Look, title.Bounds, title.Text, state);
        }
    }

    /// <summary>Opens the menu of a bar's title under it, closing any menu open before.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="title">The title.</param>
    public static void OpenFromBar(ElementHost host, MenuBar bar, MenuItem title)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(title);
        host.CloseMenus();
        if (!title.HasSubmenu || !ElementInput.IsUsable(title))
        {
            return;
        }

        host.MenuBarOpen = bar;
        Open(host, title, title.Bounds.X, title.Bounds.Bottom);
    }

    /// <summary>Handles the pointer moving while menus are open: lights the row under it, opening its submenu, or switches the bar's menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/>, as open menus take the pointer.</returns>
    public static bool PointerMoved(ElementHost host, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        var depth = MenuAt(host, x, y);
        if (depth < 0)
        {
            SwitchBarAt(host, x, y);
            return true;
        }

        var open = host.Menus[depth];
        var row = RowAt(host.Look, open, x, y);
        if (row == open.Highlight && depth == host.Menus.Count - 1)
        {
            return true;
        }

        CloseBelow(host, depth);
        Light(host, open, row);
        return true;
    }

    /// <summary>Handles a press while menus are open: chooses the item under it, or closes every menu when it is outside them.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/>, as open menus take the press.</returns>
    public static bool PointerDown(ElementHost host, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        var depth = MenuAt(host, x, y);
        if (depth < 0)
        {
            host.CloseMenus();
            return true;
        }

        var open = host.Menus[depth];
        var row = RowAt(host.Look, open, x, y);
        if (row >= 0)
        {
            Choose(host, depth, row);
        }

        return true;
    }

    /// <summary>Handles a key while menus are open.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/>, as open menus take every key.</returns>
    public static bool Key(ElementHost host, Key key)
    {
        ArgumentNullException.ThrowIfNull(host);
        var depth = host.Menus.Count - 1;
        var open = host.Menus[depth];
        switch (key)
        {
            case Core.Input.Key.Down or Core.Input.Key.Up:
            {
                Light(host, open, NextRow(open, open.Highlight, key == Core.Input.Key.Down ? 1 : -1), false);
                break;
            }

            case Core.Input.Key.Enter or Core.Input.Key.Space or Core.Input.Key.Right when open.Highlight >= 0 && Item(open, open.Highlight) is { HasSubmenu: true }:
            {
                OpenSubmenu(host, open, true);
                break;
            }

            case Core.Input.Key.Enter or Core.Input.Key.Space:
            {
                Choose(host, depth, open.Highlight);
                break;
            }

            default:
            {
                return Across(host, key, depth);
            }
        }

        return true;
    }

    /// <summary>Chooses the item whose shortcut a key is, among the menus of the window's menu bars.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when an item was chosen.</returns>
    public static bool Shortcut(ElementHost host, Key key, KeyModifiers held)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (FindShortcut(host.Content, key, held) is not { } item)
        {
            return false;
        }

        item.Click();
        return true;
    }

    /// <summary>Opens the first menu of the window's first menu bar, as Alt or F10 does.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when a menu opened.</returns>
    public static bool OpenFirst(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (FindBar(host.Content) is not { } bar || FirstTitle(bar, 0, 1) is not { } title)
        {
            return false;
        }

        OpenFromBar(host, bar, title);
        if (host.Menus.Count == 0)
        {
            // The title has no menu to open.
            return false;
        }

        Light(host, host.Menus[0], NextRow(host.Menus[0], -1, 1), false);
        return true;
    }

    /// <summary>Opens a menu of a panel's children with its top left corner at a point, kept inside the viewport.</summary>
    /// <param name="host">The host.</param>
    /// <param name="source">The menu or item.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    internal static void Open(ElementHost host, Panel source, double x, double y)
    {
        var size = SizeOf(host, source);
        var viewport = host.Viewport;
        var left = Math.Max(viewport.X, Math.Min(x, viewport.Right - size.Width));
        var top = Math.Max(viewport.Y, Math.Min(y, viewport.Bottom - size.Height));
        host.Menus.Add(new(source, new(Math.Round(left), Math.Round(top), size.Width, size.Height)));
        host.Invalidate(false);
    }

    /// <summary>Gets the box of a row of an open menu.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The menu.</param>
    /// <param name="index">The row.</param>
    /// <returns>The row's box.</returns>
    internal static LayoutRect RowBounds(ControlLook look, OpenMenu open, int index)
    {
        var gap = ElementLayout.ListGap(look);
        var y = open.Bounds.Y + gap;
        var items = open.Source.Children;
        for (var i = 0; i < index; i++)
        {
            y += HeightOf(look, items[i]);
        }

        return new(open.Bounds.X + gap, y, open.Bounds.Width - gap - gap, HeightOf(look, items[index]));
    }

    /// <summary>Gets the shortcut label a menu item shows: its own, or one written from its key the platform's way, kept on the item.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <returns>The label, or empty.</returns>
    internal static string ShortcutOf(ElementHost host, MenuItem item)
    {
        if (item.Shortcut.Length > 0 || item.ShortcutKey == Core.Input.Key.Other)
        {
            return item.Shortcut;
        }

        var conventions = host.Conventions;
        var wanted = new ShortcutWritten(item.ShortcutKey, item.ShortcutModifiers, conventions.SymbolShortcuts);
        if (wanted != item.WrittenFor || item.WrittenShortcut.Length == 0)
        {
            item.WrittenFor = wanted;
            item.WrittenShortcut = Conventions.ShortcutLabels.Label(conventions, item.ShortcutKey, item.ShortcutModifiers);
        }

        return item.WrittenShortcut;
    }

    /// <summary>Measures a menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="source">The menu or item.</param>
    /// <returns>The size.</returns>
    private static ControlSize SizeOf(ElementHost host, Panel source)
    {
        var look = host.Look;
        var gap = ElementLayout.ListGap(look);
        var width = (double)look.Metrics.ButtonMinWidth * NarrowestParts;
        var height = 0.0;
        foreach (var child in source.Children)
        {
            height += HeightOf(look, child);
            if (child is MenuItem item)
            {
                width = Math.Max(width, MenuPainter.MeasureRow(look, RowOf(host, item)).Width);
            }
        }

        return new(Math.Ceiling(width + gap + gap), Math.Ceiling(height + gap + gap));
    }

    /// <summary>Gets the height of a row: a separator's or an item's.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The row's element.</param>
    /// <returns>The height.</returns>
    private static double HeightOf(ControlLook look, Element child) => child is MenuItem ? look.Metrics.RowHeight : MenuPainter.SeparatorHeight(look);

    /// <summary>Gets the item of a row, or <see langword="null"/> for a separator.</summary>
    /// <param name="open">The menu.</param>
    /// <param name="index">The row.</param>
    /// <returns>The item.</returns>
    private static MenuItem? Item(OpenMenu open, int index) =>
        index >= 0 && index < open.Source.Children.Count && open.Source.Children[index] is MenuItem { IsHeading: false } item ? item : null;

    /// <summary>Gets what an item's row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <returns>The row.</returns>
    private static MenuRow RowOf(ElementHost host, MenuItem item) =>
        new(item.Text, ShortcutOf(host, item), item.IsCheckable || item.Group.Length > 0, item.HasSubmenu) { Glyph = item.Glyph, IsRadio = item.Group.Length > 0, IsHeading = item.IsHeading };

    /// <summary>Gets the innermost open menu under a point.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The menu's depth, or -1 outside every menu.</returns>
    private static int MenuAt(ElementHost host, double x, double y)
    {
        for (var i = host.Menus.Count - 1; i >= 0; i--)
        {
            if (host.Menus[i].Bounds.Contains(x, y))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the item row under a point of an open menu.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The menu.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row, or -1 for none or a separator.</returns>
    private static int RowAt(ControlLook look, OpenMenu open, double x, double y)
    {
        for (var i = 0; i < open.Source.Children.Count; i++)
        {
            if (RowBounds(look, open, i).Contains(x, y))
            {
                return open.Source.Children[i] is MenuItem { IsHeading: false } ? i : -1;
            }
        }

        return -1;
    }

    /// <summary>Lights a row from the pointer, opening its submenu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="row">The row.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Light(ElementHost host, OpenMenu open, int row) => Light(host, open, row, true);

    /// <summary>Lights a row, opening its submenu when asked.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="row">The row.</param>
    /// <param name="openSubmenu">Whether to open the row's submenu, as pointing at it does.</param>
    private static void Light(ElementHost host, OpenMenu open, int row, bool openSubmenu)
    {
        open.Highlight = row;
        host.Invalidate(false);
        if (openSubmenu && Item(open, row) is { HasSubmenu: true } && ElementInput.IsUsable(open.Source.Children[row]))
        {
            OpenSubmenu(host, open, false);
        }
    }

    /// <summary>Opens the submenu of the lit row beside it: to its right, or its left when the right has no room.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="lightFirst">Whether to light the submenu's first row, as the keyboard does.</param>
    private static void OpenSubmenu(ElementHost host, OpenMenu open, bool lightFirst)
    {
        if (Item(open, open.Highlight) is not { HasSubmenu: true } item)
        {
            return;
        }

        var row = RowBounds(host.Look, open, open.Highlight);
        var gap = ElementLayout.ListGap(host.Look);
        var width = SizeOf(host, item).Width;
        var right = open.Bounds.Right - gap;
        var x = right + width <= host.Viewport.Right ? right : open.Bounds.X + gap - width;
        Open(host, item, x, row.Y - gap);
        if (lightFirst)
        {
            Light(host, host.Menus[^1], NextRow(host.Menus[^1], -1, 1), false);
        }
    }

    /// <summary>Closes the menus opened from a menu, leaving that menu open.</summary>
    /// <param name="host">The host.</param>
    /// <param name="depth">The menu's depth.</param>
    private static void CloseBelow(ElementHost host, int depth)
    {
        if (host.Menus.Count <= depth + 1)
        {
            return;
        }

        host.Menus.RemoveRange(depth + 1, host.Menus.Count - depth - 1);
        host.Invalidate(false);
    }

    /// <summary>Chooses the item of a row: opens its submenu, or closes every menu and signals the item.</summary>
    /// <param name="host">The host.</param>
    /// <param name="depth">The menu's depth.</param>
    /// <param name="row">The row.</param>
    private static void Choose(ElementHost host, int depth, int row)
    {
        var open = host.Menus[depth];
        if (Item(open, row) is not { } item || !ElementInput.IsUsable(item))
        {
            return;
        }

        if (item.HasSubmenu)
        {
            CloseBelow(host, depth);
            open.Highlight = row;
            OpenSubmenu(host, open, true);
            return;
        }

        host.CloseMenus();
        item.Click();
    }

    /// <summary>Handles Left, Right and Escape: in and out of submenus, across a bar's titles, and closing menus.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="depth">The innermost menu's depth.</param>
    /// <returns><see langword="true"/>, as open menus take every key.</returns>
    private static bool Across(ElementHost host, Key key, int depth)
    {
        if (key == Core.Input.Key.Escape || (key == Core.Input.Key.Left && depth > 0))
        {
            if (depth == 0)
            {
                host.CloseMenus();
            }
            else
            {
                CloseBelow(host, depth - 1);
            }

            return true;
        }

        if (key is Core.Input.Key.Left or Core.Input.Key.Right)
        {
            NextBarMenu(host, key == Core.Input.Key.Right ? 1 : -1);
        }

        return true;
    }

    /// <summary>Opens the menu of the bar's next or previous title, with its first row lit.</summary>
    /// <param name="host">The host.</param>
    /// <param name="step">1 for the title to the right, -1 for the left.</param>
    private static void NextBarMenu(ElementHost host, int step)
    {
        if (host.MenuBarOpen is not { } bar || host.Menus[0].Source is not MenuItem current || FirstTitle(bar, IndexOf(bar, current) + step, step) is not { } next)
        {
            return;
        }

        OpenFromBar(host, bar, next);
        if (host.Menus.Count > 0)
        {
            Light(host, host.Menus[0], NextRow(host.Menus[0], -1, 1), false);
        }
    }

    /// <summary>Switches the bar's open menu to the title under the pointer, as moving along a bar with a menu open does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    private static void SwitchBarAt(ElementHost host, double x, double y)
    {
        if (host.MenuBarOpen is not { } bar || !bar.Bounds.Contains(x, y))
        {
            return;
        }

        foreach (var child in bar.Children)
        {
            if (child is not MenuItem title || !title.Bounds.Contains(x, y) || host.Menus[0].Source == title)
            {
                continue;
            }

            OpenFromBar(host, bar, title);
            return;
        }
    }

    /// <summary>Gets the next usable item row in a direction, wrapping, skipping separators and disabled items.</summary>
    /// <param name="open">The menu.</param>
    /// <param name="from">The row to start from, or -1.</param>
    /// <param name="step">1 for down, -1 for up.</param>
    /// <returns>The row, or -1 when the menu has none.</returns>
    private static int NextRow(OpenMenu open, int from, int step)
    {
        var count = open.Source.Children.Count;
        for (var n = 1; n <= count; n++)
        {
            var i = (((from + (n * step)) % count) + count) % count;
            if (Item(open, i) is { } item && ElementInput.IsUsable(item))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the first usable title of a bar from a place, in a direction, wrapping.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="start">The place to start at.</param>
    /// <param name="step">1 for right, -1 for left.</param>
    /// <returns>The title, or <see langword="null"/>.</returns>
    private static MenuItem? FirstTitle(MenuBar bar, int start, int step)
    {
        var count = bar.Children.Count;
        for (var n = 0; n < count; n++)
        {
            var i = (((start + (n * step)) % count) + count) % count;
            if (bar.Children[i] is MenuItem title && ElementInput.IsUsable(title))
            {
                return title;
            }
        }

        return null;
    }

    /// <summary>Gets the place of a title in its bar.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="title">The title.</param>
    /// <returns>The place, or 0.</returns>
    private static int IndexOf(MenuBar bar, MenuItem title)
    {
        for (var i = 0; i < bar.Children.Count; i++)
        {
            if (bar.Children[i] == title)
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>Finds the first menu bar of a tree.</summary>
    /// <param name="element">The tree.</param>
    /// <returns>The bar, or <see langword="null"/>.</returns>
    private static MenuBar? FindBar(Element element)
    {
        if (element is MenuBar bar)
        {
            return bar;
        }

        if (element is not Panel panel || element is MenuItem)
        {
            return null;
        }

        foreach (var child in panel.Children)
        {
            if (FindBar(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds a usable item of a tree's menu bars whose shortcut is a key.</summary>
    /// <param name="element">The tree.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>The item, or <see langword="null"/>.</returns>
    private static MenuItem? FindShortcut(Element element, Key key, KeyModifiers held)
    {
        if (element is MenuItem { HasSubmenu: false } item)
        {
            return item.ShortcutKey == key && item.ShortcutKey != Core.Input.Key.Other && item.ShortcutModifiers == held && ElementInput.IsUsable(item) ? item : null;
        }

        if (element is not Panel panel)
        {
            return null;
        }

        foreach (var child in panel.Children)
        {
            if (FindShortcut(child, key, held) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
