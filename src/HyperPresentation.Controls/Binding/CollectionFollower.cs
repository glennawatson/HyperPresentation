// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Follows the changes of a collection, whichever way it reports them: as an <c>ObservableCollection&lt;T&gt;</c> does, or as the
/// <c>BindingList&lt;T&gt;</c> of WinForms does.
/// </summary>
[DebuggerDisplay("CollectionFollower: {_collection}")]
internal sealed class CollectionFollower : IDisposable
{
    /// <summary>Takes each change.</summary>
    private readonly NotifyCollectionChangedEventHandler _changed;

    /// <summary>The collection, or <see langword="null"/> once it is no longer followed.</summary>
    private object? _collection;

    /// <summary>Initializes a new instance of the <see cref="CollectionFollower"/> class.</summary>
    /// <param name="collection">The collection.</param>
    /// <param name="changed">Takes each change.</param>
    private CollectionFollower(object collection, NotifyCollectionChangedEventHandler changed)
    {
        _collection = collection;
        _changed = changed;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        switch (_collection)
        {
            case INotifyCollectionChanged changes:
            {
                changes.CollectionChanged -= _changed;
                break;
            }

            case IBindingList list:
            {
                list.ListChanged -= OnListChanged;
                break;
            }
        }

        _collection = null;
    }

    /// <summary>Follows a collection's changes.</summary>
    /// <param name="collection">The collection, or <see langword="null"/>.</param>
    /// <param name="changed">Takes each change.</param>
    /// <returns>What ends the following, or <see langword="null"/> for a collection that reports no changes.</returns>
    internal static CollectionFollower? Follow(object? collection, NotifyCollectionChangedEventHandler changed)
    {
        switch (collection)
        {
            case INotifyCollectionChanged changes:
            {
                changes.CollectionChanged += changed;
                return new(collection, changed);
            }

            case IBindingList list:
            {
                var follower = new CollectionFollower(collection, changed);
                list.ListChanged += follower.OnListChanged;
                return follower;
            }

            default:
            {
                return null;
            }
        }
    }

    /// <summary>Hands on a binding list's change.</summary>
    /// <param name="sender">The list.</param>
    /// <param name="change">The change.</param>
    private void OnListChanged(object? sender, ListChangedEventArgs change)
    {
        if (sender is not IBindingList list)
        {
            return;
        }

        var at = change.NewIndex;
        var isThere = at >= 0 && at < list.Count;
        _changed(sender, change.ListChangedType switch
        {
            ListChangedType.ItemAdded when isThere => new(NotifyCollectionChangedAction.Add, list[at], at),
            ListChangedType.ItemChanged when isThere => new(NotifyCollectionChangedAction.Replace, list[at], list[at], at),
            ListChangedType.ItemMoved when isThere => new(NotifyCollectionChangedAction.Move, list[at], at, change.OldIndex),

            // A binding list does not say what it removed, only where it was.
            ListChangedType.ItemDeleted when at >= 0 => new(NotifyCollectionChangedAction.Remove, (object?)null, at),
            _ => new(NotifyCollectionChangedAction.Reset),
        });
    }
}
