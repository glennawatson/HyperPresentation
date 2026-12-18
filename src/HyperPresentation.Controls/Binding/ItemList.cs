// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// The rows of a list view or combo box built from a collection of items, kept in step with its changes, with the item to keep
/// selected.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemList: {Count} items")]
public sealed class ItemList<TItem> : IDisposable
{
    /// <summary>The element that shows the rows.</summary>
    private readonly ITextRows _list;

    /// <summary>Gives an item's text.</summary>
    private readonly Func<TItem, string?> _text;

    /// <summary>The items each row shows, in order.</summary>
    private readonly List<TItem> _items = [];

    /// <summary>The collection followed, or <see langword="null"/>.</summary>
    private IEnumerable<TItem?>? _collection;

    /// <summary>The item to keep selected.</summary>
    private TItem? _selected;

    /// <summary>Initializes a new instance of the <see cref="ItemList{TItem}"/> class.</summary>
    /// <param name="list">The list view or combo box.</param>
    /// <param name="text">Gives an item's text.</param>
    public ItemList(ITextRows list, Func<TItem, string?> text)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(text);
        _list = list;
        _text = text;
    }

    /// <summary>Gets the number of rows.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or sets the subscription to the binding that gives the collections, ended with the list.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Gets the item a row shows.</summary>
    /// <param name="index">The row.</param>
    /// <returns>The item, or the default for a row out of range.</returns>
    public TItem? ItemAt(int index) => index >= 0 && index < _items.Count ? _items[index] : default;

    /// <summary>Gets the row that shows an item.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    /// <returns>The first row that shows it, or -1.</returns>
    public int IndexOf(TItem? item) => item is null ? -1 : _items.IndexOf(item);

    /// <summary>Keeps the list view's selected row on the items a binding gives.</summary>
    /// <param name="selected">The items to select, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure of the binding.</param>
    /// <returns>The subscription.</returns>
    public IDisposable FollowSelection(IObservable<TItem?> selected, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(onError);
        return selected.SubscribeSafe(Select, onError);
    }

    /// <summary>
    /// Runs the latest command a binding gives with the item of each row the user opens, when the command can run with it. Only a
    /// list view opens rows; the rows of a combo box are only chosen.
    /// </summary>
    /// <param name="commands">The commands, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure of the binding or of the command.</param>
    /// <returns>The subscriptions.</returns>
    /// <exception cref="InvalidOperationException">The rows are not a list view's.</exception>
    public IDisposable FollowActivation(IObservable<ICommand?> commands, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(onError);
        if (_list is not IActivatableRows view)
        {
            throw new InvalidOperationException("Only rows that can be opened, such as a list view's, can be opened.");
        }

        ICommand? latest = null;
        var following = commands.SubscribeSafe(command => latest = command, onError);
        var opening = view.Activated.SubscribeSafe(
            index =>
            {
                var item = ItemAt(index);
                if (latest is { } command && item is not null && command.CanExecute(item))
                {
                    command.Execute(item);
                }
            },
            onError);
        return new MultipleDisposable { following, opening };
    }

    /// <summary>Gives the item of each row the user opens to a method, as a WinForms ItemActivate handler takes it. Only a list view opens rows.</summary>
    /// <param name="open">Takes the item of the row opened.</param>
    /// <param name="onError">Takes a failure of the method.</param>
    /// <returns>The subscription.</returns>
    /// <exception cref="InvalidOperationException">The rows are not a list view's.</exception>
    public IDisposable FollowActivation(Action<TItem> open, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(onError);
        if (_list is not IActivatableRows view)
        {
            throw new InvalidOperationException("Only rows that can be opened, such as a list view's, can be opened.");
        }

        return view.Activated.SubscribeSafe(
            index =>
            {
                if (ItemAt(index) is { } item)
                {
                    open(item);
                }
            },
            onError);
    }

    /// <summary>Selects an item's row, or none when no row shows it.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    public void Select(TItem? item)
    {
        _selected = item;
        _list.SelectedIndex = IndexOf(item);
    }

    /// <summary>Replaces every row with the rows of a new collection, and follows its changes.</summary>
    /// <param name="collection">The collection, or <see langword="null"/>; null items are left out.</param>
    public void Reset(IEnumerable<TItem?>? collection)
    {
        Leave();
        _collection = collection;
        if (collection is INotifyCollectionChanged changes)
        {
            changes.CollectionChanged += OnCollectionChanged;
        }

        Rebuild();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        Leave();
        _collection = null;
        _items.Clear();
        _list.Items = [];
    }

    /// <summary>Stops following the collection's changes.</summary>
    private void Leave()
    {
        if (_collection is INotifyCollectionChanged changes)
        {
            changes.CollectionChanged -= OnCollectionChanged;
        }
    }

    /// <summary>Builds the rows again after the collection changes.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The change.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    /// <summary>Builds the rows from the collection, keeping the selected item's row selected.</summary>
    private void Rebuild()
    {
        _items.Clear();
        var texts = new List<string>();
        foreach (var item in _collection ?? [])
        {
            if (item is null)
            {
                continue;
            }

            _items.Add(item);
            texts.Add(_text(item) ?? string.Empty);
        }

        _list.Items = texts;
        Select(_selected);
    }
}
