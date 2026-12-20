// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Items;

/// <summary>
/// A list of known length whose pages are read when they are first looked at, in any order. The scroll bar shows the full length at
/// once, and the person can jump to any place in it. An item that is not here yet is <see langword="null"/>, which a list control
/// shows as an empty row until its page arrives. Use it from the user interface's thread.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[DebuggerDisplay("VirtualItems: {Count} items, {_pages.Count} pages read")]
public sealed class VirtualItems<T> : ILazyItems<T>, INotifyCollectionChanged, INotifyPropertyChanged, IDisposable
    where T : class
{
    /// <summary>The items read at a time when no size is asked for.</summary>
    private const int DefaultPageSize = 64;

    /// <summary>The most pages read at once. Pages passed while more are being read are read only if they are looked at again.</summary>
    private const int MostReads = 2;

    /// <summary>Reads a page.</summary>
    private readonly Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> _read;

    /// <summary>The items read at a time.</summary>
    private readonly int _pageSize;

    /// <summary>The pages that are here, by their place.</summary>
    private readonly Dictionary<int, IReadOnlyList<T>> _pages = [];

    /// <summary>The pages being read.</summary>
    private readonly HashSet<int> _reading = [];

    /// <summary>The pages that could not be read, which are not asked for again until <see cref="Reload"/>.</summary>
    private readonly HashSet<int> _failed = [];

    /// <summary>Ends the reads in progress.</summary>
    private CancellationTokenSource _stop = new();

    /// <summary>1 once nobody wants the items any more.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="VirtualItems{T}"/> class.</summary>
    /// <param name="count">How many items there are.</param>
    /// <param name="read">Reads items from how many to skip and how many to take.</param>
    public VirtualItems(int count, Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read)
        : this(count, read, DefaultPageSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VirtualItems{T}"/> class.</summary>
    /// <param name="count">How many items there are.</param>
    /// <param name="read">Reads items from how many to skip and how many to take.</param>
    /// <param name="pageSize">How many items to read at a time.</param>
    public VirtualItems(int count, Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        Count = count;
        _read = read;
        _pageSize = pageSize;
    }

    /// <inheritdoc/>
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public int Count { get; private set; }

    /// <inheritdoc/>
    /// <remarks>The length is known, so there is never more to ask for at the end.</remarks>
    public bool HasMore => false;

    /// <inheritdoc/>
    public bool IsLoading => _reading.Count > 0;

    /// <summary>Gets why a page could not be read, or <see langword="null"/>.</summary>
    public Exception? Error { get; private set; }

    /// <inheritdoc/>
    public T? this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            var page = index / _pageSize;
            if (!_pages.ContainsKey(page) && _reading.Count < MostReads && !_failed.Contains(page) && Volatile.Read(ref _disposed) == 0 && _reading.Add(page))
            {
                _ = ReadPage(page, _stop.Token);
            }

            return Here(index);
        }
    }

    /// <inheritdoc/>
    public void LoadMore()
    {
        // Each page is read when one of its items is looked at.
    }

    /// <summary>Forgets every page, and has those in view read again. Call it when the data changed.</summary>
    /// <param name="count">How many items there are now.</param>
    public void Reload(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        _stop.Cancel();
        _stop.Dispose();
        _stop = new();
        _pages.Clear();
        _reading.Clear();
        _failed.Clear();
        Count = count;
        Error = null;
        PropertyChanged?.Invoke(this, new(nameof(Count)));
        PropertyChanged?.Invoke(this, new(nameof(Error)));
        PropertyChanged?.Invoke(this, new(nameof(IsLoading)));
        CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Reset));
    }

    /// <inheritdoc/>
    public int IndexOf(T item)
    {
        foreach (var (page, items) in _pages)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(items[i], item))
                {
                    return (page * _pageSize) + i;
                }
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    /// <remarks>Walking the list reads nothing: an item that is not here is <see langword="null"/>.</remarks>
    public IEnumerator<T?> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return Here(i);
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Ends the reads in progress. The pages that are here stay.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _stop.Cancel();
        _stop.Dispose();
    }

    /// <summary>Gets an item that is here, without reading.</summary>
    /// <param name="index">The item's place.</param>
    /// <returns>The item, or <see langword="null"/>.</returns>
    private T? Here(int index) =>
        _pages.TryGetValue(index / _pageSize, out var items) && index % _pageSize < items.Count ? items[index % _pageSize] : null;

    /// <summary>Reads a page and says that its items are here.</summary>
    /// <param name="page">The page's place.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>A task that ends with the page.</returns>
    private async Task ReadPage(int page, CancellationToken cancellationToken)
    {
        // The list is often being drawn when an item is looked at, so its change is only told once the drawing is over.
        await Task.Yield();
        PropertyChanged?.Invoke(this, new(nameof(IsLoading)));
        var start = page * _pageSize;
        try
        {
            var items = await _read(start, Math.Min(_pageSize, Count - start), cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            _pages[page] = items;
            _ = _reading.Remove(page);
            var told = items as IList ?? new List<T>(items);
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Replace, told, told, start));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            _ = _reading.Remove(page);
            _ = _failed.Add(page);
            Error = error;
            PropertyChanged?.Invoke(this, new(nameof(Error)));

            // What is in view is looked at again, as it may be waiting for its turn to be read.
            CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Reset));
        }

        PropertyChanged?.Invoke(this, new(nameof(IsLoading)));
    }
}
