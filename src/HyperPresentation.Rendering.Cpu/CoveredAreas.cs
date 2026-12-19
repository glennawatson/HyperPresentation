// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Finds the area two fills share.</summary>
internal static class CoveredAreas
{
    /// <summary>Gets the pixels two rectangles share.</summary>
    /// <param name="first">One rectangle.</param>
    /// <param name="second">The other.</param>
    /// <returns>The shared pixels, empty when there are none.</returns>
    internal static BlitRows Shared(in BlitRows first, in BlitRows second) =>
        new(Math.Max(first.Left, second.Left), Math.Max(first.Top, second.Top), Math.Min(first.Right, second.Right), Math.Min(first.Bottom, second.Bottom));

    /// <summary>Tells whether a rectangle shares a pixel with any of the rectangles before it.</summary>
    /// <param name="parts">The rectangles before it.</param>
    /// <param name="part">The rectangle.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Overlaps(ReadOnlySpan<BlitRows> parts, in BlitRows part)
    {
        foreach (ref readonly var other in parts)
        {
            if (!Shared(other, part).IsEmpty)
            {
                return true;
            }
        }

        return false;
    }
}
