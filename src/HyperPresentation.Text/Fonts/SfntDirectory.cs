// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text.Fonts;

/// <summary>The table directory of an sfnt font: TrueType, OpenType or the first face of a collection.</summary>
/// <param name="Offset">The offset of the directory.</param>
/// <param name="TableCount">The number of table records.</param>
[DebuggerDisplay("SfntDirectory: {TableCount} tables")]
public readonly record struct SfntDirectory(int Offset, int TableCount)
{
    /// <summary>The 'head' table tag.</summary>
    public static readonly uint Head = 0x68656164;

    /// <summary>The 'maxp' table tag.</summary>
    public static readonly uint Maxp = 0x6D617870;

    /// <summary>The 'hhea' table tag.</summary>
    public static readonly uint Hhea = 0x68686561;

    /// <summary>The 'hmtx' table tag.</summary>
    public static readonly uint Hmtx = 0x686D7478;

    /// <summary>The 'loca' table tag.</summary>
    public static readonly uint Loca = 0x6C6F6361;

    /// <summary>The 'glyf' table tag.</summary>
    public static readonly uint Glyf = 0x676C7966;

    /// <summary>The 'cmap' table tag.</summary>
    public static readonly uint Cmap = 0x636D6170;

    /// <summary>The 'post' table tag.</summary>
    public static readonly uint Post = 0x706F7374;

    /// <summary>The 'OS/2' table tag.</summary>
    public static readonly uint Os2 = 0x4F532F32;

    /// <summary>The 'CFF ' table tag.</summary>
    public static readonly uint Cff = 0x43464620;

    /// <summary>The offset of the table count in a directory.</summary>
    public static readonly int TableCountOffset = 4;

    /// <summary>The size of one table record.</summary>
    public static readonly int RecordSize = 16;

    /// <summary>The size of the directory header; constant for the offsets built from it.</summary>
    public static readonly int HeaderSize = 12;

    /// <summary>The TrueType version 1.0 sfnt tag.</summary>
    private const uint VersionOne = 0x00010000;

    /// <summary>The Apple 'true' sfnt tag.</summary>
    private const uint VersionTrue = 0x74727565;

    /// <summary>The OpenType CFF 'OTTO' sfnt tag.</summary>
    private const uint VersionOtto = 0x4F54544F;

    /// <summary>The offset of a collection's face count.</summary>
    private const int CollectionCountOffset = 8;

    /// <summary>The font collection 'ttcf' tag.</summary>
    private const uint CollectionTag = 0x74746366;

    /// <summary>The offset of the first face's offset in a collection header.</summary>
    private const int CollectionFirstFace = 12;

    /// <summary>The offset of a table's offset within its record.</summary>
    private const int RecordOffset = 8;

    /// <summary>The offset of a table's length within its record.</summary>
    private const int RecordLength = 12;

    /// <summary>Gets the number of faces in font data: the count of a collection, or 1 for a single font.</summary>
    /// <param name="data">The font data.</param>
    /// <returns>The number of faces.</returns>
    public static int FaceCount(ReadOnlySpan<byte> data)
    {
        var collection = data.Length >= CollectionFirstFace && FontBytes.U32(data, 0) == CollectionTag;
        return collection ? FontBytes.Offset32(data, CollectionCountOffset) : 1;
    }

    /// <summary>Gets where a face's directory starts in a font file: after the collection header for a face of a collection, or 0.</summary>
    /// <param name="lead">The start of the file, holding a collection's header and the offsets of its faces.</param>
    /// <param name="face">The face; 0 for a single font.</param>
    /// <returns>The offset.</returns>
    public static int FaceOffset(ReadOnlySpan<byte> lead, int face) =>
        FontBytes.U32(lead, 0) == CollectionTag ? FontBytes.Offset32(lead, CollectionFirstFace + (face * FontBytes.U32Size)) : 0;

    /// <summary>Gets whether a tag starts the directory of a TrueType or OpenType face.</summary>
    /// <param name="tag">The first four bytes of the directory.</param>
    /// <returns><see langword="true"/> for a face.</returns>
    public static bool IsFace(uint tag) => tag is VersionOne or VersionTrue or VersionOtto;

    /// <summary>Finds a table among table records.</summary>
    /// <param name="records">The records, one after another.</param>
    /// <param name="count">The number of records.</param>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table's range in the file, unchecked; empty when missing.</returns>
    public static TableRange FindRecord(ReadOnlySpan<byte> records, int count, uint tag)
    {
        for (var i = 0; i < count; i++)
        {
            var record = i * RecordSize;
            if (FontBytes.U32(records, record) == tag)
            {
                return new((int)FontBytes.U32(records, record + RecordOffset), (int)FontBytes.U32(records, record + RecordLength));
            }
        }

        return default;
    }

    /// <summary>Reads the directory of an sfnt font, or of one face of a collection.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="face">The face of a collection; 0 for a single font.</param>
    /// <param name="directory">The directory.</param>
    /// <returns><see langword="true"/> when the data holds that face with a known sfnt tag.</returns>
    /// <exception cref="FontFormatException">The parsed range exceeds the available data or its numeric width.</exception>
    public static bool TryRead(ReadOnlySpan<byte> data, int face, out SfntDirectory directory)
    {
        directory = default;
        var offset = 0;
        var tag = FontBytes.U32(data, 0);
        if (tag != CollectionTag && face != 0)
        {
            return false;
        }

        if (tag == CollectionTag)
        {
            // Table offsets in a collection count from the start of the file, so a face is read in place.
            if ((uint)face >= (uint)FaceCount(data))
            {
                return false;
            }

            offset = FontBytes.Offset32(data, CollectionFirstFace + (face * FontBytes.U32Size));
            if (offset > data.Length - HeaderSize)
            {
                throw new FontFormatException("The font collection face offset exceeds its data.");
            }

            tag = FontBytes.U32(data, offset);
        }

        if (!IsFace(tag))
        {
            return false;
        }

        var count = FontBytes.U16(data, offset + TableCountOffset);
        var available = (data.Length - offset - HeaderSize) / RecordSize;
        directory = new(offset, Math.Min(count, Math.Max(available, 0)));
        CheckRanges(data, directory);
        return directory.TableCount > 0;
    }

    /// <summary>Finds a table.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table's range, which <see cref="TryRead"/> checked lies within the data; empty when missing.</returns>
    public TableRange Find(ReadOnlySpan<byte> data, uint tag) =>
        Offset + HeaderSize <= data.Length ? FindRecord(data[(Offset + HeaderSize)..], TableCount, tag) : default;

    /// <summary>
    /// Checks every table of a directory lies within the data, so a damaged font is refused when it is opened rather than failing the
    /// first time a table is looked up, which for the shaping tables is while text is drawn.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="directory">The directory.</param>
    /// <exception cref="FontFormatException">A table's range exceeds the data.</exception>
    private static void CheckRanges(ReadOnlySpan<byte> data, SfntDirectory directory)
    {
        for (var i = 0; i < directory.TableCount; i++)
        {
            var record = directory.Offset + HeaderSize + (i * RecordSize);
            var offset = FontBytes.U32(data, record + RecordOffset);
            var length = FontBytes.U32(data, record + RecordLength);
            if (offset > data.Length || length > data.Length - offset)
            {
                throw new FontFormatException("The font table range exceeds its data.");
            }
        }
    }
}
