// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Items;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>The views of a collection's items in a panel, kept in the collection's order, with the item each view shows.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemViewList: {Count} items")]
public sealed class ItemViewList<TItem> : IDisposable
{
    /// <summary>The panel.</summary>
    private readonly IPanel _panel;

    /// <summary>Builds and binds one item's view.</summary>
    private readonly Func<TItem, BoundView?> _create;

    /// <summary>Takes a failure.</summary>
    private readonly Action<Exception> _onError;

    /// <summary>The items, in order.</summary>
    private readonly List<TItem?> _items = [];

    /// <summary>The views, one per item.</summary>
    private readonly List<BoundView> _views = [];

    /// <summary>The collection followed, or <see langword="null"/>.</summary>
    private IEnumerable<TItem?>? _collection;

    /// <summary>What to end with the collection, or <see langword="null"/>.</summary>
    private IDisposable? _owned;

    /// <summary>Follows the collection's changes, or <see langword="null"/>.</summary>
    private CollectionFollower? _following;

    /// <summary>Asks lazy items for more as the end of the views comes near, or <see langword="null"/>.</summary>
    private EndWatch? _end;

    /// <summary>Selects an index in the panel, or <see langword="null"/> when no selection is followed.</summary>
    private Action<int>? _select;

    /// <summary>The item to keep selected.</summary>
    private TItem? _selected;

    /// <summary>Initializes a new instance of the <see cref="ItemViewList{TItem}"/> class.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="create">Builds and binds one item's view.</param>
    /// <param name="onError">Takes a failure.</param>
    public ItemViewList(IPanel panel, Func<TItem, BoundView?> create, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(onError);
        _panel = panel;
        _create = create;
        _onError = onError;
    }

    /// <summary>Gets the number of items.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or sets the subscription to the binding that gives the collections, ended with the list.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Gets the item at a place, or the type's default when there is none.</summary>
    /// <param name="index">The place.</param>
    /// <returns>The item.</returns>
    public TItem? ItemAt(int index) => index >= 0 && index < _items.Count ? _items[index] : default;

    /// <summary>Gets the item a view's top element shows, or the type's default when it shows none.</summary>
    /// <param name="root">The view's top element.</param>
    /// <returns>The item.</returns>
    public TItem? ItemOf(IElement? root)
    {
        for (var i = 0; i < _views.Count; i++)
        {
            if (ReferenceEquals(_views[i].Root, root))
            {
                return _items[i];
            }
        }

        return default;
    }

    /// <summary>Gets the place of an item, or -1.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The place.</returns>
    public int IndexOf(TItem? item) => item is null ? -1 : _items.IndexOf(item);

    /// <summary>Keeps the panel's selection on an item as the item and the collection change.</summary>
    /// <param name="selected">The item to select, or <see langword="null"/> for none.</param>
    /// <param name="select">Selects a place in the panel, or -1 for none.</param>
    /// <param name="onError">Takes a failure of the source.</param>
    /// <returns>The subscription; dispose it to stop following.</returns>
    public IDisposable FollowSelection(IObservable<TItem?> selected, Action<int> select, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(onError);
        _select = select;
        return selected.SubscribeSafe(Select, onError);
    }

    /// <summary>Selects an item.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    public void Select(TItem? item)
    {
        _selected = item;
        _select?.Invoke(IndexOf(item));
    }

    /// <summary>Replaces every view with the views of a new collection, and follows its changes.</summary>
    /// <param name="collection">The collection, or <see langword="null"/>.</param>
    public void Reset(IEnumerable<TItem?>? collection)
    {
        Leave();
        var opened = ItemSources.Open(collection, _onError);
        _collection = opened.Collection;
        _owned = opened.Owned;
        _following = CollectionFollower.Follow(opened.Collection, OnCollectionChanged);
        Rebuild();
        if (opened.Collection is not ILazyItems<TItem> lazy)
        {
            return;
        }

        _end = new();
        _ = _end.Neared.SubscribeSafe(_ => lazy.LoadMore(), _onError);
        _panel.ElementState.EndWatch = _end;
        if (lazy.Count > 0)
        {
            return;
        }

        lazy.LoadMore();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        Leave();
        _collection = null;
        Clear();
        _select = null;
    }

    /// <summary>Applies one change of the collection.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="args">The change.</param>
    public void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        try
        {
            Apply(args);
        }
        catch (Exception failure)
        {
            _onError(failure);
        }

        _select?.Invoke(IndexOf(_selected));
    }

    /// <summary>Applies a change: in place when it says where, otherwise by building every view again.</summary>
    /// <param name="args">The change.</param>
    public void Apply(NotifyCollectionChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add when args.NewItems is { } added && args.NewStartingIndex >= 0:
            {
                InsertAll(args.NewStartingIndex, added);
                return;
            }

            case NotifyCollectionChangedAction.Remove when args.OldItems is { } removed && args.OldStartingIndex >= 0:
            {
                RemoveRange(args.OldStartingIndex, removed.Count);
                return;
            }

            case NotifyCollectionChangedAction.Replace when args.NewItems is { } same && Holds(args.NewStartingIndex, same):
            {
                // The items say that something in them changed, which their views follow themselves.
                return;
            }

            case NotifyCollectionChangedAction.Replace when args is { OldItems: { } old, NewItems: { } added } && args.NewStartingIndex >= 0:
            {
                RemoveRange(args.NewStartingIndex, old.Count);
                InsertAll(args.NewStartingIndex, added);
                return;
            }

            case NotifyCollectionChangedAction.Move when args.OldItems is { Count: 1 } && args.OldStartingIndex >= 0 && args.NewStartingIndex >= 0:
            {
                Move(args.OldStartingIndex, args.NewStartingIndex);
                return;
            }

            default:
            {
                Rebuild();
                return;
            }
        }
    }

    /// <summary>Stops following the collection's changes.</summary>
    private void Leave()
    {
        _following?.Dispose();
        _following = null;
        _owned?.Dispose();
        _owned = null;
        _end?.Dispose();
        _end = null;
        _panel.ElementState.EndWatch = null;
    }

    /// <summary>Builds every view again from the collection.</summary>
    private void Rebuild()
    {
        Clear();
        if (_collection is { } collection)
        {
            var index = 0;
            foreach (var item in collection)
            {
                Insert(index, item);
                index++;
            }
        }

        _select?.Invoke(IndexOf(_selected));
    }

    /// <summary>Gets whether items are the ones already shown from a place on.</summary>
    /// <param name="index">The place.</param>
    /// <param name="items">The items.</param>
    /// <returns><see langword="true"/> when every view stays.</returns>
    private bool Holds(int index, IList items)
    {
        if (index < 0 || index + items.Count > _items.Count)
        {
            return false;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (!ReferenceEquals(_items[index + i], items[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Inserts the views of new items.</summary>
    /// <param name="index">The place of the first.</param>
    /// <param name="added">The items.</param>
    private void InsertAll(int index, IList added)
    {
        for (var i = 0; i < added.Count; i++)
        {
            Insert(index + i, (TItem?)added[i]);
        }
    }

    /// <summary>Builds the view of an item and puts it at a place in the panel; an item with no view gets a hidden spacer so places still match.</summary>
    /// <param name="index">The place.</param>
    /// <param name="item">The item.</param>
    private void Insert(int index, TItem? item)
    {
        var view = (item is null ? null : _create(item)) ?? new BoundView(new Spacer { IsVisible = false }, new ReactiveUI.Primitives.Disposables.MultipleDisposable());
        var at = Math.Min(index, _items.Count);
        _items.Insert(at, item);
        _views.Insert(at, view);
        _panel.Add(view.Root);
        if (at < _items.Count - 1)
        {
            Panels.MoveChild(_panel, view.Root, at);
        }
    }

    /// <summary>Removes the views of a run of items.</summary>
    /// <param name="index">The place of the first.</param>
    /// <param name="count">How many.</param>
    private void RemoveRange(int index, int count)
    {
        for (var i = Math.Min(index + count, _items.Count) - 1; i >= index; i--)
        {
            var view = _views[i];
            _views.RemoveAt(i);
            _items.RemoveAt(i);
            _ = _panel.Remove(view.Root);
            view.Dispose();
        }
    }

    /// <summary>Moves an item's view to a new place.</summary>
    /// <param name="from">Its old place.</param>
    /// <param name="to">Its new place.</param>
    private void Move(int from, int to)
    {
        if (from >= _items.Count || to >= _items.Count || from == to)
        {
            return;
        }

        var item = _items[from];
        var view = _views[from];
        _items.RemoveAt(from);
        _views.RemoveAt(from);
        _items.Insert(to, item);
        _views.Insert(to, view);
        Panels.MoveChild(_panel, view.Root, to);
    }

    /// <summary>Removes every view.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Clear() => RemoveRange(0, _items.Count);
}
