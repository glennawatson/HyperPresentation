// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Reads the FDSelect table of a CID-keyed CFF font: which font dictionary, and so which private subroutines, each glyph uses.</summary>
public static class CffFdSelect
{
    /// <summary>The format that lists one dictionary per glyph.</summary>
    private const int ListFormat = 0;

    /// <summary>The format that gives runs of glyphs that share a dictionary.</summary>
    private const int RangeFormat = 3;

    /// <summary>The bytes of one range record: a 16-bit first glyph and an 8-bit dictionary.</summary>
    private const int RangeSize = 3;

    /// <summary>Reads the table.</summary>
    /// <param name="data">The CFF data.</param>
    /// <param name="offset">The table's offset, or 0 or less when the font has none.</param>
    /// <param name="glyphCount">The glyphs of the font, which a 16-bit glyph index limits to 65,535.</param>
    /// <param name="fontDictCount">The font dictionaries of the font.</param>
    /// <returns>The dictionary of each glyph; 0 where the table names one the font does not have.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="glyphCount"/> is negative or more than a font can have.</exception>
    /// <exception cref="FontFormatException">The offset is past the data.</exception>
    public static byte[] Read(ReadOnlySpan<byte> data, int offset, int glyphCount, int fontDictCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(glyphCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(glyphCount, ushort.MaxValue);
        if (offset < -1 || (offset > 0 && offset >= data.Length))
        {
            throw new FontFormatException("The CFF font dictionary selection offset exceeds its data.");
        }

        var select = new byte[glyphCount];
        var format = offset > 0 ? FontBytes.U8(data, offset) : -1;
        if (format == ListFormat)
        {
            FontBytes.Slice(data, offset + 1, glyphCount).CopyTo(select);
        }
        else if (format == RangeFormat)
        {
            FillRanges(data, offset + 1, select);
        }

        for (var i = 0; i < select.Length; i++)
        {
            select[i] = select[i] < fontDictCount ? select[i] : (byte)0;
        }

        return select;
    }

    /// <summary>Fills the dictionary of each glyph from the range records.</summary>
    /// <param name="data">The CFF data.</param>
    /// <param name="position">Where the range count is.</param>
    /// <param name="select">The dictionary of each glyph.</param>
    private static void FillRanges(ReadOnlySpan<byte> data, int position, Span<byte> select)
    {
        var count = FontBytes.U16(data, position);
        position += FontBytes.U16Size;
        for (var range = 0; range < count; range++)
        {
            var first = FontBytes.U16(data, position);
            var dictionary = (byte)FontBytes.U8(data, position + FontBytes.U16Size);
            var next = FontBytes.U16(data, position + RangeSize);
            position += RangeSize;
            var end = Math.Min(next, select.Length);
            if (first < end)
            {
                select[first..end].Fill(dictionary);
            }
        }
    }
}
