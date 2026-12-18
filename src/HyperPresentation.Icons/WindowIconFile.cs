// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes the pixels a window on Linux shows as its icon, in the form <c>HyperPresentation.Controls.Icons.WindowIcons</c> reads, so that
/// a running program decodes no picture.
/// </summary>
public static class WindowIconFile
{
    /// <summary>The bytes of one number or pixel.</summary>
    private const int NumberBytes = sizeof(uint);

    /// <summary>The offset of the third colour byte in a pixel.</summary>
    private const int ThirdAt = 2;

    /// <summary>The sizes written, which never change.</summary>
    private static readonly int[] StandardSizes = [16, 24, 32, 48, 64, 128];

    /// <summary>Gets the sizes written.</summary>
    /// <returns>The sizes, smallest first, in an array the caller owns.</returns>
    public static int[] Sizes() => [.. StandardSizes];

    /// <summary>Writes the window icon of some art.</summary>
    /// <param name="art">The art.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The data.</returns>
    public static byte[] Write(AppIconArt art, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);
        var file = new ArrayBufferWriter<byte>();
        foreach (var size in StandardSizes)
        {
            BinaryPrimitives.WriteInt32LittleEndian(file.GetSpan(NumberBytes), size);
            file.Advance(NumberBytes);
            BinaryPrimitives.WriteInt32LittleEndian(file.GetSpan(NumberBytes), size);
            file.Advance(NumberBytes);
            var length = size * size * NumberBytes;
            var pixels = file.GetSpan(length).Slice(0, length);
            AppIconArt.Draw(art, size, pixels, cancellationToken);
            for (var at = 0; at < length; at += NumberBytes)
            {
                // An ARGB number is BGRA in memory.
                (pixels[at], pixels[at + ThirdAt]) = (pixels[at + ThirdAt], pixels[at]);
            }

            file.Advance(length);
        }

        return file.WrittenSpan.ToArray();
    }
}
