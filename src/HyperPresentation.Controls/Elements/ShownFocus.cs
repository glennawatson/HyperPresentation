// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Moves the keyboard to a field that asks for it when the part of the window it is in comes into view, such as the box of a find bar.</summary>
internal static class ShownFocus
{
    /// <summary>Gives the keyboard to the first field that asks for it in what has just been shown.</summary>
    /// <param name="element">What was shown or added.</param>
    internal static void Follow(IElement element)
    {
        if (Wanting(element) is not { } field || !ElementInput.IsUsable(field) || ElementChanges.Owner(field) is not { } host)
        {
            return;
        }

        host.Focus(field);
    }

    /// <summary>Finds the first visible field of a tree that asks for the keyboard.</summary>
    /// <param name="element">The tree.</param>
    /// <returns>The field, or <see langword="null"/> for none.</returns>
    private static TextField? Wanting(IElement element)
    {
        if (!element.IsVisible)
        {
            return null;
        }

        if (element is TextField field)
        {
            return field.TakesFocusWhenShown ? field : null;
        }

        if (element is not IPanel panel)
        {
            return null;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (Wanting(children[i]) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
