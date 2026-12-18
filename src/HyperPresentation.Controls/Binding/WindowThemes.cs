// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>Draws the window a tree runs in with the theme a layout's <c>theme</c> member names, or its bound value gives.</summary>
public static class WindowThemes
{
    /// <summary>Sets the theme of a tree's host to each value, once the tree is in a window.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <param name="themes">The themes.</param>
    /// <param name="onError">Takes a failure of the values.</param>
    /// <returns>The subscription; dispose it to stop following.</returns>
    public static IDisposable Follow(IElement root, IObservable<ThemeKind> themes, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(themes);
        ArgumentNullException.ThrowIfNull(onError);

        // A value given before the tree is in a window waits on the top element for the host the tree attaches to.
        return themes.SubscribeSafe(
            theme =>
            {
                if (ElementChanges.Owner(root) is { } host)
                {
                    host.Theme = theme;
                }
                else if (root.Parent is null)
                {
                    root.ElementState.WaitingTheme = theme;
                }
            },
            onError);
    }
}
