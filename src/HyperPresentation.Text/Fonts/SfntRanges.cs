// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Checks the tables a font file lists.</summary>
internal static class SfntRanges
{
    /// <summary>
    /// Checks every table of a directory lies within the data, so a damaged font is refused when it is opened rather than failing the
    /// first time a table is looked up, which for the shaping tables is while text is drawn.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="directory">The directory.</param>
    /// <exception cref="FontFormatException">A table's range exceeds the data.</exception>
    internal static void CheckRanges(ReadOnlySpan<byte> data, SfntDirectory directory)
    {
        for (var i = 0; i < directory.TableCount; i++)
        {
            var record = directory.Offset + SfntDirectory.HeaderSize + (i * SfntDirectory.RecordSize);
            var offset = FontBytes.U32(data, record + SfntDirectory.RecordOffset);
            var length = FontBytes.U32(data, record + SfntDirectory.RecordLength);
            if (offset > data.Length || length > data.Length - offset)
            {
                throw new FontFormatException("The font table range exceeds its data.");
            }
        }
    }
}
