// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Items;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// The rows of a list view, combo box, table or tile view built from a collection of items, kept in step with its changes, with the
/// item to keep selected. A row is made when it is first looked at, and lazy items are asked for more as the person nears their end.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemList: {Count} items")]
public sealed class ItemList<TItem> : IDisposable
{
    /// <summary>The rows measured of items that are read as they are looked at.</summary>
    private const int MeasuredRows = 64;

    /// <summary>The rows the element shows.</summary>
    private readonly IShownRows _rows;

    /// <summary>Takes a failure to read an item, or <see langword="null"/>.</summary>
    private readonly Action<Exception>? _onError;

    /// <summary>Asks for more items as the end nears, or <see langword="null"/> for an element that does not say.</summary>
    private readonly IDisposable? _nearing;

    /// <summary>The items each row shows, in order, unless they are lazy.</summary>
    private readonly List<TItem> _items = [];

    /// <summary>The collection followed, or <see langword="null"/>.</summary>
    private IEnumerable<TItem?>? _collection;

    /// <summary>The collection when its items are lazy, or <see langword="null"/>.</summary>
    private ILazyItems<TItem>? _lazy;

    /// <summary>What to end with the collection, or <see langword="null"/>.</summary>
    private IDisposable? _owned;

    /// <summary>Follows the collection's changes, or <see langword="null"/>.</summary>
    private CollectionFollower? _following;

    /// <summary>The item to keep selected.</summary>
    private TItem? _selected;

    /// <summary>The rows shown now.</summary>
    private int _shown;

    /// <summary>Whether the item to keep selected has a row.</summary>
    private bool _isFound;

    /// <summary>Whether the collection has null items, which have no rows.</summary>
    private bool _hasGaps;

    /// <summary>Initializes a new instance of the <see cref="ItemList{TItem}"/> class.</summary>
    /// <param name="list">The list view or combo box.</param>
    /// <param name="text">Gives an item's text.</param>
    public ItemList(ITextRows list, Func<TItem, string?> text)
        : this(list, text, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ItemList{TItem}"/> class.</summary>
    /// <param name="list">The list view or combo box.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="onError">Takes a failure to read an item, or <see langword="null"/> to let it through.</param>
    public ItemList(ITextRows list, Func<TItem, string?> text, Action<Exception>? onError)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(text);
        _onError = onError;
        _rows = new ShownRows<TItem, string>(
            ItemAt,
            item => text(item) ?? string.Empty,
            string.Empty,
            new(list, rows => list.Items = rows, index => list.SelectedIndex = index, (list as IActivatableRows)?.Activated),
            onError);
        _nearing = WatchEnd();
    }

    /// <summary>Initializes a new instance of the <see cref="ItemList{TItem}"/> class whose rows have a cell for each column.</summary>
    /// <param name="table">The table.</param>
    /// <param name="cells">Gives the text of an item's cells, in the columns' order.</param>
    /// <param name="onError">Takes a failure to read an item, or <see langword="null"/> to let it through.</param>
    public ItemList(ICellRows table, Func<TItem, IReadOnlyList<string>> cells, Action<Exception>? onError)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(cells);
        _onError = onError;
        _rows = new ShownRows<TItem, IReadOnlyList<string>>(
            ItemAt,
            cells,
            [],
            new(table, rows => table.Rows = rows, index => table.SelectedIndex = index, table.Activated),
            onError);
        _nearing = WatchEnd();
    }

    /// <summary>Initializes a new instance of the <see cref="ItemList{TItem}"/> class whose rows are pictures with captions.</summary>
    /// <param name="tiles">The tile view.</param>
    /// <param name="tile">Gives an item's caption and picture.</param>
    /// <param name="onError">Takes a failure to read an item, or <see langword="null"/> to let it through.</param>
    public ItemList(ITileRows tiles, Func<TItem, Tile> tile, Action<Exception>? onError)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(tile);
        _onError = onError;
        _rows = new ShownRows<TItem, Tile>(
            ItemAt,
            tile,
            new(string.Empty, null),
            new(tiles, rows => tiles.Tiles = rows, index => tiles.SelectedIndex = index, tiles.Activated),
            onError);
        _nearing = WatchEnd();
    }

    /// <summary>Gets the number of rows.</summary>
    public int Count => _lazy?.Count ?? _items.Count;

    /// <summary>Gets or sets the subscription to the binding that gives the collections, ended with the list.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Gets the item a row shows.</summary>
    /// <param name="index">The row.</param>
    /// <returns>The item, or the default for a row out of range or whose item is not here yet.</returns>
    public TItem? ItemAt(int index)
    {
        if (_lazy is { } lazy)
        {
            return index >= 0 && index < lazy.Count ? lazy[index] : default;
        }

        return index >= 0 && index < _items.Count ? _items[index] : default;
    }

    /// <summary>Gets the row that shows an item.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    /// <returns>The first row that shows it, or -1.</returns>
    public int IndexOf(TItem? item)
    {
        if (item is null)
        {
            return -1;
        }

        return _lazy is { } lazy ? lazy.IndexOf(item) : _items.IndexOf(item);
    }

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
    /// Runs the latest command a binding gives with the item of each row the user opens, when the command can run with it. The rows
    /// of a combo box are only chosen, never opened.
    /// </summary>
    /// <param name="commands">The commands, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure of the binding or of the command.</param>
    /// <returns>The subscriptions.</returns>
    /// <exception cref="InvalidOperationException">The rows cannot be opened.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IDisposable FollowActivation(IObservable<ICommand?> commands, Action<Exception> onError) =>
        FollowActivation(commands, static item => item, onError);

    /// <summary>
    /// Runs the latest command a binding gives each time the user opens a row, when the command can run with what the row gives it.
    /// </summary>
    /// <param name="commands">The commands, or <see langword="null"/> for none.</param>
    /// <param name="parameter">Gives what the command takes for an item, such as <see langword="null"/> for a command that takes nothing.</param>
    /// <param name="onError">Takes a failure of the binding or of the command.</param>
    /// <returns>The subscriptions.</returns>
    /// <exception cref="InvalidOperationException">The rows cannot be opened.</exception>
    public IDisposable FollowActivation(IObservable<ICommand?> commands, Func<TItem, object?> parameter, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(parameter);
        ArgumentNullException.ThrowIfNull(onError);
        var opened = Opened();
        ICommand? latest = null;
        var following = commands.SubscribeSafe(command => latest = command, onError);
        var opening = opened.SubscribeSafe(
            index =>
            {
                if (latest is not { } command || ItemAt(index) is not { } item)
                {
                    return;
                }

                var value = parameter(item);
                if (command.CanExecute(value))
                {
                    command.Execute(value);
                }
            },
            onError);
        return new MultipleDisposable { following, opening };
    }

    /// <summary>Gives the item of each row the user opens to a method, as a WinForms ItemActivate handler takes it.</summary>
    /// <param name="open">Takes the item of the row opened.</param>
    /// <param name="onError">Takes a failure of the method.</param>
    /// <returns>The subscription.</returns>
    /// <exception cref="InvalidOperationException">The rows cannot be opened.</exception>
    public IDisposable FollowActivation(Action<TItem> open, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(onError);
        return Opened().SubscribeSafe(
            index =>
            {
                if (ItemAt(index) is { } item)
                {
                    open(item);
                }
            },
            onError);
    }

    /// <summary>Selects an item's row, or none when no row shows it. An item that arrives later is selected then.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    public void Select(TItem? item)
    {
        _selected = item;
        SelectRow(IndexOf(item));
    }

    /// <summary>Replaces every row with the rows of a new collection, and follows its changes.</summary>
    /// <param name="collection">The collection, or <see langword="null"/>; null items are left out, unless they are lazy and still to come.</param>
    public void Reset(IEnumerable<TItem?>? collection)
    {
        Leave();
        var opened = ItemSources.Open(collection, _onError);
        _collection = opened.Collection;
        _owned = opened.Owned;
        _lazy = opened.Collection as ILazyItems<TItem>;
        _following = CollectionFollower.Follow(opened.Collection, OnCollectionChanged);
        _rows.End?.Forget();
        Rebuild();
        if (_lazy is { Count: 0 } lazy)
        {
            lazy.LoadMore();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        _nearing?.Dispose();
        Leave();
        _collection = null;
        _lazy = null;
        _items.Clear();
        _shown = 0;
        _rows.Forget();
        _rows.Show(0, 0);
    }

    /// <summary>Stops following the collection, and ends it when the binding made it.</summary>
    private void Leave()
    {
        _following?.Dispose();
        _following = null;
        _owned?.Dispose();
        _owned = null;
    }

    /// <summary>Asks lazy items for more each time the person nears their end.</summary>
    /// <returns>The subscription, or <see langword="null"/> for an element that does not say.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private IDisposable? WatchEnd() => _rows.End?.Neared.SubscribeSafe(_ => _lazy?.LoadMore(), _onError ?? (static _ => { }));

    /// <summary>Gets the rows the user opens.</summary>
    /// <returns>The rows.</returns>
    /// <exception cref="InvalidOperationException">The rows cannot be opened.</exception>
    private IObservable<int> Opened() =>
        _rows.Activated ?? throw new InvalidOperationException("Only rows that can be opened, such as a list view's, can be opened.");

    /// <summary>Brings the rows in step with a change of the collection.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The change.</param>
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var isDone = !_hasGaps && e.Action switch
        {
            NotifyCollectionChangedAction.Add => Add(e.NewStartingIndex, e.NewItems),
            NotifyCollectionChangedAction.Remove => Remove(e.OldStartingIndex, e.OldItems?.Count ?? 0),
            NotifyCollectionChangedAction.Replace => e.OldItems?.Count == e.NewItems?.Count && Replace(e.NewStartingIndex, e.NewItems),
            _ => false,
        };
        if (isDone)
        {
            return;
        }

        Rebuild();
    }

    /// <summary>Gets whether some changed items are null, which only lazy items may be.</summary>
    /// <param name="items">The items.</param>
    /// <returns><see langword="true"/> when one is.</returns>
    private bool HasGap(IList items) => _lazy is null && items.Contains(null);

    /// <summary>Shows added items.</summary>
    /// <param name="start">The first item's place.</param>
    /// <param name="added">The items.</param>
    /// <returns><see langword="true"/> when they show; otherwise every item must be taken again.</returns>
    private bool Add(int start, IList? added)
    {
        if (added is null || HasGap(added) || start < 0 || start > _shown)
        {
            return false;
        }

        if (start == _shown)
        {
            Append(added);
            return true;
        }

        if (_lazy is not null)
        {
            return false;
        }

        Insert(start, added);
        return true;
    }

    /// <summary>Shows items added at the end, leaving the rows before them as they are.</summary>
    /// <param name="added">The items.</param>
    private void Append(IList added)
    {
        if (_lazy is null)
        {
            for (var i = 0; i < added.Count; i++)
            {
                _items.Add((TItem)added[i]!);
            }
        }

        var start = _shown;
        Show();
        SelectIfAmong(start, added);
    }

    /// <summary>Shows items added between others.</summary>
    /// <param name="start">The first item's place.</param>
    /// <param name="added">The items.</param>
    private void Insert(int start, IList added)
    {
        for (var i = 0; i < added.Count; i++)
        {
            _items.Insert(start + i, (TItem)added[i]!);
        }

        _rows.Forget();
        Show();
        SelectRow(IndexOf(_selected));
    }

    /// <summary>Takes away the rows of items that are gone.</summary>
    /// <param name="start">The first item's place.</param>
    /// <param name="count">How many items.</param>
    /// <returns><see langword="true"/> when they are gone; otherwise every item must be taken again.</returns>
    private bool Remove(int start, int count)
    {
        if (_lazy is not null || start < 0 || count <= 0 || start + count > _shown)
        {
            return false;
        }

        _items.RemoveRange(start, count);
        if (start == _items.Count)
        {
            // The rows before the end stay as they are, and so does a choice among them.
            _rows.Forget(start, count);
            Show();
            if (_selected is not null)
            {
                SelectRow(IndexOf(_selected));
            }

            return true;
        }

        _rows.Forget();
        Show();
        SelectRow(IndexOf(_selected));
        return true;
    }

    /// <summary>Shows items that took the place of others.</summary>
    /// <param name="start">The first item's place.</param>
    /// <param name="changed">The items.</param>
    /// <returns><see langword="true"/> when they show; otherwise every item must be taken again.</returns>
    private bool Replace(int start, IList? changed)
    {
        if (changed is null || HasGap(changed) || start < 0 || start + changed.Count > _shown)
        {
            return false;
        }

        if (_lazy is null)
        {
            for (var i = 0; i < changed.Count; i++)
            {
                _items[start + i] = (TItem)changed[i]!;
            }
        }

        _rows.Forget(start, changed.Count);
        Show();
        if (_lazy is null)
        {
            SelectRow(IndexOf(_selected));
            return true;
        }

        SelectIfAmong(start, changed);
        return true;
    }

    /// <summary>Selects the item to keep selected when it just arrived.</summary>
    /// <param name="start">The first arrived item's place.</param>
    /// <param name="arrived">The arrived items.</param>
    private void SelectIfAmong(int start, IList arrived)
    {
        if (_isFound || _selected is null)
        {
            return;
        }

        var at = arrived.IndexOf(_selected);
        if (at < 0)
        {
            return;
        }

        SelectRow(start + at);
    }

    /// <summary>Chooses a row, remembering whether the item to keep selected has one.</summary>
    /// <param name="index">The row, or -1.</param>
    private void SelectRow(int index)
    {
        _isFound = index >= 0;
        _rows.Select(index);
    }

    /// <summary>Gives the element the rows there are now.</summary>
    private void Show()
    {
        _shown = Count;
        _rows.Show(_shown, _lazy is null ? _shown : Math.Min(_shown, MeasuredRows));
    }

    /// <summary>Takes every item from the collection again, keeping the selected item's row selected.</summary>
    private void Rebuild()
    {
        _items.Clear();
        _rows.Forget();
        _hasGaps = false;
        if (_lazy is null)
        {
            foreach (var item in _collection ?? [])
            {
                if (item is null)
                {
                    _hasGaps = true;
                    continue;
                }

                _items.Add(item);
            }
        }

        Show();
        SelectRow(IndexOf(_selected));
    }
}
