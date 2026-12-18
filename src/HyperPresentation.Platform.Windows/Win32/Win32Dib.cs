// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Turns pictures into the device independent bitmap the clipboard carries, and back into a bitmap file the codecs read.</summary>
/// <remarks>Source: the <c>BITMAPINFOHEADER</c> structure of wingdi.h and the clipboard format <c>CF_DIB</c>.</remarks>
[SupportedOSPlatform("windows")]
public static class Win32Dib
{
    /// <summary>The clipboard format number of CF_DIB.</summary>
    public static readonly uint Format = 8;

    /// <summary>The place of red in a pixel given as RGBA, and of blue in a bitmap's.</summary>
    private const int First = 0;

    /// <summary>The place of green in a pixel.</summary>
    private const int Green = 1;

    /// <summary>The place of blue in a pixel given as RGBA, and of red in a bitmap's.</summary>
    private const int Third = 2;

    /// <summary>The place of alpha in a pixel.</summary>
    private const int Alpha = 3;

    /// <summary>The size of BITMAPINFOHEADER.</summary>
    private const int InfoSize = 40;

    /// <summary>The size of BITMAPFILEHEADER.</summary>
    private const int FileHeaderSize = 14;

    /// <summary>The bits of a pixel.</summary>
    private const short BitsPerPixel = 32;

    /// <summary>The offset of the number of planes.</summary>
    private const int PlanesOffset = 12;

    /// <summary>The offset of the bit count.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The offset of the compression.</summary>
    private const int CompressionOffset = 16;

    /// <summary>The offset of the number of colors used.</summary>
    private const int ColorsUsedOffset = 32;

    /// <summary>The compression of bit fields, which has three masks after the header.</summary>
    private const int BitFields = 3;

    /// <summary>The bytes of the three masks.</summary>
    private const int MaskBytes = 12;

    /// <summary>The bytes of a palette entry.</summary>
    private const int PaletteEntry = 4;

    /// <summary>The most bits of a palette picture.</summary>
    private const int PaletteBits = 8;

    /// <summary>Builds a 32 bit bottom up bitmap from a picture.</summary>
    /// <param name="image">The picture, which must be complete.</param>
    /// <returns>The DIB bytes.</returns>
    /// <exception cref="ArgumentException">The picture is not complete.</exception>
    public static byte[] FromImage(ClipboardImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!image.IsComplete)
        {
            throw new ArgumentException("The pixels do not fill the picture's dimensions.", nameof(image));
        }

        var stride = image.Width * ClipboardImage.BytesPerPixel;
        var dib = new byte[InfoSize + (stride * image.Height)];
        BinaryPrimitives.WriteInt32LittleEndian(dib, InfoSize);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(sizeof(int)), image.Width);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(sizeof(int) + sizeof(int)), image.Height);
        BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(PlanesOffset), 1);
        BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(BitCountOffset), BitsPerPixel);
        var source = image.Rgba.Span;
        for (var row = 0; row < image.Height; row++)
        {
            var from = source.Slice(row * stride, stride);
            var to = dib.AsSpan(InfoSize + ((image.Height - 1 - row) * stride), stride);
            for (var i = 0; i < stride; i += ClipboardImage.BytesPerPixel)
            {
                // The bitmap holds blue, green, red, alpha.
                to[i + First] = from[i + Third];
                to[i + Green] = from[i + Green];
                to[i + Third] = from[i + First];
                to[i + Alpha] = from[i + Alpha];
            }
        }

        return dib;
    }

    /// <summary>Puts a file header in front of a DIB, which makes it a bitmap file.</summary>
    /// <param name="dib">The DIB bytes.</param>
    /// <returns>The file, or <see langword="null"/> when the bytes are no DIB.</returns>
    public static byte[]? ToBmp(ReadOnlySpan<byte> dib)
    {
        if (dib.Length < InfoSize)
        {
            return null;
        }

        var headerSize = BinaryPrimitives.ReadInt32LittleEndian(dib);
        if (headerSize < InfoSize || headerSize > dib.Length)
        {
            return null;
        }

        var bits = BinaryPrimitives.ReadInt16LittleEndian(dib[BitCountOffset..]);
        var used = BinaryPrimitives.ReadInt32LittleEndian(dib[ColorsUsedOffset..]);
        var colors = bits <= PaletteBits && used == 0 ? 1 << Math.Max(0, (int)bits) : Math.Max(0, used);
        var masks = headerSize == InfoSize && BinaryPrimitives.ReadInt32LittleEndian(dib[CompressionOffset..]) == BitFields ? MaskBytes : 0;
        var pixels = (long)FileHeaderSize + headerSize + masks + ((long)colors * PaletteEntry);
        if (pixels > int.MaxValue)
        {
            return null;
        }

        var file = new byte[FileHeaderSize + dib.Length];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(sizeof(short)), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(BitCountOffset - sizeof(int)), (int)pixels);
        dib.CopyTo(file.AsSpan(FileHeaderSize));
        return file;
    }
}
