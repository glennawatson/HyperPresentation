// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Controls.Generator.Pooling;

/// <summary>Compares arrays item by item, for a pipeline step whose value is a plain array.</summary>
/// <typeparam name="T">The item type.</typeparam>
internal sealed class ArrayComparer<T> : IEqualityComparer<T[]>
{
    /// <summary>Gets the comparer.</summary>
    internal static ArrayComparer<T> Instance { get; } = new();

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public bool Equals(T[]? x, T[]? y) => ArrayEquality.Equal(x, y);

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int GetHashCode(T[] obj) => ArrayEquality.Hash(obj);
}
