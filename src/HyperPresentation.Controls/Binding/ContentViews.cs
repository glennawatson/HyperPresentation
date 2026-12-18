// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Shows the view of one view model in a panel for the code a JSON layout generates, and swaps it for the view of each new view
/// model the binding gives. The layout generator picks the view from the view model's type, so a panel can show any of several.
/// </summary>
public static class ContentViews
{
    /// <summary>Shows the view of the view model a binding gives.</summary>
    /// <typeparam name="T">The view model type.</typeparam>
    /// <param name="panel">The panel; it holds only the view.</param>
    /// <param name="sources">The view models, or <see langword="null"/> for none.</param>
    /// <param name="create">Builds and binds the view of one view model, or gives <see langword="null"/> when it has none.</param>
    /// <param name="onError">Takes a failure of the source or of building a view.</param>
    /// <returns>The shown view; dispose it to empty the panel and end its bindings.</returns>
    public static ContentViewSlot<T> Bind<T>(IPanel panel, IObservable<T?> sources, Func<T, BoundView?> create, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(onError);
        var slot = new ContentViewSlot<T>(panel, create, onError);
        slot.Source = sources.SubscribeSafe(slot.Show, onError);
        return slot;
    }
}
