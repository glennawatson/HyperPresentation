// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Text.Fonts;

/// <summary>
/// Reads whether a font file has a character from the file's table directory and 'cmap' table alone, so a search through the
/// system's fonts reads a few kilobytes of each file it passes over rather than the whole file, which for a CJK font is tens of
/// megabytes.
/// </summary>
internal static class SfntFileCmap
{
    /// <summary>The bytes read from the start of a file: a collection's header with the offsets of its first faces.</summary>
    private const int LeadSize = 64;

    /// <summary>The largest 'cmap' table read. The largest real ones, of fonts with every Unicode plane, are a few megabytes.</summary>
    private const int LargestCmap = 16 << 20;

    /// <summary>Finds the first face of a font file whose 'cmap' maps a character.</summary>
    /// <param name="file">The open file.</param>
    /// <param name="rune">The character.</param>
    /// <param name="faces">The most faces of a collection to look at.</param>
    /// <returns>The face, or -1 when none of them has the character or the file is not a font.</returns>
    /// <exception cref="IOException">The file could not be read.</exception>
    internal static int FaceWith(SafeFileHandle file, Rune rune, int faces)
    {
        Span<byte> lead = stackalloc byte[LeadSize];
        lead = lead[..Read(file, lead, 0)];
        var count = Math.Min(SfntDirectory.FaceCount(lead), faces);
        for (var face = 0; face < count; face++)
        {
            if (FaceHas(file, SfntDirectory.FaceOffset(lead, face), rune))
            {
                return face;
            }
        }

        return -1;
    }

    /// <summary>Reads from a file until a buffer is full or the file ends.</summary>
    /// <param name="file">The open file.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">Where in the file to start.</param>
    /// <returns>The bytes read.</returns>
    /// <exception cref="IOException">The file could not be read.</exception>
    internal static int Read(SafeFileHandle file, Span<byte> buffer, long offset)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = RandomAccess.Read(file, buffer[total..], offset + total);
            if (read <= 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    /// <summary>Gets whether the face whose directory starts at an offset maps a character.</summary>
    /// <param name="file">The open file.</param>
    /// <param name="offset">The face's directory.</param>
    /// <param name="rune">The character.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool FaceHas(SafeFileHandle file, int offset, Rune rune)
    {
        Span<byte> header = stackalloc byte[SfntDirectory.HeaderSize];
        if (Read(file, header, offset) < SfntDirectory.HeaderSize || !SfntDirectory.IsFace(FontBytes.U32(header, 0)))
        {
            return false;
        }

        var size = FontBytes.U16(header, SfntDirectory.TableCountOffset) * SfntDirectory.RecordSize;
        var records = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            var read = Read(file, records.AsSpan(0, size), offset + SfntDirectory.HeaderSize);
            var cmap = SfntDirectory.FindRecord(records.AsSpan(0, read), read / SfntDirectory.RecordSize, SfntDirectory.Cmap);
            return cmap is { Offset: >= 0, Length: > 0 and <= LargestCmap } && CmapHas(file, cmap, rune);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(records);
        }
    }

    /// <summary>Gets whether a 'cmap' table maps a character, looking in the same Unicode subtables a face does.</summary>
    /// <param name="file">The open file.</param>
    /// <param name="cmap">The table's range in the file.</param>
    /// <param name="rune">The character.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool CmapHas(SafeFileHandle file, TableRange cmap, Rune rune)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(cmap.Length);
        try
        {
            // The subtable offsets of a 'cmap' count from the table's start, so the table reads on its own as if it began the data.
            var table = buffer.AsSpan(0, Read(file, buffer.AsSpan(0, cmap.Length), cmap.Offset));
            var chosen = CmapSelection.Read(table, new(0, table.Length));
            return TrueTypeCmap.Lookup(table, chosen.UnicodeFull, rune.Value) > 0 || TrueTypeCmap.Lookup(table, chosen.UnicodeBmp, rune.Value) > 0;
        }
        catch (FontFormatException)
        {
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
