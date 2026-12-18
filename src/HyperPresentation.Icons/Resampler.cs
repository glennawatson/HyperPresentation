// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Icons;

/// <summary>Scales a decoded picture to the sizes an icon is baked at.</summary>
public static class Resampler
{
    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>The divisor that centres a picture in the room left around it.</summary>
    private const int Halves = 2;

    /// <summary>Scales a picture to fit a square, keeping its shape and centring it, averaging the pixels that fall in each new pixel.</summary>
    /// <param name="source">The picture, with its pixels.</param>
    /// <param name="size">The side of the square in pixels.</param>
    /// <returns>The premultiplied BGRA pixels of the square.</returns>
    public static byte[] Fit(ImagePixels source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        var pixels = new byte[size * size * PixelBytes];
        Fit(source, size, pixels);
        return pixels;
    }

    /// <summary>Scales a picture to fit a square in a buffer of the caller's, keeping its shape and centring it.</summary>
    /// <param name="source">The picture, with its pixels.</param>
    /// <param name="size">The side of the square in pixels.</param>
    /// <param name="pixels">Receives the premultiplied BGRA pixels of the square, four bytes each; what it held is replaced.</param>
    /// <exception cref="ArgumentException"><paramref name="pixels"/> is smaller than the square.</exception>
    public static void Fit(ImagePixels source, int size, Span<byte> pixels)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        var length = (long)size * size * PixelBytes;
        if (pixels.Length < length)
        {
            throw new ArgumentException("The buffer has no room for the square.", nameof(pixels));
        }

        pixels.Slice(0, (int)length).Clear();
        if (!source.IsComplete)
        {
            return;
        }

        var scale = Math.Min((double)size / source.Width, (double)size / source.Height);
        var width = Math.Clamp((int)Math.Round(source.Width * scale), 1, size);
        var height = Math.Clamp((int)Math.Round(source.Height * scale), 1, size);
        var left = (size - width) / Halves;
        var top = (size - height) / Halves;
        var from = source.Bgra.Span;
        for (var y = 0; y < height; y++)
        {
            var y0 = y * source.Height / height;
            var y1 = Math.Max(y0 + 1, Math.Min(source.Height, ((y + 1) * source.Height) / height));
            for (var x = 0; x < width; x++)
            {
                var x0 = x * source.Width / width;
                var x1 = Math.Max(x0 + 1, Math.Min(source.Width, ((x + 1) * source.Width) / width));
                Average(from, source.Width, new(x0, x1, y0, y1), pixels.Slice((((top + y) * size) + left + x) * PixelBytes, PixelBytes));
            }
        }
    }

    /// <summary>Averages a block of premultiplied pixels into one.</summary>
    /// <param name="from">The source pixels.</param>
    /// <param name="stride">The source width in pixels.</param>
    /// <param name="block">The block.</param>
    /// <param name="into">The four bytes of the new pixel.</param>
    private static void Average(ReadOnlySpan<byte> from, int stride, Block block, Span<byte> into)
    {
        var count = (block.X1 - block.X0) * (block.Y1 - block.Y0);
        for (var channel = 0; channel < PixelBytes; channel++)
        {
            var sum = 0;
            for (var y = block.Y0; y < block.Y1; y++)
            {
                for (var x = block.X0; x < block.X1; x++)
                {
                    sum += from[(((y * stride) + x) * PixelBytes) + channel];
                }
            }

            into[channel] = (byte)(sum / count);
        }
    }

    /// <summary>A block of pixels of a picture.</summary>
    /// <param name="X0">The first column.</param>
    /// <param name="X1">The column after the last.</param>
    /// <param name="Y0">The first row.</param>
    /// <param name="Y1">The row after the last.</param>
    private readonly record struct Block(int X0, int X1, int Y0, int Y1);
}
