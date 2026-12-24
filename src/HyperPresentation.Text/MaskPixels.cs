// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text;

/// <summary>Writes a label's surface by copying its kept glyphs in the label's ink, as premultiplied BGRA.</summary>
public static class MaskPixels
{
    /// <summary>The largest value of a channel.</summary>
    private const uint Full = byte.MaxValue;

    /// <summary>Half the largest value, which rounds a division by it.</summary>
    private const uint Half = Full / 2;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bits a pixel's red is shifted by, and half of them its green.</summary>
    private const int RedShift = 16;

    /// <summary>The bits a pixel's green is shifted by.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits a pixel's alpha is shifted by.</summary>
    private const int AlphaShift = 24;

    /// <summary>The number of values coverage takes.</summary>
    private const int Levels = 256;

    /// <summary>Clears the surface and copies each glyph onto it.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">The glyphs and their colour.</param>
    /// <returns><see langword="true"/>, as the surface always holds the label afterwards.</returns>
    public static bool Write(RenderTarget target, in MaskInk ink)
    {
        var pixels = target.Pixels;
        for (var y = 0; y < target.Height; y++)
        {
            pixels.Slice(y * target.Stride, target.Width * BytesPerPixel).Clear();
        }

        // The ink at each coverage is worked out once for the label, so a pixel of a glyph costs a look up.
        Span<uint> inks = stackalloc uint[Levels];
        for (var level = 1; level < Levels; level++)
        {
            inks[level] = InkAt(ink.Color, (uint)level);
        }

        foreach (var place in ink.Places)
        {
            Copy(target, ink.Masks.CoverageOf(place.Mask), place, inks);
        }

        return true;
    }

    /// <summary>Works out the premultiplied pixel of an ink where a glyph covers part of a pixel.</summary>
    /// <param name="argb">The ink, as ARGB that is not premultiplied.</param>
    /// <param name="coverage">How much of the pixel is covered, out of 255.</param>
    /// <returns>The pixel.</returns>
    public static uint InkAt(uint argb, uint coverage)
    {
        var alpha = Scale(argb >> AlphaShift, coverage);
        var red = Scale((argb >> RedShift) & Full, alpha);
        var green = Scale((argb >> GreenShift) & Full, alpha);
        var blue = Scale(argb & Full, alpha);
        return (alpha << AlphaShift) | (red << RedShift) | (green << GreenShift) | blue;
    }

    /// <summary>Puts one premultiplied pixel over another.</summary>
    /// <param name="over">The pixel on top.</param>
    /// <param name="under">The pixel beneath.</param>
    /// <returns>The two together.</returns>
    public static uint Over(uint over, uint under)
    {
        var rest = Full - (over >> AlphaShift);
        var alpha = (over >> AlphaShift) + Scale(under >> AlphaShift, rest);
        var red = ((over >> RedShift) & Full) + Scale((under >> RedShift) & Full, rest);
        var green = ((over >> GreenShift) & Full) + Scale((under >> GreenShift) & Full, rest);
        var blue = (over & Full) + Scale(under & Full, rest);
        return (alpha << AlphaShift) | (red << RedShift) | (green << GreenShift) | blue;
    }

    /// <summary>Copies one glyph onto the surface, leaving out what falls outside it.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="coverage">The glyph's coverage.</param>
    /// <param name="place">The glyph and where it goes.</param>
    /// <param name="inks">The ink at each coverage.</param>
    private static void Copy(RenderTarget target, ReadOnlySpan<byte> coverage, in MaskPlace place, ReadOnlySpan<uint> inks)
    {
        var mask = place.Mask;
        var firstColumn = Math.Max(0, -place.X);
        var lastColumn = Math.Min(mask.Width, target.Width - place.X);
        var lastRow = Math.Min(mask.Height, target.Height - place.Y);
        for (var row = Math.Max(0, -place.Y); row < lastRow; row++)
        {
            var from = coverage.Slice(row * mask.Width, mask.Width);
            var to = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice((place.Y + row) * target.Stride, target.Width * BytesPerPixel));
            for (var column = firstColumn; column < lastColumn; column++)
            {
                var level = from[column];
                if (level == 0)
                {
                    continue;
                }

                // Glyphs seldom touch, so most pixels are written straight; where two meet, the later goes over the earlier.
                ref var pixel = ref to[place.X + column];
                pixel = pixel == 0 ? inks[level] : Over(inks[level], pixel);
            }
        }
    }

    /// <summary>Multiplies two channels, each out of 255, and rounds.</summary>
    /// <param name="value">One channel.</param>
    /// <param name="by">The other.</param>
    /// <returns>The product, out of 255.</returns>
    private static uint Scale(uint value, uint by) => ((value * by) + Half) / Full;
}
