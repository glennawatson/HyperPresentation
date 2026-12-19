// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Shaping;

/// <summary>Reads the sets of marks a font defines.</summary>
internal static class OtMarkSets
{
    /// <summary>The offset of the minor version in the header.</summary>
    private const int MinorVersionOffset = 2;

    /// <summary>The first minor version whose header has mark glyph sets.</summary>
    private const int MarkSetsMinorVersion = 2;

    /// <summary>The offset of the mark glyph sets in a version 1.2 header.</summary>
    private const int MarkGlyphSetsOffset = 12;

    /// <summary>Reads the optional mark set offset from a version 1.2 or later header.</summary>
    /// <param name="table">The GDEF table.</param>
    /// <returns>The mark set offset, or zero when absent.</returns>
    internal static int ReadMarkSets(ReadOnlySpan<byte> table) =>
        FontBytes.U16(table, MinorVersionOffset) >= MarkSetsMinorVersion && table.Length >= MarkGlyphSetsOffset + FontBytes.U16Size
            ? FontBytes.U16(table, MarkGlyphSetsOffset)
            : 0;
}
