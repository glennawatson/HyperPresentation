// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes a Windows <c>.ico</c> file. The layout is Microsoft's ICONDIR, ICONDIRENTRY and image format
/// (<see href="https://learn.microsoft.com/previous-versions/ms997538(v=msdn.10)"/>), and the sizes are those of
/// <see href="https://learn.microsoft.com/windows/apps/design/iconography/app-icon-construction"/>. The 256 pixel image is a PNG, which
/// Windows Vista added for large icons (<see href="https://devblogs.microsoft.com/oldnewthing/20101022-00/?p=12473"/>); smaller images are
/// 32 bit bitmaps with an AND mask, which everything that reads an icon understands.
/// </summary>
public static class IcoFile
{
    /// <summary>The bytes of the header before the directory.</summary>
    private const int HeaderBytes = 6;

    /// <summary>The bytes of one directory entry.</summary>
    private const int EntryBytes = 16;

    /// <summary>The bytes of a BITMAPINFOHEADER.</summary>
    private const int BitmapHeaderBytes = 40;

    /// <summary>The bits in one pixel.</summary>
    private const short PixelBits = 32;

    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>The offset of the planes field in a directory entry.</summary>
    private const int EntryPlanesAt = 4;

    /// <summary>The offset of the bit count in a directory entry.</summary>
    private const int EntryBitsAt = 6;

    /// <summary>The offset of the image size in a directory entry.</summary>
    private const int EntryLengthAt = 8;

    /// <summary>The offset of the image offset in a directory entry.</summary>
    private const int EntryOffsetAt = 12;

    /// <summary>The offset of the count of images in the header.</summary>
    private const int CountAt = 4;

    /// <summary>The offset of the width in a bitmap header.</summary>
    private const int WidthAt = 4;

    /// <summary>The offset of the height in a bitmap header.</summary>
    private const int HeightAt = 8;

    /// <summary>The offset of the planes in a bitmap header.</summary>
    private const int PlanesAt = 12;

    /// <summary>The offset of the bit count in a bitmap header.</summary>
    private const int BitsAt = 14;

    /// <summary>The offset of the pixel bytes in a bitmap header.</summary>
    private const int ImageSizeAt = 20;

    /// <summary>The bits in a row of the AND mask are padded to this many.</summary>
    private const int MaskRowBits = 32;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The offset of the third colour byte in a pixel.</summary>
    private const int ThirdAt = 2;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>The high bit of a mask byte, which is its leftmost pixel.</summary>
    private const int LeftmostBit = 0x80;

    /// <summary>The size written as a PNG, which a directory entry writes as zero.</summary>
    private const int PngSize = 256;

    /// <summary>The sizes Windows asks for at its display scales, which never change.</summary>
    private static readonly int[] StandardSizes = [16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, PngSize];

    /// <summary>Gets the sizes written.</summary>
    /// <returns>The sizes, smallest first, in an array the caller owns.</returns>
    public static int[] Sizes() => [.. StandardSizes];

    /// <summary>Writes the icon file of some art.</summary>
    /// <param name="art">The art.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Write(AppIconArt art, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);
        var images = new byte[StandardSizes.Length][];
        var length = HeaderBytes + (EntryBytes * StandardSizes.Length);
        for (var i = 0; i < images.Length; i++)
        {
            var size = StandardSizes[i];
            images[i] = size == PngSize ? AppIconArt.Png(art, size, cancellationToken) : Bitmap(art, size, cancellationToken);
            length += images[i].Length;
        }

        var file = new byte[length];
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(sizeof(short)), 1);
        BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(CountAt), (short)images.Length);
        var offset = HeaderBytes + (EntryBytes * images.Length);
        for (var i = 0; i < images.Length; i++)
        {
            var entry = file.AsSpan(HeaderBytes + (EntryBytes * i), EntryBytes);

            // A width and height of 256 do not fit their bytes and are written as zero.
            entry[0] = unchecked((byte)StandardSizes[i]);
            entry[1] = entry[0];
            BinaryPrimitives.WriteInt16LittleEndian(entry.Slice(EntryPlanesAt), 1);
            BinaryPrimitives.WriteInt16LittleEndian(entry.Slice(EntryBitsAt), PixelBits);
            BinaryPrimitives.WriteInt32LittleEndian(entry.Slice(EntryLengthAt), images[i].Length);
            BinaryPrimitives.WriteInt32LittleEndian(entry.Slice(EntryOffsetAt), offset);
            images[i].CopyTo(file.AsSpan(offset));
            offset += images[i].Length;
        }

        return file;
    }

    /// <summary>Writes one image as a bitmap: a header, the BGRA rows bottom up, and the AND mask of the pixels that show nothing.</summary>
    /// <param name="art">The art.</param>
    /// <param name="size">The side in pixels.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The image's bytes.</returns>
    private static byte[] Bitmap(AppIconArt art, int size, CancellationToken cancellationToken)
    {
        var stride = size * PixelBytes;
        var maskStride = (size + MaskRowBits - 1) / MaskRowBits * PixelBytes;
        var image = new byte[BitmapHeaderBytes + (stride * size) + (maskStride * size)];
        var header = image.AsSpan();
        BinaryPrimitives.WriteInt32LittleEndian(header, BitmapHeaderBytes);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(WidthAt), size);

        // The height counts the rows of the pixels and of the mask.
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(HeightAt), size << 1);
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(PlanesAt), 1);
        BinaryPrimitives.WriteInt16LittleEndian(header.Slice(BitsAt), PixelBits);
        BinaryPrimitives.WriteInt32LittleEndian(header.Slice(ImageSizeAt), (stride + maskStride) * size);

        var rented = ArrayPool<byte>.Shared.Rent(stride * size);
        try
        {
            var rgba = rented.AsSpan(0, stride * size);
            AppIconArt.Draw(art, size, rgba, cancellationToken);
            for (var y = 0; y < size; y++)
            {
                var bottomUp = size - 1 - y;
                var into = image.AsSpan(BitmapHeaderBytes + (stride * bottomUp), stride);
                var mask = image.AsSpan(BitmapHeaderBytes + (stride * size) + (maskStride * bottomUp), maskStride);
                WriteRow(rgba.Slice(stride * y, stride), into, mask);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }

        return image;
    }

    /// <summary>Writes one row of pixels and its mask bits.</summary>
    /// <param name="rgba">The straight-alpha RGBA pixels.</param>
    /// <param name="bgra">Receives the pixels as a bitmap holds them.</param>
    /// <param name="mask">Receives a set bit for each pixel that shows nothing.</param>
    private static void WriteRow(ReadOnlySpan<byte> rgba, Span<byte> bgra, Span<byte> mask)
    {
        for (var at = 0; at < rgba.Length; at += PixelBytes)
        {
            bgra[at] = rgba[at + ThirdAt];
            bgra[at + 1] = rgba[at + 1];
            bgra[at + ThirdAt] = rgba[at];
            bgra[at + AlphaAt] = rgba[at + AlphaAt];
            var x = at / PixelBytes;
            var shown = rgba[at + AlphaAt] == 0 ? LeftmostBit >> (x % ByteBits) : 0;
            mask[x / ByteBits] |= (byte)shown;
        }
    }
}
