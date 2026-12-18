// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The elements drawn over a window's contents: dialogs, popups, context menus and toasts. No panel lists them among its
/// children, so screen readers find them as children of the window.
/// </summary>
public static class AccessibleOverlays
{
    /// <summary>Gets whether an element is a child of the window rather than of a panel.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the window lists it.</returns>
    public static bool IsOverlay(ElementHost host, IElement element)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(element);
        return element == host.Dialog
            || (host.Toast is { Region: { } toast } && toast == element)
            || IsRootOf(host.StackedDialogs, element)
            || IsPopupLayer(host, element)
            || (host.IsMenuOpen && host.Menus[0].Source == element && element is Menu);
    }

    /// <summary>Adds the overlays to the window's children, the lowest first.</summary>
    /// <param name="host">The host.</param>
    /// <param name="elements">The list that receives them.</param>
    public static void AddTo(ElementHost host, List<IElement> elements)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(elements);
        foreach (var layer in host.StackedDialogs)
        {
            elements.Add(layer.Root);
        }

        if (host.Dialog is { } dialog)
        {
            elements.Add(dialog);
        }

        AddPopups(host, elements);

        if (host.IsMenuOpen && host.Menus[0].Source is Menu menu)
        {
            elements.Add(menu);
        }

        if (host.Toast is { Region: { } toast })
        {
            elements.Add(toast);
        }
    }

    /// <summary>Tells whether an element is a popup or card shown over the window.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is one a screen reader lists under the window.</returns>
    private static bool IsPopupLayer(ElementHost host, IElement element) =>
        element == host.HoverCard || ((element == host.Popup || IsRootOf(host.StackedPopups, element)) && !IsListedByOwner(element));

    /// <summary>Adds the popups and the card shown over the window.</summary>
    /// <param name="host">The host.</param>
    /// <param name="elements">Where they go.</param>
    private static void AddPopups(ElementHost host, List<IElement> elements)
    {
        foreach (var layer in host.StackedPopups)
        {
            if (!IsListedByOwner(layer.Root))
            {
                elements.Add(layer.Root);
            }
        }

        if (host.Popup is { } popup && !IsListedByOwner(popup))
        {
            elements.Add(popup);
        }

        if (host.HoverCard is { } card)
        {
            elements.Add(card);
        }
    }

    /// <summary>A date picker and a field with suggestions list their own popups.</summary>
    /// <param name="popup">The popup.</param>
    /// <returns>Whether the popup's owner lists it.</returns>
    private static bool IsListedByOwner(IElement popup) => popup.Parent is DatePicker or TextField;

    /// <summary>Gets whether an element is the root of a layer set aside under a newer one.</summary>
    /// <param name="layers">The layers.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsRootOf(List<StackedLayer> layers, IElement element)
    {
        for (var i = 0; i < layers.Count; i++)
        {
            if (layers[i].Root == element)
            {
                return true;
            }
        }

        return false;
    }
}
