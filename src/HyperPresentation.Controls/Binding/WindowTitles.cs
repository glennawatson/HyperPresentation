// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>Shows a layout's bound title as the title of the window its tree runs in.</summary>
public static class WindowTitles
{
    /// <summary>Sets the window title of a tree's host to each title, once the tree is in a window.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <param name="titles">The titles; none shows an empty title.</param>
    /// <param name="onError">Takes a failure of the titles.</param>
    /// <returns>The subscription; dispose it to stop following.</returns>
    public static IDisposable Follow(IElement root, IObservable<string?> titles, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(onError);

        // A title given before the tree is in a window waits on the top element for the host the tree attaches to, as when a
        // view is bound and then opened in a new window.
        return titles.SubscribeSafe(
            title =>
            {
                if (ElementChanges.Owner(root) is { } host)
                {
                    host.Title = title ?? string.Empty;
                }
                else if (root.Parent is null)
                {
                    root.ElementState.WaitingTitle = title ?? string.Empty;
                }
            },
            onError);
    }
}
