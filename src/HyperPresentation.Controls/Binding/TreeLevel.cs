// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Items;

namespace HyperPresentation.Controls.Binding;

/// <summary>The items under one item of an <see cref="ItemTree{TItem}"/>, or its roots: the collection they come from and the nodes made of them.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <param name="owner">The item they are under, or <see langword="null"/> for the roots.</param>
/// <param name="opened">The collection.</param>
/// <param name="nodes">The list its nodes are kept in, which is the owner's children.</param>
[DebuggerDisplay("TreeLevel: {Nodes.Count} nodes, IsRead={IsRead}")]
internal sealed class TreeLevel<TItem>(TreeBranch<TItem>? owner, OpenedItems<TItem> opened, TreeChildren nodes) : IDisposable
{
    /// <summary>Follows the collection's changes, or <see langword="null"/>.</summary>
    private CollectionFollower? _following;

    /// <summary>Takes a change of whether there are more lazy items.</summary>
    private PropertyChangedEventHandler? _moreChanged;

    /// <summary>Gets the item the items are under, or <see langword="null"/> for the roots.</summary>
    internal TreeBranch<TItem>? Owner => owner;

    /// <summary>Gets the collection, or <see langword="null"/>.</summary>
    internal IEnumerable<TItem?>? Collection => opened.Collection;

    /// <summary>Gets the collection when its items are lazy, or <see langword="null"/>.</summary>
    internal ILazyItems<TItem>? Lazy { get; } = opened.Collection as ILazyItems<TItem>;

    /// <summary>Gets the nodes, which are the owner's children.</summary>
    internal TreeChildren Nodes => nodes;

    /// <summary>Gets or sets a value indicating whether the nodes were made.</summary>
    internal bool IsRead { get; set; }

    /// <summary>Gets or sets a value indicating whether the collection has null items, which have no nodes.</summary>
    internal bool HasGaps { get; set; }

    /// <summary>Gets the node at the end that stands for items still to come, or <see langword="null"/>.</summary>
    internal TreeNode? More => nodes.Count > 0 && nodes[^1].IsMore ? nodes[^1] : null;

    /// <summary>Gets how many items have nodes.</summary>
    internal int ItemCount => nodes.Count - (More is null ? 0 : 1);

    /// <inheritdoc/>
    public void Dispose()
    {
        _following?.Dispose();
        _following = null;
        if (_moreChanged is { } changed && Lazy is INotifyPropertyChanged lazy)
        {
            lazy.PropertyChanged -= changed;
        }

        _moreChanged = null;
        opened.Owned?.Dispose();
    }

    /// <summary>Follows the collection.</summary>
    /// <param name="changed">Takes each change.</param>
    /// <param name="moreChanged">Runs when lazy items say whether there are more, or whether some are on their way.</param>
    internal void Follow(Action<TreeLevel<TItem>, System.Collections.Specialized.NotifyCollectionChangedEventArgs> changed, Action<TreeLevel<TItem>> moreChanged)
    {
        _following = CollectionFollower.Follow(opened.Collection, (_, change) => changed(this, change));
        if (Lazy is not INotifyPropertyChanged lazy)
        {
            return;
        }

        _moreChanged = (_, change) =>
        {
            if (change.PropertyName is nameof(ILazyItems<>.HasMore) or nameof(ILazyItems<>.IsLoading))
            {
                moreChanged(this);
            }
        };
        lazy.PropertyChanged += _moreChanged;
    }

    /// <summary>Gets whether there are items, or may be, reading at most one.</summary>
    /// <returns><see langword="true"/> when the owner can be opened.</returns>
    internal bool MayHaveItems()
    {
        if (Lazy is { } lazy)
        {
            return lazy.Count > 0 || lazy.HasMore;
        }

        if (opened.Collection is not { } collection)
        {
            return false;
        }

        if (collection.TryGetNonEnumeratedCount(out var count))
        {
            return count > 0;
        }

        using var items = collection.GetEnumerator();
        return items.MoveNext();
    }
}
