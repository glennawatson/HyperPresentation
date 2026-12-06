// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Compression;

namespace HyperPresentation.Controls.Tests;

/// <summary>Writes a BGRA frame as a PNG file, so a person can look at what the painters drew.</summary>
internal static class PngFile
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bit depth of a channel.</summary>
    private const byte BitDepth = 8;

    /// <summary>The PNG colour type of RGBA.</summary>
    private const byte RgbaType = 6;

    /// <summary>The bytes of the header chunk's data.</summary>
    private const int HeaderBytes = 13;

    /// <summary>The place of the bit depth in the header.</summary>
    private const int DepthAt = 8;

    /// <summary>The place of the colour type in the header.</summary>
    private const int TypeAt = 9;

    /// <summary>The place of blue in a BGRA pixel and red in an RGBA one.</summary>
    private const int Far = 2;

    /// <summary>The CRC-32 polynomial.</summary>
    private const uint Polynomial = 0xEDB88320;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Gets the file signature.</summary>
    private static ReadOnlySpan<byte> Signature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Writes a frame.</summary>
    /// <param name="path">The file.</param>
    /// <param name="bgra">The pixels.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal static void Write(string path, ReadOnlySpan<byte> bgra, int width, int height)
    {
        using var file = File.Create(path);
        file.Write(Signature);
        Span<byte> header = stackalloc byte[HeaderBytes];
        header.Clear();
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[PixelBytes..], height);
        header[DepthAt] = BitDepth;
        header[TypeAt] = RgbaType;
        Chunk(file, "IHDR"u8, header);
        Chunk(file, "IDAT"u8, Compress(bgra, width, height));
        Chunk(file, "IEND"u8, []);
    }

    /// <summary>Turns BGRA rows into filtered RGBA rows and deflates them.</summary>
    /// <param name="bgra">The pixels.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The compressed data.</returns>
    private static byte[] Compress(ReadOnlySpan<byte> bgra, int width, int height)
    {
        using var memory = new MemoryStream();
        using (var zlib = new ZLibStream(memory, CompressionLevel.Fastest, true))
        {
            var row = new byte[(width * PixelBytes) + 1];
            for (var y = 0; y < height; y++)
            {
                var source = bgra.Slice(y * width * PixelBytes, width * PixelBytes);
                for (var x = 0; x < source.Length; x += PixelBytes)
                {
                    row[x + 1] = source[x + Far];
                    row[x + 1 + 1] = source[x + 1];
                    row[x + 1 + Far] = source[x];
                    row[x + PixelBytes] = source[x + Far + 1];
                }

                zlib.Write(row);
            }
        }

        return memory.ToArray();
    }

    /// <summary>Writes a chunk with its length and check.</summary>
    /// <param name="file">The file.</param>
    /// <param name="type">The chunk type.</param>
    /// <param name="data">The data.</param>
    private static void Chunk(Stream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[PixelBytes];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(type);
        file.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~Crc(Crc(uint.MaxValue, type), data));
        file.Write(number);
    }

    /// <summary>Runs bytes through CRC-32.</summary>
    /// <param name="crc">The check so far.</param>
    /// <param name="data">The bytes.</param>
    /// <returns>The check.</returns>
    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var b in data)
        {
            crc ^= b;
            for (var bit = 0; bit < ByteBits; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ Polynomial : crc >> 1;
            }
        }

        return crc;
    }
}
