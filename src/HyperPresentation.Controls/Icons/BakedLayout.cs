// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// The bytes of a baked icon, and the one check of them that both the build and the loader make, so the build never writes what the loader
/// refuses. The start is a 24 byte header: <c>HPIC</c>, a version, the end point, mask or bitmap, the number of sizes, the whole length and
/// the content identity. A table of one 12 byte entry for each size follows, then the rows of each size, smallest first, each size starting
/// at a multiple of the end point's row alignment. All numbers are little endian.
/// </summary>
public static class BakedLayout
{
    /// <summary>The bytes of the header.</summary>
    public static readonly int HeaderBytes = 24;

    /// <summary>The bytes of one entry of the table of sizes.</summary>
    public static readonly int LevelBytes = 12;

    /// <summary>The version of the layout.</summary>
    public static readonly int Version = 1;

    /// <summary>The kind byte of a mask.</summary>
    public static readonly byte MaskKind = 1;

    /// <summary>The kind byte of a premultiplied BGRA picture.</summary>
    public static readonly byte BitmapKind = 2;

    /// <summary>The most sizes one icon bakes.</summary>
    public static readonly int MostLevels = 32;

    /// <summary>The largest side an icon bakes at, so a layout cannot ask for a huge picture.</summary>
    public static readonly int MostSize = 1024;

    /// <summary>The bytes in a mask pixel.</summary>
    private const int MaskPixelBytes = 1;

    /// <summary>The bytes in a BGRA pixel.</summary>
    private const int BitmapPixelBytes = 4;

    /// <summary>The row alignment of Direct3D 12, the pitch of an upload to a texture.</summary>
    private const int Direct3D12Alignment = 256;

    /// <summary>The row alignment of Metal.</summary>
    private const int MetalAlignment = 16;

    /// <summary>The row alignment of Vulkan.</summary>
    private const int VulkanAlignment = 4;

    /// <summary>Where the version is in the header.</summary>
    private const int VersionAt = 4;

    /// <summary>Where the end point is in the header.</summary>
    private const int TargetAt = 6;

    /// <summary>Where the kind is in the header.</summary>
    private const int KindAt = 7;

    /// <summary>Where the number of sizes is in the header.</summary>
    private const int CountAt = 8;

    /// <summary>Where the reserved bytes are in the header; they are zero.</summary>
    private const int ReservedAt = 10;

    /// <summary>Where the length is in the header.</summary>
    private const int LengthAt = 12;

    /// <summary>Where the identity is in the header.</summary>
    private const int IdAt = 16;

    /// <summary>Where the row pitch is in an entry of the table.</summary>
    private const int RowBytesAt = 4;

    /// <summary>Where the offset is in an entry of the table.</summary>
    private const int OffsetAt = 8;

    /// <summary>Gets the four bytes every baked icon starts with.</summary>
    private static ReadOnlySpan<byte> Magic => "HPIC"u8;

    /// <summary>Gets the baked format a framework reads. Frameworks that read the same rows share one, so one bake serves them all.</summary>
    /// <param name="target">The framework.</param>
    /// <returns>Direct3D 12 or Metal for those frameworks, <see cref="BakeTarget.Vulkan"/> for the packed format every other framework reads, and none for none.</returns>
    public static BakeTarget FormatOf(BakeTarget target) => target switch
    {
        BakeTarget.None => BakeTarget.None,
        BakeTarget.Direct3D12 => BakeTarget.Direct3D12,
        BakeTarget.Metal => BakeTarget.Metal,
        _ => BakeTarget.Vulkan,
    };

    /// <summary>Gets the row alignment of a framework.</summary>
    /// <param name="target">The framework.</param>
    /// <returns>The alignment in bytes.</returns>
    public static int RowAlignment(BakeTarget target) => FormatOf(target) switch
    {
        BakeTarget.Direct3D12 => Direct3D12Alignment,
        BakeTarget.Metal => MetalAlignment,
        _ => VulkanAlignment,
    };

    /// <summary>Gets the bytes in one pixel.</summary>
    /// <param name="isMask">Whether the icon is a mask.</param>
    /// <returns>One for a mask, four for a picture.</returns>
    public static int PixelBytes(bool isMask) => isMask ? MaskPixelBytes : BitmapPixelBytes;

    /// <summary>Rounds a number up to a multiple.</summary>
    /// <param name="value">The number.</param>
    /// <param name="alignment">The multiple, above zero.</param>
    /// <returns>The number rounded up.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="alignment"/> is not above zero.</exception>
    public static int Align(int value, int alignment)
    {
        if (alignment <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "The multiple must be above zero.");
        }

        return (value + alignment - 1) / alignment * alignment;
    }

    /// <summary>Gets the bytes from the start of a row to the start of the next, with its padding.</summary>
    /// <param name="size">The side of the square in pixels.</param>
    /// <param name="isMask">Whether the icon is a mask.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int RowBytes(int size, bool isMask, BakeTarget target) => Align(size * PixelBytes(isMask), RowAlignment(target));

    /// <summary>Gets the offset the data of the sizes starts at: the table's end, rounded up to the end point's row alignment.</summary>
    /// <param name="levelCount">The number of sizes.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The offset in bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int DataStart(int levelCount, BakeTarget target) => Align(HeaderBytes + (levelCount * LevelBytes), RowAlignment(target));

    /// <summary>Writes the header of a baked icon.</summary>
    /// <param name="into">The first <see cref="HeaderBytes"/> of the baked icon.</param>
    /// <param name="header">What it says.</param>
    /// <exception cref="ArgumentException">There is no room for the header in <paramref name="into"/>.</exception>
    public static void WriteHeader(Span<byte> into, in BakedHeader header)
    {
        if (into.Length < HeaderBytes)
        {
            throw new ArgumentException($"The header takes {HeaderBytes} bytes.", nameof(into));
        }

        Magic.CopyTo(into);
        BinaryPrimitives.WriteUInt16LittleEndian(into.Slice(VersionAt), (ushort)Version);
        into[TargetAt] = (byte)FormatOf(header.Target);
        into[KindAt] = header.IsMask ? MaskKind : BitmapKind;
        BinaryPrimitives.WriteUInt16LittleEndian(into.Slice(CountAt), (ushort)header.LevelCount);
        BinaryPrimitives.WriteUInt16LittleEndian(into.Slice(ReservedAt), 0);
        BinaryPrimitives.WriteInt32LittleEndian(into.Slice(LengthAt), header.Length);
        BinaryPrimitives.WriteInt64LittleEndian(into.Slice(IdAt), header.Id);
    }

    /// <summary>Writes one entry of the table of sizes.</summary>
    /// <param name="into">The entry's <see cref="LevelBytes"/>.</param>
    /// <param name="level">The size.</param>
    public static void WriteLevel(Span<byte> into, in BakedLevel level)
    {
        BinaryPrimitives.WriteInt32LittleEndian(into, level.Size);
        BinaryPrimitives.WriteInt32LittleEndian(into.Slice(RowBytesAt), level.RowBytes);
        BinaryPrimitives.WriteInt32LittleEndian(into.Slice(OffsetAt), level.Offset);
    }

    /// <summary>Reads one entry of the table of sizes of an icon that <see cref="Check"/> accepted.</summary>
    /// <param name="baked">The baked icon.</param>
    /// <param name="index">The entry's place from zero.</param>
    /// <returns>The size.</returns>
    public static BakedLevel ReadLevel(ReadOnlySpan<byte> baked, int index)
    {
        var entry = baked.Slice(HeaderBytes + (index * LevelBytes));
        return new(
            BinaryPrimitives.ReadInt32LittleEndian(entry),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(RowBytesAt)),
            BinaryPrimitives.ReadInt32LittleEndian(entry.Slice(OffsetAt)));
    }

    /// <summary>Checks that bytes are exactly a baked icon for an end point: the header, the table, and every row inside the bytes.</summary>
    /// <param name="baked">The bytes.</param>
    /// <param name="target">The end point that is loading them.</param>
    /// <param name="header">Receives what the start says when the bytes are good.</param>
    /// <returns>What is wrong with the bytes, or <see langword="null"/> when the loader accepts them.</returns>
    public static string? Check(ReadOnlySpan<byte> baked, BakeTarget target, out BakedHeader header)
    {
        header = default;
        if (CheckStart(baked, target) is { } start)
        {
            return start;
        }

        var kind = baked[KindAt];
        var count = BinaryPrimitives.ReadUInt16LittleEndian(baked.Slice(CountAt));
        var length = BinaryPrimitives.ReadInt32LittleEndian(baked.Slice(LengthAt));
        if ((kind != MaskKind && kind != BitmapKind) || count < 1 || count > MostLevels || length != baked.Length || BinaryPrimitives.ReadUInt16LittleEndian(baked.Slice(ReservedAt)) != 0)
        {
            return "the baked icon's header is not valid";
        }

        var isMask = kind == MaskKind;
        if (CheckLevels(baked, target, isMask, count) is { } fault)
        {
            return fault;
        }

        header = new(target, isMask, count, BinaryPrimitives.ReadInt64LittleEndian(baked.Slice(IdAt)), length);
        return null;
    }

    /// <summary>Checks the magic, the version and the end point.</summary>
    /// <param name="baked">The bytes.</param>
    /// <param name="target">The end point that is loading them.</param>
    /// <returns>What is wrong, or <see langword="null"/>.</returns>
    private static string? CheckStart(ReadOnlySpan<byte> baked, BakeTarget target)
    {
        if (baked.Length < HeaderBytes || !baked.Slice(0, Magic.Length).SequenceEqual(Magic))
        {
            return "the bytes are not a baked icon";
        }

        if (BinaryPrimitives.ReadUInt16LittleEndian(baked.Slice(VersionAt)) != Version)
        {
            return "the baked icon is of another version";
        }

        return baked[TargetAt] == (byte)FormatOf(target) ? null : $"the baked icon is for another format, not the one {target} reads";
    }

    /// <summary>Checks the table of sizes: each size is above the last, its rows are the right length, aligned, and inside the bytes, and the last ends the bytes.</summary>
    /// <param name="baked">The bytes.</param>
    /// <param name="target">The end point.</param>
    /// <param name="isMask">Whether the icon is a mask.</param>
    /// <param name="count">The number of sizes.</param>
    /// <returns>What is wrong, or <see langword="null"/>.</returns>
    private static string? CheckLevels(ReadOnlySpan<byte> baked, BakeTarget target, bool isMask, int count)
    {
        var next = DataStart(count, target);
        if (baked.Length < next)
        {
            return "the baked icon ends inside its table of sizes";
        }

        var last = 0;
        var alignment = RowAlignment(target);
        for (var i = 0; i < count; i++)
        {
            var level = ReadLevel(baked, i);
            var valid = level.Size > last && level.Size <= MostSize
                && level.RowBytes == RowBytes(level.Size, isMask, target)
                && level.Offset == next && level.Offset % alignment == 0;
            var end = (long)level.Offset + ((long)level.RowBytes * level.Size);
            if (!valid || end > baked.Length)
            {
                return $"size {i} of the baked icon is not valid";
            }

            last = level.Size;
            next = Align((int)end, alignment);
        }

        return baked.Length == LastEnd(baked, count) ? null : "the baked icon has bytes after its last size";
    }

    /// <summary>Gets where the rows of the last size end.</summary>
    /// <param name="baked">The bytes.</param>
    /// <param name="count">The number of sizes.</param>
    /// <returns>The offset after the last row.</returns>
    private static int LastEnd(ReadOnlySpan<byte> baked, int count)
    {
        var level = ReadLevel(baked, count - 1);
        return level.Offset + (level.RowBytes * level.Size);
    }
}
