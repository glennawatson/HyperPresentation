// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Text.Shaping;

/// <summary>Gives back the memory of a glyph buffer.</summary>
internal static class GlyphBufferPool
{
    /// <summary>Returns the position array to the pool.</summary>
    /// <param name="positions">The array, which is emptied.</param>
    internal static void Return(ref GlyphPosition[] positions)
    {
        if (positions.Length > 0)
        {
            ArrayPool<GlyphPosition>.Shared.Return(positions);
        }

        positions = [];
    }
}
