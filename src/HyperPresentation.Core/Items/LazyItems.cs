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
/// Items that arrive as they are asked for: a page at a time from a sequence or a method, or as an observable gives them. A list control
/// asks as the person nears the end, so a source of any length, even an endless one, costs no more than what they look at. Bind
/// <see cref="IsLoading"/> and <see cref="Error"/> to show that items are on their way or that they could not be read. Use it from the
/// user interface's thread.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[DebuggerDisplay("LazyItems: {Count} items, HasMore={HasMore}")]
public sealed class LazyItems<T> : ILazyItems<T>, INotifyCollectionChanged, INotifyPropertyChanged, IDisposable
{
    /// <summary>The items read at a time when no size is asked for.</summary>
    private const int DefaultPageSize = 64;

    /// <summary>The items that arrived.</summary>
    private readonly List<T?> _items = [];

    /// <summary>Brings the items.</summary>
    private readonly IItemLoader<T> _loader;

    /// <summary>The load in progress, or the last one.</summary>
    private Task _loading = Task.CompletedTask;

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that pulls items from an asynchronous sequence.</summary>
    /// <param name="source">The sequence, such as an <c>async</c> iterator over a file or a query.</param>
    public LazyItems(IAsyncEnumerable<T> source)
        : this(source, DefaultPageSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that pulls items from an asynchronous sequence.</summary>
    /// <param name="source">The sequence, such as an <c>async</c> iterator over a file or a query.</param>
    /// <param name="pageSize">How many items to read at a time.</param>
    public LazyItems(IAsyncEnumerable<T> source, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _loader = new PageLoader<T>(new SequencePages<T>(source), pageSize);
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that asks for a page at a time, as a web service gives them.</summary>
    /// <param name="read">Reads a page from how many items to skip and how many to take. An empty page is the end.</param>
    public LazyItems(Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read)
        : this(read, DefaultPageSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that asks for a page at a time, as a web service gives them.</summary>
    /// <param name="read">Reads a page from how many items to skip and how many to take. An empty page is the end.</param>
    /// <param name="pageSize">How many items to read at a time.</param>
    public LazyItems(Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _loader = new PageLoader<T>(new AskedPages<T>(read), pageSize);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LazyItems{T}"/> class whose items an observable gives, such as the results of a search
    /// as they are found. It subscribes when the items are first asked for. They may arrive on any thread: they are added in batches on
    /// the thread that asked, so a fast source does not hold up the window.
    /// </summary>
    /// <param name="source">The observable.</param>
    public LazyItems(IObservable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _loader = new ObservableLoader<T>(source);
    }

    /// <inheritdoc/>
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool HasMore
    {
        get;
        internal set => Set(ref field, value);
    } = true;

    /// <inheritdoc/>
    public bool IsLoading
    {
        get;
        internal set => Set(ref field, value);
    }

    /// <summary>Gets why the items could not be read, or <see langword="null"/>.</summary>
    public Exception? Error
    {
        get;
        internal set => Set(ref field, value);
    }

    /// <summary>Gets a value indicating whether nobody wants the items any more.</summary>
    /// <remarks>Internal: only what brings the items asks, to drop those still on their way.</remarks>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public T? this[int index] => _items[index];

    /// <inheritdoc/>
    public void LoadMore() => _ = LoadMoreAsync();

    /// <summary>Brings more items. A failure does not throw: it is kept in <see cref="Error"/>, and <see cref="HasMore"/> stays set when asking again can work.</summary>
    /// <returns>A task that ends with the read in progress, or at once when there is nothing to read or the items come from an observable.</returns>
    public Task LoadMoreAsync()
    {
        if (IsDisposed || IsLoading || !HasMore)
        {
            return _loading;
        }

        IsLoading = true;
        Error = null;
        _loading = _loader.Load(this);
        return _loading;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int IndexOf(T item) => _items.IndexOf(item);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerator<T?> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Stops reading. The items that arrived stay.</summary>
    public void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        HasMore = false;
        _loader.Dispose();
        IsLoading = false;
    }

    /// <summary>Adds items at the end and says so once.</summary>
    /// <param name="added">The items, which the caller does not change afterwards.</param>
    /// <remarks>Internal: only what brings the items adds them.</remarks>
    internal void Append(IReadOnlyList<T?> added)
    {
        if (added.Count == 0)
        {
            return;
        }

        var start = _items.Count;
        _items.AddRange(added);
        PropertyChanged?.Invoke(this, new(nameof(Count)));
        CollectionChanged?.Invoke(this, new(NotifyCollectionChangedAction.Add, added as IList ?? _items.GetRange(start, added.Count), start));
    }

    /// <summary>Sets a property's value and says so.</summary>
    /// <typeparam name="TValue">The property's type.</typeparam>
    /// <param name="field">The property's field.</param>
    /// <param name="value">The value.</param>
    /// <param name="name">The property's name.</param>
    private void Set<TValue>(ref TValue field, TValue value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<TValue>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new(name));
    }
}
