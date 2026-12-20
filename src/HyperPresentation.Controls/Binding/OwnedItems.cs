// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Items;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Lazy items a binding made from a view model's stream, so whatever shows them ends them. Items the view model made itself are its
/// own to end.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <param name="Items">The items.</param>
[DebuggerDisplay("OwnedItems: {Items}")]
internal sealed record OwnedItems<TItem>(GrowingItems<TItem> Items) : IEnumerable<TItem?>
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerator<TItem?> GetEnumerator() => Items.GetEnumerator();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
