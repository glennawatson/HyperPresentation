// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Fills a tree view from a tree of items that a layout's <c>itemTree</c> binds: each item's text and the items under it are read
/// through members the layout names, and a new set of items from the binding replaces every row.
/// </summary>
public static class ItemTrees
{
    /// <summary>Fills a tree view from the items a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="tree">The tree rows, such as a tree view.</param>
    /// <param name="sources">The items at the top, or <see langword="null"/> for none.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="children">Gives the items under an item, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure of the source or of reading an item.</param>
    /// <returns>The tree's rows; dispose them to empty the tree and end the binding.</returns>
    public static ItemTree<TItem> Bind<TItem>(
        ITreeRows tree,
        IObservable<IEnumerable<TItem?>?> sources,
        Func<TItem, string?> text,
        Func<TItem, IEnumerable<TItem?>?> children,
        Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(onError);
        var rows = new ItemTree<TItem>(tree, text, children, onError);
        rows.Source = sources.SubscribeSafe(rows.Reset, onError);
        return rows;
    }
}
