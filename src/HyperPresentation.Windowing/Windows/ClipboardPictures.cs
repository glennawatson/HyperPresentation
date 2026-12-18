// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperCodecs.Images;
using HyperCodecs.Images.Png;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Turns clipboard pictures into PNG files and back, the format the platform clipboards carry.</summary>
public static class ClipboardPictures
{
    /// <summary>The most pixels a pasted picture may have: 64 million.</summary>
    private const long MostPixels = 1L << 26;

    /// <summary>Encodes a picture as a PNG.</summary>
    /// <param name="image">The picture.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The PNG file.</returns>
    /// <exception cref="ArgumentException">The picture is not complete.</exception>
    public static byte[] ToPng(ClipboardImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!image.IsComplete)
        {
            throw new ArgumentException("The pixels do not fill the picture's dimensions.", nameof(image));
        }

        ArrayBufferWriter<byte> writer = new();
        PngEncoder.Encode(image.Rgba.Span, new(image.Width, image.Height), false, writer, cancellationToken);
        return [.. writer.WrittenSpan];
    }

    /// <summary>Decodes a picture file, such as a PNG or a BMP, that was pasted.</summary>
    /// <param name="encoded">The file's bytes.</param>
    /// <param name="cancellationToken">Cancels decoding.</param>
    /// <returns>The picture, or <see langword="null"/> when the bytes are no picture the codecs read, or it is larger than 64 million pixels.</returns>
    public static ClipboardImage? FromEncoded(ReadOnlyMemory<byte> encoded, CancellationToken cancellationToken)
    {
        try
        {
            var size = ImageDecoders.GetSize(encoded.Span, cancellationToken);
            if (!CanPaste(size.Width, size.Height))
            {
                return null;
            }

            var pixels = new byte[size.Width * size.Height * ClipboardImage.BytesPerPixel];
            _ = ImageDecoders.Decode(encoded, pixels, cancellationToken);
            return new(size.Width, size.Height, pixels);
        }
        catch (Exception error) when (error is InvalidDataException or NotSupportedException or ArgumentException or OverflowException or IndexOutOfRangeException)
        {
            // What another program puts on the clipboard is untrusted, and a damaged picture pastes as nothing.
            return null;
        }
    }

    /// <summary>Determines whether a picture of a claimed size is one a paste takes.</summary>
    /// <param name="width">The claimed width.</param>
    /// <param name="height">The claimed height.</param>
    /// <returns><see langword="true"/> when both sides are positive and there are no more than 64 million pixels.</returns>
    internal static bool CanPaste(int width, int height) => width > 0 && height > 0 && (long)width * height <= MostPixels;
}
