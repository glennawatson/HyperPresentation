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

    /// <summary>The rows scrolled by one wheel notch.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>Subpixel wheel changes smaller than this do not move the popup.</summary>
    private const double Still = 0.01;

    /// <summary>Draws the open menus over the window, the first opened first.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    public static void Draw(IFramePass pass, ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        for (var i = FirstShown(host); i < host.Menus.Count; i++)
        {
            DrawPopup(pass, host, host.Menus[i]);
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
        SurfacePainter.Bar(pass, host.Look, bar.Bounds, ElementBars.EdgeOf(bar));
        var open = host.MenuBarOpen == bar && host.Menus.Count > 0 ? host.Menus[0].Source : null;
        for (var i = 0; i < bar.Children.Count; i++)
        {
            if (bar.Children[i] is not MenuItem title || !title.IsVisible)
            {
                continue;
            }

            var state = ElementPainter.StateOf(host, title) | (title == open ? ControlState.Checked : ControlState.None);
            MenuPainter.Title(pass, host.Look, title.Bounds, host.AccessKeysShown ? title.Access : title.Access with { Index = -1 }, state);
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
        host.PointerAt = new(x, y, 0, 0);
        if (ElementMenuScrolling.Drag(host, x, y))
        {
            return true;
        }

        var depth = MenuAt(host, x, y);
        if (depth < 0)
        {
            _ = host.OpenMenusOnHover && SwitchBarAt(host, x, y);
            return true;
        }

        var open = host.Menus[depth];
        var row = RowAt(host.Look, open, x, y);
        if (row == open.Highlight && depth == host.Menus.Count - 1)
        {
            return true;
        }

        CloseBelow(host, depth);
        Light(host, open, row, true);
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
        host.PointerAt = new(x, y, 0, 0);
        var depth = MenuAt(host, x, y);
        if (depth < 0)
        {
            if (host.OpenMenusOnHover || !SwitchBarAt(host, x, y))
            {
                host.CloseMenus();
            }

            return true;
        }

        var open = host.Menus[depth];
        if (ElementMenuScrolling.Press(host, open, x, y))
        {
            // A submenu stays beside the row that opened it, so it closes when the row moves.
            CloseBelow(host, depth);
            return true;
        }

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

            case Core.Input.Key.Home or Core.Input.Key.End:
            {
                Light(host, open, NextRow(open, -1, key == Core.Input.Key.Home ? 1 : -1), false);
                break;
            }

            // Choosing a row with a submenu opens it, as Right does.
            case Core.Input.Key.Enter or Core.Input.Key.Space:
            {
                Choose(host, depth, open.Highlight);
                break;
            }

            case Core.Input.Key.Right when Item(open, open.Highlight) is { HasSubmenu: true } item:
            {
                OpenSubmenu(host, open, item, true);
                break;
            }

            default:
            {
                return ChooseByAccessKey(host, key, depth) || Across(host, key, depth);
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
        if (ShortcutItem(host, key, held) is not { } item)
        {
            return false;
        }

        item.Click();
        return true;
    }

    /// <summary>Finds the item whose shortcut a key is, among the menus of the window's menu bars.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>The first such item that can be used, or <see langword="null"/>.</returns>
    public static MenuItem? ShortcutItem(ElementHost host, Key key, KeyModifiers held)
    {
        ArgumentNullException.ThrowIfNull(host);
        return FindShortcut(host, host.Content, new(key, held));
    }

    /// <summary>Opens the first menu of the window's first menu bar, as Alt or F10 does.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when a menu opened.</returns>
    public static bool OpenFirst(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return FindBar(host.Content) is { } bar && FirstTitle(bar, 0, 1) is { } title && OpenLit(host, bar, title);
    }

    /// <summary>Opens the menu of the window's first menu bar whose title has a key as its access key, as Alt with the key does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when a menu opened.</returns>
    public static bool OpenByAccessKey(ElementHost host, Key key)
    {
        if (key == Core.Input.Key.Other || FindBar(host.Content) is not { } bar)
        {
            return false;
        }

        foreach (var child in bar.Children)
        {
            if (child is MenuItem { IsVisible: true } title && title.Access.Key == key)
            {
                return OpenLit(host, bar, title);
            }
        }

        return false;
    }

    /// <summary>Scrolls the visible menu at the pointer without moving the tree beneath it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="amount">Wheel movement, positive up.</param>
    /// <returns>Whether the popup scrolled.</returns>
    public static bool ScrollWheel(ElementHost host, int amount)
    {
        var at = host.PointerAt;
        var depth = MenuAt(host, at.X, at.Y);
        if (depth < 0)
        {
            return false;
        }

        var open = host.Menus[depth];
        var step = amount * (double)host.Look.Metrics.RowHeight * RowsPerNotch / Windowing.Windows.WindowEvent.ScrollNotch;
        var next = Math.Clamp(open.Scroll - step, 0, Most(host.Look, open));
        if (Math.Abs(next - open.Scroll) < Still)
        {
            return false;
        }

        CloseBelow(host, depth);
        open.Scroll = next;
        SetHighlight(host, open, RowAt(host.Look, open, at.X, at.Y));
        return true;
    }

    /// <summary>Opens a menu of a panel's children with its top left corner at a point, kept inside the viewport.</summary>
    /// <param name="host">The host.</param>
    /// <param name="source">The menu or item.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    public static void Open(ElementHost host, IPanel source, double x, double y)
    {
        var back = !host.OpenMenusOnHover && host.Menus.Count > 0 ? host.MenuBack : null;
        var open = new OpenMenu(source, new(x, y, 0, 0), back);
        ResizePopup(host, open, x, y);
        host.Menus.Add(open);
        host.Invalidate(false);
    }

    /// <summary>Fits the open popup chain to the current window and text size.</summary>
    /// <param name="host">The host.</param>
    public static void Reflow(ElementHost host)
    {
        var root = host.Menus[0];
        var anchor = RootAnchor(host, root);
        ResizePopup(host, root, anchor.X, anchor.Bottom);
        FitFocus(host.Look, root);
        for (var i = 1; i < host.Menus.Count; i++)
        {
            var parent = host.Menus[i - 1];
            var open = host.Menus[i];
            if (Item(parent, parent.Highlight) != open.Source)
            {
                CloseBelow(host, i - 1);
                return;
            }

            var at = SubmenuAnchor(host, parent, open.Source);
            ResizePopup(host, open, at.X, at.Y);
            FitFocus(host.Look, open);
        }
    }

    /// <summary>Finds the popup item under a screen reader's hit test.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The window x position.</param>
    /// <param name="y">The window y position.</param>
    /// <returns>The item, or null outside the actionable rows.</returns>
    public static MenuItem? Hit(ElementHost host, double x, double y)
    {
        var depth = MenuAt(host, x, y);
        return depth < 0 ? null : Item(host.Menus[depth], RowAt(host.Look, host.Menus[depth], x, y));
    }

    /// <summary>Activates a menu row through the same path as the pointer and keyboard.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item a screen reader chose.</param>
    /// <returns>Whether it belongs to a visible popup.</returns>
    public static bool Activate(ElementHost host, MenuItem item)
    {
        for (var depth = FirstShown(host); depth < host.Menus.Count; depth++)
        {
            var row = IndexOf(host.Menus[depth], item);
            if (row < 0)
            {
                continue;
            }

            Choose(host, depth, row);
            return true;
        }

        return false;
    }

    /// <summary>Finds the clipped bounds of a menu item for an accessibility node.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <returns>The clipped row bounds, or the ordinary bounds when not in an open popup.</returns>
    public static LayoutRect AccessibleBounds(ElementHost host, MenuItem item)
    {
        for (var depth = FirstShown(host); depth < host.Menus.Count; depth++)
        {
            var open = host.Menus[depth];
            var row = IndexOf(open, item);
            if (row >= 0)
            {
                return RowBounds(host.Look, open, row).Intersect(RowsArea(host.Look, open));
            }
        }

        return item.Bounds;
    }

    /// <summary>Gets the box of a row of an open menu.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The menu.</param>
    /// <param name="index">The row.</param>
    /// <returns>The row's box.</returns>
    public static LayoutRect RowBounds(ControlLook look, OpenMenu open, int index)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(open);
        var area = RowsArea(look, open);
        var y = area.Y - open.Scroll;
        for (var i = 0; i < index; i++)
        {
            y += HeightOf(look, open.At(i));
        }

        return new(area.X, y, area.Width, HeightOf(look, open.At(index)));
    }

    /// <summary>Gets the shortcut label a menu item shows: its own, or one written from its key the platform's way, kept on the item.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <returns>The label, or empty.</returns>
    public static string ShortcutOf(ElementHost host, MenuItem item)
    {
        var chord = ElementKeyBindings.ShortcutOf(host, item);
        if (item.Shortcut.Length > 0 || chord.IsEmpty)
        {
            return item.Shortcut;
        }

        var conventions = host.Conventions;
        var wanted = new ShortcutWritten(chord.Key, chord.Modifiers, conventions.SymbolShortcuts);
        if (wanted != item.WrittenFor || item.WrittenShortcut.Length == 0)
        {
            item.WrittenFor = wanted;
            item.WrittenShortcut = Conventions.ShortcutLabels.Label(conventions, chord.Key, chord.Modifiers);
        }

        return item.WrittenShortcut;
    }

    /// <summary>Gets the rows' viewport inside the popup and its overflow indicator.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The popup.</param>
    /// <returns>The rows' viewport.</returns>
    internal static LayoutRect RowsArea(ControlLook look, OpenMenu open)
    {
        var bounds = open.Bounds;
        var gap = ElementLayout.ListGap(look);
        var side = Math.Min(gap, bounds.Width * Ink.Half * Ink.Half);
        var edge = Math.Min(gap, bounds.Height * Ink.Half * Ink.Half);
        var height = bounds.Height - edge - edge;
        var bar = open.Extent > height ? Math.Min(look.Metrics.ScrollBarWidth, bounds.Width * Ink.Half) : 0;
        return new(bounds.X + side, bounds.Y + edge, Math.Max(0, bounds.Width - side - side - bar), height);
    }

    /// <summary>Draws one popup, clipping rows to the viewport and skipping rows that do not show.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="open">The open popup.</param>
    private static void DrawPopup(IFramePass pass, ElementHost host, OpenMenu open)
    {
        var look = host.Look;
        MenuPainter.Popup(pass, look, open.Bounds);
        var area = RowsArea(look, open);
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        pass.SetClip(area);
        DrawRows(pass, host, open, area);
        Clipping.Restore(pass, host.Clip);
        ElementMenuScrolling.Draw(pass, host, open);
    }

    /// <summary>Walks the visible rows in paint order without remeasuring preceding rows.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="open">The open popup.</param>
    /// <param name="area">The row viewport.</param>
    private static void DrawRows(IFramePass pass, ElementHost host, OpenMenu open, in LayoutRect area)
    {
        var look = host.Look;
        var y = area.Y - open.Scroll;
        var columns = ElementMenuRows.ColumnsOf(open.Source);
        for (var i = 0; i < open.Count && y < area.Bottom; i++)
        {
            var child = open.At(i);
            var height = HeightOf(look, child);
            var row = new LayoutRect(area.X, y, area.Width, height);
            y += height;
            if (height <= 0 || y <= area.Y)
            {
                continue;
            }

            if (child is not MenuItem { IsSeparator: false } item)
            {
                MenuPainter.Separator(pass, look, row);
                continue;
            }

            var state = ElementInput.IsUsable(item) ? ControlState.None : ControlState.Disabled;
            state |= i == open.Highlight ? ControlState.Hovered : ControlState.None;
            state |= item.IsChecked ? ControlState.Checked : ControlState.None;
            MenuPainter.Row(pass, look, row, ElementMenuRows.RowOf(host, item, columns), state);
        }
    }

    /// <summary>Places the popup inside the window, preserving its scroll offset where it still fits.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The popup.</param>
    /// <param name="x">The requested left edge.</param>
    /// <param name="y">The requested top edge.</param>
    private static void ResizePopup(ElementHost host, OpenMenu open, double x, double y)
    {
        var size = SizeOf(host, open.Source);
        var back = open.Back is null ? 0 : host.Look.Metrics.RowHeight;
        var gap = ElementLayout.ListGap(host.Look);
        var viewport = host.Viewport;
        var width = Math.Min(size.Width, viewport.Width);
        var height = Math.Min(size.Height + back, viewport.Height);
        var left = Math.Clamp(Math.Round(x), viewport.X, viewport.Right - width);
        var top = Math.Clamp(Math.Round(y), viewport.Y, viewport.Bottom - height);
        open.Extent = size.Height + back - gap - gap;
        open.Bounds = new(left, top, width, height);
        open.Scroll = Math.Clamp(open.Scroll, 0, Most(host.Look, open));
    }

    /// <summary>Reanchors a popup after its opening control moves.</summary>
    /// <param name="host">The host.</param>
    /// <param name="root">The top popup.</param>
    /// <returns>The opening control's bounds, or the original point for a standalone popup.</returns>
    private static LayoutRect RootAnchor(ElementHost host, OpenMenu root) => root.Source switch
    {
        MenuButton button => button.Bounds with { Height = button.Bounds.Height + ElementLayout.ListGap(host.Look) },

        // Only a bar opens a menu of an item at the top, and it is closed with the bar.
        MenuItem title => title.Bounds,
        _ => root.Anchor,
    };

    /// <summary>Gets the greatest valid offset in the popup.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The popup.</param>
    /// <returns>The offset at the end of the rows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Most(ControlLook look, OpenMenu open) => Math.Max(0, open.Extent - RowsArea(look, open).Height);

    /// <summary>Scrolls the selected row into view after keyboard navigation or reflow.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The popup.</param>
    private static void FitFocus(ControlLook look, OpenMenu open)
    {
        if (Item(open, open.Highlight) is null)
        {
            open.Highlight = -1;
            return;
        }

        var area = RowsArea(look, open);
        var row = RowBounds(look, open, open.Highlight);
        var by = row.Y < area.Y || row.Height > area.Height ? row.Y - area.Y : Math.Max(0, row.Bottom - area.Bottom);
        open.Scroll = Math.Clamp(open.Scroll + by, 0, Most(look, open));
    }

    /// <summary>Measures a menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="source">The menu or item.</param>
    /// <returns>The size.</returns>
    private static ControlSize SizeOf(ElementHost host, IPanel source)
    {
        var look = host.Look;
        var gap = ElementLayout.ListGap(look);
        var width = (double)look.Metrics.ButtonMinWidth * NarrowestParts;
        var height = 0.0;
        var children = source.Children;
        var columns = ElementMenuRows.ColumnsOf(source);
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            height += HeightOf(look, child);
            if (child is MenuItem { IsVisible: true, IsSeparator: false } item)
            {
                width = Math.Max(width, MenuPainter.MeasureRow(look, ElementMenuRows.RowOf(host, item, columns)).Width);
            }
        }

        return new(Math.Ceiling(width + gap + gap), Math.Ceiling(height + gap + gap));
    }

    /// <summary>Gets the height of a row: a separator's or an item's.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The row's element.</param>
    /// <returns>The height.</returns>
    private static double HeightOf(ControlLook look, IElement child)
    {
        if (!child.IsVisible)
        {
            return 0;
        }

        return child is MenuItem { IsSeparator: false } ? look.Metrics.RowHeight : MenuPainter.SeparatorHeight(look);
    }

    /// <summary>Gets the item of a row, or <see langword="null"/> for a separator.</summary>
    /// <param name="open">The menu.</param>
    /// <param name="index">The row.</param>
    /// <returns>The item.</returns>
    private static MenuItem? Item(OpenMenu open, int index) =>
        index >= 0 && index < open.Count && open.At(index) is MenuItem { IsHeading: false, IsSeparator: false, IsVisible: true } item ? item : null;

    /// <summary>Gets the innermost open menu under a point.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The menu's depth, or -1 outside every menu.</returns>
    private static int MenuAt(ElementHost host, double x, double y)
    {
        var first = FirstShown(host);
        for (var i = host.Menus.Count - 1; i >= first; i--)
        {
            if (host.Menus[i].Bounds.Contains(x, y))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the first visible popup, skipping replaced menus in explicit-activation mode.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The first visible depth.</returns>
    private static int FirstShown(ElementHost host) => host.OpenMenusOnHover ? 0 : Math.Max(0, host.Menus.Count - 1);

    /// <summary>Gets the item row under a point of an open menu.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The menu.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row, or -1 for none or a separator.</returns>
    private static int RowAt(ControlLook look, OpenMenu open, double x, double y)
    {
        var area = RowsArea(look, open);
        if (!area.Contains(x, y))
        {
            return -1;
        }

        var bottom = area.Y - open.Scroll;
        for (var i = 0; i < open.Count; i++)
        {
            bottom += HeightOf(look, open.At(i));
            if (y < bottom)
            {
                return Item(open, i) is not null ? i : -1;
            }
        }

        return -1;
    }

    /// <summary>Sets the highlight without opening a submenu or changing the scroll.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="row">The row.</param>
    private static void SetHighlight(ElementHost host, OpenMenu open, int row)
    {
        open.Highlight = row;
        host.Invalidate(false);
    }

    /// <summary>Lights a row, opening its submenu when asked.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="row">The row.</param>
    /// <param name="fromPointer">Whether the pointer, rather than keyboard navigation, chose the highlight.</param>
    private static void Light(ElementHost host, OpenMenu open, int row, bool fromPointer)
    {
        SetHighlight(host, open, row);
        if (!fromPointer)
        {
            FitFocus(host.Look, open);
            return;
        }

        if (host.OpenMenusOnHover && Item(open, row) is { HasSubmenu: true } item)
        {
            OpenSubmenu(host, open, item, false);
        }
    }

    /// <summary>Opens the submenu of the lit row beside it: to its right, or its left when the right has no room.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    /// <param name="item">The lit row's item, which has a submenu.</param>
    /// <param name="lightFirst">Whether to light the submenu's first row, as the keyboard does.</param>
    private static void OpenSubmenu(ElementHost host, OpenMenu open, MenuItem item, bool lightFirst)
    {
        // The pointer lights a disabled row too, and its submenu stays shut.
        if (!ElementInput.IsUsable(item))
        {
            return;
        }

        var at = SubmenuAnchor(host, open, item);
        Open(host, item, at.X, at.Y);
        if (lightFirst)
        {
            Light(host, host.Menus[^1], NextRow(host.Menus[^1], -1, 1), false);
        }
    }

    /// <summary>Anchors a cascade beside its row or a replacement at the root popup's position.</summary>
    /// <param name="host">The host.</param>
    /// <param name="parent">The originating popup.</param>
    /// <param name="source">The submenu's children.</param>
    /// <returns>The popup's origin.</returns>
    private static LayoutRect SubmenuAnchor(ElementHost host, OpenMenu parent, IPanel source)
    {
        if (!host.OpenMenusOnHover)
        {
            return host.Menus[0].Bounds;
        }

        // A cascade opens from, and reflows beside, its parent's lit row, so the parent always has one.
        var row = RowBounds(host.Look, parent, parent.Highlight);
        var gap = ElementLayout.ListGap(host.Look);
        var width = SizeOf(host, source).Width;
        var right = parent.Bounds.Right - gap;
        var x = right + width <= host.Viewport.Right ? right : parent.Bounds.X + gap - width;
        return new(x, row.Y - gap, 0, 0);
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

        if (item == open.Back)
        {
            CloseBelow(host, depth - 1);
            return;
        }

        if (item.HasSubmenu)
        {
            CloseBelow(host, depth);
            open.Highlight = row;
            OpenSubmenu(host, open, item, true);
            return;
        }

        host.CloseMenus();
        item.Click();
    }

    /// <summary>Opens a bar title's menu with its first row lit.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="title">The title.</param>
    /// <returns><see langword="true"/> when a menu opened; a title with no menu, or one that cannot be used, opens none.</returns>
    private static bool OpenLit(ElementHost host, MenuBar bar, MenuItem title)
    {
        OpenFromBar(host, bar, title);
        if (host.Menus.Count == 0)
        {
            return false;
        }

        Light(host, host.Menus[0], NextRow(host.Menus[0], -1, 1), false);
        return true;
    }

    /// <summary>Chooses the first item of the innermost open menu whose access key a key is, as a click would.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="depth">The innermost menu's depth.</param>
    /// <returns><see langword="true"/> when an item has the key.</returns>
    private static bool ChooseByAccessKey(ElementHost host, Key key, int depth)
    {
        var open = host.Menus[depth];
        for (var row = 0; key != Core.Input.Key.Other && row < open.Count; row++)
        {
            if (open.At(row) is not MenuItem { IsVisible: true } item || item.Access.Key != key)
            {
                continue;
            }

            Choose(host, depth, row);
            return true;
        }

        return false;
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
    /// <returns>Whether a different title opened.</returns>
    private static bool SwitchBarAt(ElementHost host, double x, double y)
    {
        if (host.MenuBarOpen is not { } bar || !bar.Bounds.Contains(x, y))
        {
            return false;
        }

        foreach (var child in bar.Children)
        {
            if (child is not MenuItem { HasSubmenu: true } title || !title.Bounds.Contains(x, y) || host.Menus[0].Source == title || !ElementInput.IsUsable(title))
            {
                continue;
            }

            OpenFromBar(host, bar, title);
            return true;
        }

        return false;
    }

    /// <summary>Gets the next usable item row in a direction, wrapping, skipping separators and disabled items.</summary>
    /// <param name="open">The menu.</param>
    /// <param name="from">The row to start from, or -1.</param>
    /// <param name="step">1 for down, -1 for up.</param>
    /// <returns>The row, or -1 when the menu has none.</returns>
    private static int NextRow(OpenMenu open, int from, int step)
    {
        var count = open.Count;
        var start = from < 0 && step < 0 ? 0 : from;
        for (var n = 1; n <= count; n++)
        {
            var i = (((start + (n * step)) % count) + count) % count;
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

    /// <summary>Gets an item's row index in a popup.</summary>
    /// <param name="open">The open popup.</param>
    /// <param name="item">The item.</param>
    /// <returns>The row, or -1 when the item is not in the popup.</returns>
    private static int IndexOf(OpenMenu open, MenuItem item)
    {
        for (var row = 0; row < open.Count; row++)
        {
            if (open.At(row) == item)
            {
                return row;
            }
        }

        return -1;
    }

    /// <summary>Finds the first menu bar of a tree.</summary>
    /// <param name="element">The tree.</param>
    /// <returns>The bar, or <see langword="null"/>.</returns>
    private static MenuBar? FindBar(IElement element)
    {
        if (element is MenuBar bar)
        {
            return bar;
        }

        if (element is not IPanel panel || element is MenuItem)
        {
            return null;
        }

        foreach (var child in panel.Children)
        {
            if (child.IsVisible && FindBar(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets whether an item answers to its shortcut: it can be used, or only the menu bar it is on is hidden, as a window that covers the screen hides it.</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool AnswersKeys(MenuItem item)
    {
        for (IElement? at = item; at is not null; at = at.Parent)
        {
            if (!at.IsEnabled || (!at.IsVisible && at is not MenuBar))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds a usable item of a tree's menu bars whose shortcut is a key.</summary>
    /// <param name="host">The host, whose key bindings give an item's chords.</param>
    /// <param name="element">The tree.</param>
    /// <param name="pressed">The chord pressed.</param>
    /// <returns>The item, or <see langword="null"/>.</returns>
    private static MenuItem? FindShortcut(ElementHost host, IElement element, KeyChord pressed)
    {
        if (element is MenuItem { HasSubmenu: false } item)
        {
            return !pressed.IsEmpty && ElementKeyBindings.Matches(host, item, pressed) && AnswersKeys(item) ? item : null;
        }

        if (element is not IPanel panel)
        {
            return null;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (FindShortcut(host, children[i], pressed) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
