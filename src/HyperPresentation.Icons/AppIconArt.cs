// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using HyperCodecs.Images;
using HyperCodecs.Images.Png;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Icons;

/// <summary>
/// The declared source of an app's icon, read once and drawn at each size a system's icon file asks for. Its pixels are RGBA with straight
/// alpha, which icon files and PNG hold, unlike the premultiplied pixels of a surface.
/// </summary>
/// <param name="Document">The SVG document, not compressed and with <c>currentColor</c> made black; empty for a picture.</param>
/// <param name="Picture">The decoded picture, or <see langword="null"/> for an SVG.</param>
[DebuggerDisplay("AppIconArt {Picture}")]
public sealed record AppIconArt(ReadOnlyMemory<byte> Document, ImagePixels? Picture)
{
    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>Reads a source file.</summary>
    /// <param name="source">The bytes of an SVG, an SVGZ or a picture in any format the codecs read.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The art.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a picture the codecs read.</exception>
    public static AppIconArt Read(ReadOnlyMemory<byte> source, CancellationToken cancellationToken)
    {
        if (!SvgText.IsSvg(source.Span))
        {
            return new(ReadOnlyMemory<byte>.Empty, ImagePixels.Decode(source, IconBaker.MostPixels, cancellationToken));
        }

        var text = SvgText.Decompress(source, cancellationToken);
        return new(SvgText.UsesCurrentColor(text.Span) ? SvgText.BlackenCurrentColor(text.Span) : text, null);
    }

    /// <summary>Draws the art in a square.</summary>
    /// <param name="art">The art.</param>
    /// <param name="size">The side of the square in pixels.</param>
    /// <param name="rgba">Receives the straight-alpha RGBA pixels, four bytes each.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    public static void Draw(AppIconArt art, int size, Span<byte> rgba, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);
        cancellationToken.ThrowIfCancellationRequested();
        if (art.Picture is not { } picture)
        {
            SvgRenderer.Render(art.Document, new(size, size), rgba, cancellationToken);
            return;
        }

        Resampler.Fit(picture, size, rgba);
        for (var at = 0; at < size * size * PixelBytes; at += PixelBytes)
        {
            AppIconPixels.Straighten(rgba.Slice(at, PixelBytes));
        }
    }

    /// <summary>Draws the art in a square and writes it as a PNG.</summary>
    /// <param name="art">The art.</param>
    /// <param name="size">The side of the square in pixels.</param>
    /// <param name="cancellationToken">Cancels the drawing and the writing.</param>
    /// <returns>The PNG file's bytes.</returns>
    public static byte[] Png(AppIconArt art, int size, CancellationToken cancellationToken)
    {
        var length = size * size * PixelBytes;
        var rented = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            var rgba = rented.AsSpan(0, length);
            Draw(art, size, rgba, cancellationToken);
            var file = new ArrayBufferWriter<byte>();
            PngEncoder.Encode(rgba, new(size, size), false, file, cancellationToken);
            return file.WrittenSpan.ToArray();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
