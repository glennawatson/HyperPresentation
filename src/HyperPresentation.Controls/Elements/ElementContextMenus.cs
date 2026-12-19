// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Opens the context menu of an element, or of the nearest panel above it that has one, for a right click or the keyboard.</summary>
public static class ElementContextMenus
{
    /// <summary>Half, to find the middle of a box.</summary>
    private const double Half = 0.5;

    /// <summary>Finds the menu that opens on an element: its own, or the nearest panel's above it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The menu, or <see langword="null"/> when neither it nor a panel above it has one.</returns>
    public static Menu? Find(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (var at = element; at is not null; at = at.Parent)
        {
            // A tab view's menu is about its tabs, so it does not open on what a page holds.
            if (at.ContextMenu is { } menu && (at is not TabView || at == element))
            {
                return menu;
            }
        }

        return null;
    }

    /// <summary>Opens the context menu for a right click at a point: the menu of the innermost element under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    /// <returns><see langword="true"/> when a menu opened.</returns>
    public static bool OpenAt(ElementHost host, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (Innermost(host.InputRoot, x, y) is not { } target || !ElementInput.IsUsable(target) || Find(target) is null)
        {
            return false;
        }

        // The room of a tab strip beside its tabs is about no tab, so a tab view's menu opens from a tab alone.
        if (target is TabView)
        {
            return false;
        }

        RowContext.Take(host, target, x, y);
        return Open(host, target, x, y);
    }

    /// <summary>Opens the context menu of the element with the keyboard, below its top left corner.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key is the Menu key or Shift+F10 and a menu opened.</returns>
    public static bool OpenForKey(ElementHost host, Key key, KeyModifiers held)
    {
        ArgumentNullException.ThrowIfNull(host);
        var asked = key == Key.Menu || (key == Key.F10 && (held & KeyModifiers.Shift) != 0);
        if (!asked || host.Focused is not { } focused)
        {
            return false;
        }

        if (focused is TabView tabs)
        {
            RowContext.AskForOpenTab(host.Look, tabs);
        }

        // From the keyboard a sheet view's menu is for the middle of the view, though it opens below its corner as any other does.
        var bounds = RowContext.Bounds(host.Look, focused);
        var aimX = bounds.X + (bounds.Width * Half);
        var aimY = bounds.Y + (bounds.Height * Half);
        return Open(host, focused, new(bounds.X, bounds.Bottom, 0, 0), aimX, aimY);
    }

    /// <summary>Opens the context menu of an element at a point, signalling the menu first.</summary>
    /// <param name="host">The host.</param>
    /// <param name="target">The element the menu opens on.</param>
    /// <param name="x">Where the menu's top left goes, across.</param>
    /// <param name="y">Where the menu's top left goes, down.</param>
    /// <returns><see langword="true"/> when the element or a panel above it has a menu and it opened.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool Open(ElementHost host, IElement target, double x, double y) => Open(host, target, new(x, y, 0, 0), x, y);

    /// <summary>
    /// Opens the context menu of an element at a place, for a point that may differ from it. A sheet view is told the sheet point
    /// the menu is for first, then the menu is signalled, so both can fill the menu before it is measured.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="target">The element the menu opens on.</param>
    /// <param name="place">Where the menu's top left goes, as an empty box.</param>
    /// <param name="aimX">The point the menu is for, across.</param>
    /// <param name="aimY">The point the menu is for, down.</param>
    /// <returns><see langword="true"/> when the element or a panel above it has a menu with something in it, and it opened.</returns>
    public static bool Open(ElementHost host, IElement target, in LayoutRect place, double aimX, double aimY)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!ElementInput.IsUsable(target) || Find(target) is not { } menu)
        {
            return false;
        }

        if (target is SheetView sheets)
        {
            sheets.AskContextAt(ElementSheets.PointAt(sheets, aimX, aimY));
        }

        menu.SignalOpened(target);
        if (!HasItems(menu))
        {
            return false;
        }

        host.ShowMenu(menu, place.X, place.Y);
        return true;
    }

    /// <summary>Finds the innermost shown element under a point, a panel included where no child of it is there.</summary>
    /// <param name="element">The tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The element, or <see langword="null"/> outside the tree.</returns>
    public static IElement? Innermost(IElement element, double x, double y)
    {
        if (!element.IsVisible || !element.Bounds.Contains(x, y))
        {
            return null;
        }

        if (element is IPanel panel && ElementPanels.IsOpen(panel))
        {
            var children = panel.Children;
            for (var i = children.Count - 1; i >= 0; i--)
            {
                if (IsShown(panel, children[i]) && Innermost(children[i], x, y) is { } inner)
                {
                    return inner;
                }
            }
        }

        return element;
    }

    /// <summary>Gets whether a panel shows a child. A tab view's closed pages keep the box they had when they were last open, so they are left out by name.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when the child is on show.</returns>
    private static bool IsShown(IPanel panel, IElement child) =>
        panel is TabView tabs ? tabs.SelectedPage == child : ElementPanels.Shows(panel, child);

    /// <summary>Gets whether a menu has anything to show, so one a view model left empty does not open as a bare box.</summary>
    /// <param name="menu">The menu.</param>
    /// <returns><see langword="true"/> when it has a shown item.</returns>
    private static bool HasItems(Menu menu)
    {
        for (var i = 0; i < menu.Children.Count; i++)
        {
            if (menu.Children[i].IsVisible)
            {
                return true;
            }
        }

        return false;
    }
}
