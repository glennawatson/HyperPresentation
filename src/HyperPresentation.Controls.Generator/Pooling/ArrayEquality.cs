// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace HyperPresentation.Controls.Generator.Pooling;

/// <summary>
/// Compares arrays item by item. The generator's models keep plain arrays, and their equality, which the incremental
/// pipeline uses to skip unchanged work, compares the arrays' items through these helpers.
/// </summary>
internal static class ArrayEquality
{
    /// <summary>The multiplier that combines hashes.</summary>
    private const int HashFactor = 31;

    /// <summary>Gets whether two arrays hold equal items in the same order.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="left">One array.</param>
    /// <param name="right">The other array.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    internal static bool Equal<T>(T[]? left, T[]? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null || left.Length != right.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < left.Length; i++)
        {
            if (!comparer.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets a hash of an array's items that agrees with <see cref="Equal{T}(T[], T[])"/>.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The array.</param>
    /// <returns>The hash.</returns>
    internal static int Hash<T>(T[]? items)
    {
        if (items is null)
        {
            return 0;
        }

        var comparer = EqualityComparer<T>.Default;
        var hash = items.Length;
        foreach (var item in items)
        {
            hash = unchecked((hash * HashFactor) + (item is null ? 0 : comparer.GetHashCode(item)));
        }

        return hash;
    }

    /// <summary>Combines a hash with another value's.</summary>
    /// <param name="hash">The hash so far.</param>
    /// <param name="next">The next value's hash.</param>
    /// <returns>The combined hash.</returns>
    internal static int Combine(int hash, int next) => unchecked((hash * HashFactor) + next);
}
