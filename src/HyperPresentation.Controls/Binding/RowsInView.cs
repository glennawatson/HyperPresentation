// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// The list of rows given to an element, which makes each as the element looks at it. A new one is given for each change, as an
/// element takes the list it has already for unchanged rows.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <typeparam name="TRow">What a row of the element is made of.</typeparam>
/// <param name="rows">Makes and keeps the rows.</param>
/// <param name="count">How many rows there are.</param>
/// <param name="measured">How many of them to measure.</param>
[DebuggerDisplay("RowsInView: {Count} rows")]
internal sealed class RowsInView<TItem, TRow>(ShownRows<TItem, TRow> rows, int count, int measured) : IReadOnlyList<TRow>, IMeasuredRows
{
    /// <inheritdoc/>
    public int Count => count;

    /// <inheritdoc/>
    public int MeasuredRows => measured;

    /// <inheritdoc/>
    public TRow this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
            return rows.At(index);
        }
    }

    /// <inheritdoc/>
    public IEnumerator<TRow> GetEnumerator()
    {
        for (var i = 0; i < count; i++)
        {
            yield return rows.At(i);
        }
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
