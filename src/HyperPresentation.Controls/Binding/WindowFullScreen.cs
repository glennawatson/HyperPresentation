// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>Makes the window a tree runs in cover its screen while a layout's bound full screen state is set.</summary>
public static class WindowFullScreen
{
    /// <summary>Sets the full screen state of a tree's host to each value, once the tree is in a window.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <param name="states">Whether the window covers its screen.</param>
    /// <param name="onError">Takes a failure of the values.</param>
    /// <returns>The subscription; dispose it to stop following.</returns>
    public static IDisposable Follow(IElement root, IObservable<bool> states, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(onError);

        // A value given before the tree is in a window waits on the top element for the host the tree attaches to.
        return states.SubscribeSafe(
            fullScreen =>
            {
                if (ElementChanges.Owner(root) is { } host)
                {
                    host.IsFullScreen = fullScreen;
                }
                else if (root.Parent is null)
                {
                    root.ElementState.WaitingFullScreen = fullScreen;
                }
            },
            onError);
    }
}
