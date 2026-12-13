// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>Opens the context menu of an element, or of the nearest panel above it that has one, for a right click or the keyboard.</summary>
public static class ElementContextMenus
{
    /// <summary>Finds the menu that opens on an element: its own, or the nearest panel's above it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The menu, or <see langword="null"/> when neither it nor a panel above it has one.</returns>
    public static Menu? Find(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (var at = element; at is not null; at = at.Parent)
        {
            if (at.ContextMenu is { } menu)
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
        return Innermost(host.InputRoot, x, y) is { } target && Open(host, target, x, y);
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

        var bounds = focused.Bounds;
        return Open(host, focused, bounds.X, bounds.Bottom);
    }

    /// <summary>Opens the context menu of an element at a point, signalling the menu first.</summary>
    /// <param name="host">The host.</param>
    /// <param name="target">The element the menu opens on.</param>
    /// <param name="x">Where the menu's top left goes, across.</param>
    /// <param name="y">Where the menu's top left goes, down.</param>
    /// <returns><see langword="true"/> when the element or a panel above it has a menu and it opened.</returns>
    public static bool Open(ElementHost host, IElement target, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!ElementInput.IsUsable(target) || Find(target) is not { } menu)
        {
            return false;
        }

        menu.SignalOpened(target);
        host.ShowMenu(menu, x, y);
        return true;
    }

    /// <summary>Finds the innermost shown element under a point, a panel included where no child of it is there.</summary>
    /// <param name="element">The tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The element, or <see langword="null"/> outside the tree.</returns>
    internal static IElement? Innermost(IElement element, double x, double y)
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
                if (ElementPanels.Shows(panel, children[i]) && Innermost(children[i], x, y) is { } inner)
                {
                    return inner;
                }
            }
        }

        return element;
    }
}
