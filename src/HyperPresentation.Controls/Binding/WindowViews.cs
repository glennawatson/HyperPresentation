// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Shows a bound view in a window of its own, as a layout's <c>"window": true</c> interaction does: the view opens alongside the
/// window that asks, through the <see cref="ElementHost.Windows"/> of that window's tree, such as a <c>UiWindowGroup</c>.
/// </summary>
public static class WindowViews
{
    /// <summary>Shows a view in a new window.</summary>
    /// <param name="anchor">An element of the window that asks; its host's opener opens the new window.</param>
    /// <param name="create">Builds and binds the view; called when the signal is subscribed.</param>
    /// <returns>
    /// A cold signal that gives <see langword="true"/> and completes once the user closes the window; it fails when the anchor is not in
    /// a window that opens others. Unsubscribing first closes the window.
    /// </returns>
    public static IObservable<bool> Show(IElement anchor, Func<BoundView> create)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(create);
        return new CreateSignal<bool>(observer => Open(anchor, create, observer));
    }

    /// <summary>Builds the view and opens it for one subscriber.</summary>
    /// <param name="anchor">An element of the window that asks.</param>
    /// <param name="create">Builds and binds the view.</param>
    /// <param name="observer">The subscriber.</param>
    /// <returns>The subscription.</returns>
    private static IDisposable Open(IElement anchor, Func<BoundView> create, IObserver<bool> observer)
    {
        if (ElementChanges.Owner(anchor) is not { Windows: { } windows })
        {
            observer.OnError(new InvalidOperationException("The element that asks for a window is not in a window that opens others, such as one of a UiWindowGroup."));
            return new MultipleDisposable();
        }

        BoundView view;
        try
        {
            view = create();
        }
        catch (Exception failure)
        {
            observer.OnError(failure);
            return new MultipleDisposable();
        }

        return windows.Open(view.Root, view).SubscribeSafe(observer);
    }
}
