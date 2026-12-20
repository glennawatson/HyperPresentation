// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Generator.Pooling;

/// <summary>
/// Collects items in an array rented from the shared pool, growing by renting a larger one, and hands out an exact copy once
/// done. Dispose it to give the rented array back. Plans and parsing hold one while a layout is read, so a read leaves behind
/// only the exact arrays its models keep.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[DebuggerDisplay("ArrayBuilder: {Count} items")]
internal sealed class ArrayBuilder<T> : IDisposable
{
    /// <summary>The number of items rented for up front.</summary>
    private const int DefaultCapacity = 8;

    /// <summary>How many times larger each new rented array is.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The rented array, or empty once returned.</summary>
    private T[] _items;

    /// <summary>Initializes a new instance of the <see cref="ArrayBuilder{T}"/> class.</summary>
    internal ArrayBuilder() => _items = ArrayPool<T>.Shared.Rent(DefaultCapacity);

    /// <summary>Gets the number of items added.</summary>
    internal int Count { get; private set; }

    /// <summary>Gets the items added so far.</summary>
    internal ReadOnlySpan<T> WrittenSpan
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new(_items, 0, Count);
    }

    /// <summary>Gets an item.</summary>
    /// <param name="index">The item's place.</param>
    /// <returns>The item.</returns>
    internal T this[int index] => WrittenSpan[index];

    /// <inheritdoc/>
    public void Dispose()
    {
        var items = _items;
        if (items.Length == 0)
        {
            return;
        }

        _items = [];
        Return(items, Count);
        Count = 0;
    }

    /// <summary>Adds an item, renting a larger array when the rented one is full.</summary>
    /// <param name="item">The item.</param>
    internal void Add(T item)
    {
        if (Count == _items.Length)
        {
            Grow();
        }

        _items[Count] = item;
        Count++;
    }

    /// <summary>Copies the items added into an array of exactly their number.</summary>
    /// <returns>The array, or the shared empty array for none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal T[] ToArray() => Count == 0 ? [] : WrittenSpan.ToArray();

    /// <summary>Gives an array back to the pool, clearing what was written so the pool keeps no item alive.</summary>
    /// <param name="items">The array.</param>
    /// <param name="count">The number of items written to it.</param>
    private static void Return(T[] items, int count)
    {
        Array.Clear(items, 0, count);
        ArrayPool<T>.Shared.Return(items);
    }

    /// <summary>Moves the items to a larger rented array and gives the old one back.</summary>
    private void Grow()
    {
        var larger = ArrayPool<T>.Shared.Rent(Math.Max(DefaultCapacity, _items.Length * GrowthFactor));
        Array.Copy(_items, larger, Count);
        var old = _items;
        _items = larger;
        if (old.Length > 0)
        {
            Return(old, Count);
        }
    }
}
