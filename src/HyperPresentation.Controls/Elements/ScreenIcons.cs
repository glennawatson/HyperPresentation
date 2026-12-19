// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Loads the baked icons of every screen in a tree of elements while the screen is on show, and lets them go when it is not. A screen is the
/// top element of a layout, so a tree has one at its top and one for each view a slot shows inside it, and a dialog, pop-up or context menu
/// shown over the window has its own. A screen is on show when it is in a
/// window and neither it nor anything above it is hidden. Each holds a lease on the window's icons: hiding a view, or taking it out of its
/// panel, lets the lease go and frees what no other screen needs, and showing it or adding it again loads them again. Disposing it lets go too.
/// </summary>
public static class ScreenIcons
{
    /// <summary>Opens the lease of every screen at or below an element that is on show and has none yet.</summary>
    /// <param name="element">The element, which is the top of a tree or a view added to one.</param>
    /// <param name="icons">The window's icons.</param>
    public static void Open(IElement element, IconSet icons)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(icons);
        if (!element.IsVisible)
        {
            return;
        }

        if (element.ElementState is { Screen: { } screen, IconLease: null } state)
        {
            state.IconLease = icons.Open(screen);
        }

        if (element is not IPanel panel)
        {
            return;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            Open(children[i], icons);
        }
    }

    /// <summary>Opens the screens of an element shown over a window, such as a dialog, a pop-up or a context menu, which is in no panel of it.</summary>
    /// <param name="host">The window.</param>
    /// <param name="shown">The element shown.</param>
    public static void OpenOver(ElementHost host, IElement shown)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(shown);
        if (host.Look.Icons is { } icons)
        {
            Open(shown, icons);
        }
    }

    /// <summary>Lets go of the lease of every screen at or below an element, which frees the icons no other screen needs.</summary>
    /// <param name="element">The element.</param>
    public static void Release(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.ElementState.ReleaseIcons();
        if (element is not IPanel panel)
        {
            return;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            Release(children[i]);
        }
    }

    /// <summary>Opens the screens of a view that was added to a tree, when the tree is in a window that has icons and the view is on show.</summary>
    /// <param name="parent">The panel the view was added to.</param>
    /// <param name="added">The view's top element.</param>
    /// <remarks>A tree that is not yet in a window loads the screens of all it holds when it goes into one.</remarks>
    public static void OpenAdded(IElement parent, IElement added)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(added);
        if (ElementChanges.Owner(parent)?.Look.Icons is { } icons && IsShown(parent))
        {
            Open(added, icons);
        }
    }

    /// <summary>Loads or lets go of the icons of the screens at or below an element whose visibility changed.</summary>
    /// <param name="element">The element, which already says whether it is visible.</param>
    public static void VisibilityChanged(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!element.IsVisible)
        {
            Release(element);
            return;
        }

        if (ElementChanges.Owner(element)?.Look.Icons is { } icons && IsShown(element))
        {
            Open(element, icons);
        }
    }

    /// <summary>Tells whether an element and everything above it is visible.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when none of them is hidden.</returns>
    private static bool IsShown(IElement element)
    {
        for (var at = element; at is not null; at = at.ElementState.Parent)
        {
            if (!at.IsVisible)
            {
                return false;
            }
        }

        return true;
    }
}
