// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Fills a list view, combo box, table or tile view from a collection of items that a layout's <c>itemList</c> binds: each item is read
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
        var rows = new ItemList<TItem>(list, text, onError);
        rows.Source = sources.SubscribeSafe(rows.Reset, onError);
        return rows;
    }

    /// <summary>Fills a table from the collections a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="table">The table.</param>
    /// <param name="sources">The collections, or <see langword="null"/> for none.</param>
    /// <param name="cells">Gives the text of an item's cells, in the columns' order.</param>
    /// <param name="onError">Takes a failure of the source or of reading an item.</param>
    /// <returns>The rows; dispose them to empty the element and end the binding.</returns>
    public static ItemList<TItem> Bind<TItem>(
        ICellRows table,
        IObservable<IEnumerable<TItem?>?> sources,
        Func<TItem, IReadOnlyList<string>> cells,
        Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(onError);
        var rows = new ItemList<TItem>(table, cells, onError);
        rows.Source = sources.SubscribeSafe(rows.Reset, onError);
        return rows;
    }

    /// <summary>Fills a tile view from the collections a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="tiles">The tile view.</param>
    /// <param name="sources">The collections, or <see langword="null"/> for none.</param>
    /// <param name="tile">Gives an item's caption and picture.</param>
    /// <param name="onError">Takes a failure of the source or of reading an item.</param>
    /// <returns>The rows; dispose them to empty the element and end the binding.</returns>
    public static ItemList<TItem> Bind<TItem>(ITileRows tiles, IObservable<IEnumerable<TItem?>?> sources, Func<TItem, Tile> tile, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(onError);
        var rows = new ItemList<TItem>(tiles, tile, onError);
        rows.Source = sources.SubscribeSafe(rows.Reset, onError);
        return rows;
    }
}
