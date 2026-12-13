// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Fills a list view or combo box from a collection of items that a layout's <c>itemList</c> binds: each item's text is read
/// through a member the layout names, the rows follow the collection's changes, and a new collection from the binding replaces
/// them all.
/// </summary>
public static class ItemLists
{
    /// <summary>Fills a list view or combo box from the collections a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="list">The list view or combo box.</param>
    /// <param name="sources">The collections, or <see langword="null"/> for none.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="onError">Takes a failure of the source or of reading an item.</param>
    /// <returns>The rows; dispose them to empty the element and end the binding.</returns>
    public static ItemList<TItem> Bind<TItem>(ITextRows list, IObservable<IEnumerable<TItem?>?> sources, Func<TItem, string?> text, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(onError);
        var rows = new ItemList<TItem>(list, text);
        rows.Source = sources.SubscribeSafe(rows.Reset, onError);
        return rows;
    }
}
