// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Grows pooled buffers.</summary>
internal static class PooledByteBuffers
{
    /// <summary>How many times larger each new array is than the one before.</summary>
    private const int GrowthFactor = 2;

    /// <summary>Swaps an array for one twice as large that holds the same bytes.</summary>
    /// <param name="array">The array.</param>
    /// <param name="length">The bytes in it.</param>
    /// <returns>The larger array.</returns>
    internal static byte[] Grow(byte[] array, int length)
    {
        var larger = ArrayPool<byte>.Shared.Rent(array.Length * GrowthFactor);
        array.AsSpan(0, length).CopyTo(larger);
        ArrayPool<byte>.Shared.Return(array);
        return larger;
    }
}
