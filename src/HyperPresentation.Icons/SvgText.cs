// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Icons;

/// <summary>What the bake needs to know of the text of a picture file: whether it is an SVG, and the colour of its text.</summary>
public static class SvgText
{
    /// <summary>The most bytes a compressed document may hold, so a few bytes cannot ask for gigabytes.</summary>
    public static readonly int MostDocumentBytes = 1 << 24;

    /// <summary>The bytes inflated at a time.</summary>
    private const int ChunkBytes = 4096;

    /// <summary>The first byte of a gzip stream, which holds an SVGZ document.</summary>
    private const byte GzipFirst = 0x1F;

    /// <summary>The second byte of a gzip stream.</summary>
    private const byte GzipSecond = 0x8B;

    /// <summary>The first byte of a UTF-8 byte order mark.</summary>
    private const byte BomFirst = 0xEF;

    /// <summary>The number of bytes in a byte order mark.</summary>
    private const int BomLength = 3;

    /// <summary>The CSS word an SVG uses for the colour of the text around it.</summary>
    private const string CurrentColor = "currentColor";

    /// <summary>Tells whether bytes are an SVG document or a gzipped one, which is how the bake finds what a file is when the layout does not say.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns><see langword="true"/> for a vector, and <see langword="false"/> for a picture.</returns>
    public static bool IsSvg(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == GzipFirst && bytes[1] == GzipSecond)
        {
            return true;
        }

        var at = bytes.Length >= BomLength && bytes[0] == BomFirst ? BomLength : 0;
        while (at < bytes.Length && char.IsWhiteSpace((char)bytes[at]))
        {
            at++;
        }

        return at < bytes.Length && bytes[at] == (byte)'<';
    }

    /// <summary>Tells whether an SVG document uses <c>currentColor</c>.</summary>
    /// <param name="svg">The document's bytes.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool UsesCurrentColor(ReadOnlySpan<byte> svg) => IndexOfCurrentColor(svg) >= 0;

    /// <summary>Writes an SVG document again with every <c>currentColor</c> made black, so what is drawn is a mask whose opacity is all that counts.</summary>
    /// <param name="svg">The document's bytes.</param>
    /// <returns>The new document.</returns>
    public static byte[] BlackenCurrentColor(ReadOnlySpan<byte> svg)
    {
        var found = 0;
        for (var rest = svg; IndexOfCurrentColor(rest) is >= 0 and var at; rest = rest.Slice(at + CurrentColor.Length))
        {
            found++;
        }

        var black = "#000000"u8;
        var document = new byte[svg.Length - (found * (CurrentColor.Length - black.Length))];
        var into = document.AsSpan();
        var left = svg;
        while (IndexOfCurrentColor(left) is >= 0 and var at)
        {
            left.Slice(0, at).CopyTo(into);
            black.CopyTo(into.Slice(at));
            into = into.Slice(at + black.Length);
            left = left.Slice(at + CurrentColor.Length);
        }

        left.CopyTo(into);
        return document;
    }

    /// <summary>Gets the text of an SVG document: a gzipped one inflated, and any other as it is.</summary>
    /// <param name="source">The file's bytes.</param>
    /// <param name="cancellationToken">Cancels the inflating.</param>
    /// <returns>The document, which is <paramref name="source"/> itself when it is not compressed.</returns>
    /// <exception cref="InvalidDataException">The stream is damaged, or holds more than <see cref="MostDocumentBytes"/> bytes.</exception>
    public static ReadOnlyMemory<byte> Decompress(ReadOnlyMemory<byte> source, CancellationToken cancellationToken)
    {
        if (!source.Span.StartsWith([GzipFirst, GzipSecond]))
        {
            return source;
        }

        using var file = new MemoryStream(source.ToArray(), false);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        var document = new ArrayBufferWriter<byte>();
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = gzip.Read(document.GetSpan(ChunkBytes));
            if (read == 0)
            {
                return document.WrittenMemory;
            }

            document.Advance(read);
            if (document.WrittenCount > MostDocumentBytes)
            {
                throw new InvalidDataException($"the compressed SVG holds more than {MostDocumentBytes} bytes");
            }
        }
    }

    /// <summary>Finds the first <c>currentColor</c> in a document, in any letter case.</summary>
    /// <param name="svg">The document's bytes.</param>
    /// <returns>Where the word starts, or -1.</returns>
    private static int IndexOfCurrentColor(ReadOnlySpan<byte> svg)
    {
        var from = 0;
        while (svg.Length - from >= CurrentColor.Length)
        {
            var next = svg.Slice(from).IndexOfAny((byte)'c', (byte)'C');
            if (next < 0)
            {
                return -1;
            }

            var at = from + next;
            if (svg.Length - at >= CurrentColor.Length && Ascii.EqualsIgnoreCase(svg.Slice(at, CurrentColor.Length), CurrentColor))
            {
                return at;
            }

            from = at + 1;
        }

        return -1;
    }
}
