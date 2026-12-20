// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Fills a panel with one view per item of a collection for the code a JSON layout generates, and keeps it in step: a collection
/// that implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> adds, removes, moves and replaces views
/// as its items change, and a new collection from the binding replaces them all.
/// </summary>
public static class ItemViews
{
    /// <summary>Fills a panel from the collections a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="panel">The panel; it holds only the item views.</param>
    /// <param name="sources">The collections, or <see langword="null"/> for none.</param>
    /// <param name="create">Builds and binds the view of one item, or gives <see langword="null"/> when the item has none.</param>
    /// <param name="onError">Takes a failure of the source or of building a view.</param>
    /// <returns>The item views; dispose them to empty the panel and end their bindings.</returns>
    public static ItemViewList<TItem> Bind<TItem>(IPanel panel, IObservable<IEnumerable<TItem?>?> sources, Func<TItem, BoundView?> create, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(onError);
        var list = new ItemViewList<TItem>(panel, create, onError);
        list.Source = sources.SubscribeSafe(list.Reset, onError);
        return list;
    }
}
