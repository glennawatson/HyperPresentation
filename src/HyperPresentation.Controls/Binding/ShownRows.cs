// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Rows made from items as they are looked at, and kept so that drawing them again makes nothing. Only the rows looked at lately are
/// kept, so a long list stays small.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <typeparam name="TRow">What a row of the element is made of.</typeparam>
/// <param name="itemAt">Gets a row's item, or the default for one that is not here yet.</param>
/// <param name="make">Makes an item's row.</param>
/// <param name="blank">The row of an item that is not here yet, or that could not be made.</param>
/// <param name="target">The element.</param>
/// <param name="onError">Takes why a row could not be made, or <see langword="null"/> to let the failure through.</param>
[DebuggerDisplay("ShownRows: {_rows.Count} kept")]
internal sealed class ShownRows<TItem, TRow>(Func<int, TItem?> itemAt, Func<TItem, TRow> make, TRow blank, RowsTarget<TRow> target, Action<Exception>? onError) : IShownRows
{
    /// <summary>The most rows kept.</summary>
    private const int MostKept = 2048;

    /// <summary>The rows made, by their place.</summary>
    private readonly Dictionary<int, TRow> _rows = [];

    /// <inheritdoc/>
    public IObservable<int>? Activated => target.Activated;

    /// <inheritdoc/>
    public EndWatch? End => (target.Element as IEndRows)?.EndWatch;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Show(int count, int measured) => target.Show(count == 0 ? [] : new RowsInView<TItem, TRow>(this, count, measured));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Forget() => _rows.Clear();

    /// <inheritdoc/>
    public void Forget(int start, int count)
    {
        if (count >= _rows.Count)
        {
            _rows.Clear();
            return;
        }

        for (var i = start; i < start + count; i++)
        {
            _ = _rows.Remove(i);
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Select(int index) => target.Select(index);

    /// <summary>Gets a row, making it when it is not kept.</summary>
    /// <param name="index">The row's place.</param>
    /// <returns>The row, or the blank one.</returns>
    internal TRow At(int index)
    {
        if (_rows.TryGetValue(index, out var row))
        {
            return row;
        }

        if (itemAt(index) is not { } item)
        {
            return blank;
        }

        try
        {
            row = make(item);
        }
        catch (Exception failure) when (onError is not null)
        {
            // The blank row is kept too, or the failure would be reported again with every frame.
            onError(failure);
            row = blank;
        }

        if (_rows.Count >= MostKept)
        {
            _rows.Clear();
        }

        _rows[index] = row;
        return row;
    }
}
