// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>Checks the engine and glyph index a lookup is applied at.</summary>
internal static class GlyphIndex
{
    /// <summary>Throws when there is no engine, or the index is not one of its glyphs.</summary>
    /// <param name="run">The engine.</param>
    /// <param name="index">The glyph's index.</param>
    /// <exception cref="ArgumentNullException"><paramref name="run"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not a glyph's index.</exception>
    internal static void ThrowIfOutside(LayoutEngine run, int index)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, run.Buffer.Count);
    }
}
