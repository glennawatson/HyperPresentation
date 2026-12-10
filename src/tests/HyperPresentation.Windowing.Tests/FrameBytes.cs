// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Compares the bytes of two drawn frames.</summary>
internal static class FrameBytes
{
    /// <summary>Counts the bytes that differ between two frames.</summary>
    /// <param name="first">One frame.</param>
    /// <param name="second">The other.</param>
    /// <returns>The number of bytes that differ, counting a difference in length as every byte.</returns>
    internal static int CountDifferences(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        if (first.Length != second.Length)
        {
            return Math.Max(first.Length, second.Length);
        }

        var differences = 0;
        for (var i = 0; i < first.Length; i++)
        {
            if (first[i] != second[i])
            {
                differences++;
            }
        }

        return differences;
    }
}
