// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Icons;

/// <summary>Writes a baked icon into a surface: a mask takes the control's colour, and a picture is copied as it is.</summary>
public static class IconRaster
{
    /// <summary>The bit offset of the red channel in a 0xAARRGGBB colour.</summary>
    private const int RedShift = 16;

    /// <summary>The bit offset of the green channel in a 0xAARRGGBB colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The bit offset of the alpha channel in a 0xAARRGGBB colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits in a channel.</summary>
    private const int ChannelBits = 8;

    /// <summary>The largest value of a channel.</summary>
    private const int ChannelMost = 255;

    /// <summary>The bytes in one pixel of a surface.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>The offset of the green byte in a BGRA pixel.</summary>
    private const int GreenAt = 1;

    /// <summary>The offset of the red byte in a BGRA pixel.</summary>
    private const int RedAt = 2;

    /// <summary>The offset of the alpha byte in a BGRA pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>Gives a row of a mask a colour: each byte of opacity becomes a premultiplied BGRA pixel of the colour, as a glyph is drawn.</summary>
    /// <param name="mask">One byte of opacity for each pixel.</param>
    /// <param name="bgra">Receives four bytes for each pixel of <paramref name="mask"/>.</param>
    /// <param name="argb">The colour as 0xAARRGGBB; its alpha scales every pixel's opacity.</param>
    /// <exception cref="ArgumentException"><paramref name="bgra"/> has no room for four bytes of each pixel of <paramref name="mask"/>.</exception>
    public static void TintRow(ReadOnlySpan<byte> mask, Span<byte> bgra, uint argb)
    {
        if (bgra.Length / PixelBytes < mask.Length)
        {
            throw new ArgumentException("The pixels have no room for four bytes of each pixel of the mask.", nameof(bgra));
        }

        var red = (int)((argb >> RedShift) & ChannelMost);
        var green = (int)((argb >> GreenShift) & ChannelMost);
        var blue = (int)(argb & ChannelMost);
        var opacity = (int)(argb >> AlphaShift);
        if (mask.Length >= Vector128<byte>.Count)
        {
            var ink = new Ink(Vector128.Create((uint)blue), Vector128.Create((uint)green), Vector128.Create((uint)red), Vector128.Create((uint)opacity));
            TintVectors(mask, MemoryMarshal.Cast<byte, uint>(bgra), in ink);
            return;
        }

        for (var i = 0; i < mask.Length; i++)
        {
            var alpha = mask[i] * opacity / ChannelMost;
            var at = i * PixelBytes;
            bgra[at] = (byte)(blue * alpha / ChannelMost);
            bgra[at + GreenAt] = (byte)(green * alpha / ChannelMost);
            bgra[at + RedAt] = (byte)(red * alpha / ChannelMost);
            bgra[at + AlphaAt] = (byte)alpha;
        }
    }

    /// <summary>Writes an icon's pixels for a key into a surface.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="key">What the surface shows.</param>
    /// <returns><see langword="true"/> when the icon had the size and it was written.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Write(RenderTarget target, in IconKey key) => key.Image.Write(target, key.Size, key.Color);

    /// <summary>Tints a row sixteen pixels at a time; the last sixteen overlap those before when the row is not a multiple of sixteen.</summary>
    /// <param name="mask">At least sixteen bytes of opacity.</param>
    /// <param name="pixels">Receives one pixel for each byte of <paramref name="mask"/>.</param>
    /// <param name="ink">The colour in every lane.</param>
    private static void TintVectors(ReadOnlySpan<byte> mask, Span<uint> pixels, in Ink ink)
    {
        var last = mask.Length - Vector128<byte>.Count;
        var lanes = Vector128<uint>.Count;
        for (var at = 0; at < mask.Length; at += Vector128<byte>.Count)
        {
            var from = Math.Min(at, last);
            var bytes = Vector128.Create(mask.Slice(from, Vector128<byte>.Count));
            var lower = Vector128.WidenLower(bytes);
            var upper = Vector128.WidenUpper(bytes);
            var into = pixels.Slice(from, Vector128<byte>.Count);
            Tint(Vector128.WidenLower(lower), in ink).CopyTo(into);
            into = into.Slice(lanes);
            Tint(Vector128.WidenUpper(lower), in ink).CopyTo(into);
            into = into.Slice(lanes);
            Tint(Vector128.WidenLower(upper), in ink).CopyTo(into);
            Tint(Vector128.WidenUpper(upper), in ink).CopyTo(into.Slice(lanes));
        }
    }

    /// <summary>Makes premultiplied BGRA pixels of a colour from opacities.</summary>
    /// <param name="mask">One opacity in each lane.</param>
    /// <param name="ink">The colour in every lane.</param>
    /// <returns>One pixel in each lane.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<uint> Tint(Vector128<uint> mask, in Ink ink)
    {
        var alpha = DivideByChannelMost(mask * ink.Opacity);
        return DivideByChannelMost(ink.Blue * alpha)
            | (DivideByChannelMost(ink.Green * alpha) << GreenShift)
            | (DivideByChannelMost(ink.Red * alpha) << RedShift)
            | (alpha << AlphaShift);
    }

    /// <summary>Divides each lane by 255, rounding down, which is exact for any product of two channels.</summary>
    /// <param name="value">The products.</param>
    /// <returns>The quotients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<uint> DivideByChannelMost(Vector128<uint> value) => (value + Vector128<uint>.One + (value >> ChannelBits)) >> ChannelBits;

    /// <summary>A colour repeated in every lane.</summary>
    /// <param name="Blue">The blue channel.</param>
    /// <param name="Green">The green channel.</param>
    /// <param name="Red">The red channel.</param>
    /// <param name="Opacity">The colour's alpha.</param>
    private readonly record struct Ink(Vector128<uint> Blue, Vector128<uint> Green, Vector128<uint> Red, Vector128<uint> Opacity);
}
