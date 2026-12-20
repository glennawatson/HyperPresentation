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
/// A list that grows at its end as items arrive, and says so in batches. Bind <see cref="IsLoading"/> and <see cref="Error"/> to
/// show that items are on their way or that they could not be read.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[DebuggerDisplay("{GetType().Name}: {Count} items, HasMore={HasMore}")]
public abstract class GrowingItems<T> : ILazyItems<T>, INotifyCollectionChanged, INotifyPropertyChanged, IDisposable
{
    /// <summary>The items that arrived.</summary>
    private readonly List<T?> _items = [];

    /// <summary>Initializes a new instance of the <see cref="GrowingItems{T}"/> class.</summary>
    private protected GrowingItems()
    {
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
        private protected set => Set(ref field, value);
    } = true;

    /// <inheritdoc/>
    public bool IsLoading
    {
        get;
        private protected set => Set(ref field, value);
    }

    /// <summary>Gets why the items could not be read, or <see langword="null"/>.</summary>
    public Exception? Error
    {
        get;
        private protected set => Set(ref field, value);
    }

    /// <inheritdoc/>
    public T? this[int index] => _items[index];

    /// <inheritdoc/>
    public abstract void LoadMore();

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
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Stops reading.</summary>
    /// <param name="disposing">Whether it is disposed rather than finalized.</param>
    protected abstract void Dispose(bool disposing);

    /// <summary>Adds items at the end and says so once.</summary>
    /// <param name="added">The items, which the caller does not change afterwards.</param>
    private protected void Append(IReadOnlyList<T?> added)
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
