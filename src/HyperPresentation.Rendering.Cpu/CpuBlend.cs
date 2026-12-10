// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Blends premultiplied BGRA pixels over a destination, four pixels at a time where the processor has 128 bit vectors.</summary>
public static class CpuBlend
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bytes one vector step blends.</summary>
    private const int VectorBytes = 16;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The largest channel value.</summary>
    private const int ChannelMax = 255;

    /// <summary>Half of 256, added before the divide by 255 so it rounds to nearest.</summary>
    private const int RoundingBias = 128;

    /// <summary>The number of weight steps when two rows are mixed.</summary>
    private const uint WeightSteps = 256;

    /// <summary>The shift that divides by 256.</summary>
    private const int ByteShift = 8;

    /// <summary>The shift of the alpha channel in a pixel read as a little endian integer.</summary>
    private const int AlphaShift = 24;

    /// <summary>The alpha bits of a pixel read as a little endian integer.</summary>
    private const uint AlphaMask = 0xFF000000;

    /// <summary>The shift that moves a pixel's lower two bytes to its upper two.</summary>
    private const int HalfShift = 16;

    /// <summary>Tells whether every pixel of a row is fully opaque, so the row can be copied as it is.</summary>
    /// <param name="row">The BGRA row.</param>
    /// <returns><see langword="true"/> when every alpha byte is 255.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOpaque(ReadOnlySpan<byte> row) => IsOpaque(row, Vector128.IsHardwareAccelerated);

    /// <summary>Blends a premultiplied source row over a destination row of the same length.</summary>
    /// <param name="to">The destination row.</param>
    /// <param name="from">The source row.</param>
    /// <exception cref="ArgumentException"><paramref name="to"/> is shorter than <paramref name="from"/>.</exception>
    public static void BlendRow(Span<byte> to, ReadOnlySpan<byte> from)
    {
        // The vector loop stores without bounds checks as far as the source reaches, so a shorter destination is refused first.
        if (to.Length < from.Length)
        {
            throw new ArgumentException("The destination row is shorter than the source row.", nameof(to));
        }

        var i = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            ref var source = ref MemoryMarshal.GetReference(from);
            ref var target = ref MemoryMarshal.GetReference(to);
            var alphaMask = Vector128.Create(AlphaMask);
            for (; i <= from.Length - VectorBytes; i += VectorBytes)
            {
                var pixels = Vector128.LoadUnsafe(ref source, (nuint)i);
                var words = pixels.AsUInt32();
                if ((words & alphaMask) == alphaMask)
                {
                    // Opaque pixels cover what is under them.
                    pixels.StoreUnsafe(ref target, (nuint)i);
                    continue;
                }

                if (words == Vector128<uint>.Zero)
                {
                    // Clear pixels leave what is under them.
                    continue;
                }

                // Each pixel's alpha, spread over its four bytes.
                var alpha = words >>> AlphaShift;
                alpha |= alpha << ByteShift;
                alpha |= alpha << HalfShift;
                Over(pixels, ~alpha.AsByte(), Vector128.LoadUnsafe(ref target, (nuint)i)).StoreUnsafe(ref target, (nuint)i);
            }
        }

        for (; i < from.Length; i += BytesPerPixel)
        {
            var inverse = ChannelMax - from[i + AlphaOffset];
            for (var c = 0; c < BytesPerPixel; c++)
            {
                to[i + c] = (byte)Math.Min(ChannelMax, from[i + c] + PremultipliedColor.DivideBy255(to[i + c] * inverse));
            }
        }
    }

    /// <summary>Blends one premultiplied colour over every pixel of a destination row.</summary>
    /// <param name="to">The destination row.</param>
    /// <param name="pixel">The premultiplied colour as a little endian BGRA integer.</param>
    public static void BlendColor(Span<byte> to, uint pixel)
    {
        var inverse = ChannelMax - (int)(pixel >> AlphaShift);
        var i = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            var source = Vector128.Create(pixel).AsByte();
            var inverses = Vector128.Create((byte)inverse);
            ref var target = ref MemoryMarshal.GetReference(to);
            for (; i <= to.Length - VectorBytes; i += VectorBytes)
            {
                Over(source, inverses, Vector128.LoadUnsafe(ref target, (nuint)i)).StoreUnsafe(ref target, (nuint)i);
            }
        }

        var targets = MemoryMarshal.Cast<byte, uint>(to[i..]);
        for (var p = 0; p < targets.Length; p++)
        {
            targets[p] = OverPixel(pixel, targets[p], inverse);
        }
    }

    /// <summary>Mixes two rows of the same length into a destination row by a weight out of 256.</summary>
    /// <param name="to">The destination row.</param>
    /// <param name="upper">The row the weight moves away from.</param>
    /// <param name="lower">The row the weight moves toward.</param>
    /// <param name="weight">The weight of the lower row, from 0 to 255.</param>
    /// <exception cref="ArgumentException"><paramref name="upper"/> or <paramref name="lower"/> is shorter than <paramref name="to"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MixRows(Span<byte> to, ReadOnlySpan<byte> upper, ReadOnlySpan<byte> lower, uint weight) =>
        MixRows(to, upper, lower, weight, Vector256.IsHardwareAccelerated, Vector128.IsHardwareAccelerated);

    /// <summary>Tells whether every pixel of a row is fully opaque, on the vector path or only the scalar one.</summary>
    /// <param name="row">The BGRA row.</param>
    /// <param name="narrow">Whether to check 16 bytes at a time first.</param>
    /// <returns><see langword="true"/> when every alpha byte is 255.</returns>
    internal static bool IsOpaque(ReadOnlySpan<byte> row, bool narrow)
    {
        var pixels = MemoryMarshal.Cast<byte, uint>(row);
        var i = 0;
        if (narrow && pixels.Length >= Vector128<uint>.Count)
        {
            var all = Vector128<uint>.AllBitsSet;
            ref var first = ref MemoryMarshal.GetReference(pixels);
            for (; i <= pixels.Length - Vector128<uint>.Count; i += Vector128<uint>.Count)
            {
                all &= Vector128.LoadUnsafe(ref first, (nuint)i);
            }

            if ((all & Vector128.Create(AlphaMask)) != Vector128.Create(AlphaMask))
            {
                return false;
            }
        }

        var rest = AlphaMask;
        for (; i < pixels.Length; i++)
        {
            rest &= pixels[i];
        }

        return rest == AlphaMask;
    }

    /// <summary>Mixes two rows by a weight out of 256, using the vector widths asked for and the scalar path for the rest.</summary>
    /// <param name="to">The destination row.</param>
    /// <param name="upper">The row the weight moves away from.</param>
    /// <param name="lower">The row the weight moves toward.</param>
    /// <param name="weight">The weight of the lower row, from 0 to 255.</param>
    /// <param name="wide">Whether to mix 32 bytes at a time first.</param>
    /// <param name="narrow">Whether to mix 16 bytes at a time next.</param>
    /// <exception cref="ArgumentException"><paramref name="upper"/> or <paramref name="lower"/> is shorter than <paramref name="to"/>.</exception>
    internal static void MixRows(Span<byte> to, ReadOnlySpan<byte> upper, ReadOnlySpan<byte> lower, uint weight, bool wide, bool narrow)
    {
        // The vector loops load without bounds checks as far as the destination reaches, so shorter rows are refused first.
        if (upper.Length < to.Length || lower.Length < to.Length)
        {
            throw new ArgumentException("A row to mix is shorter than the destination row.", upper.Length < to.Length ? nameof(upper) : nameof(lower));
        }

        if (weight == 0)
        {
            upper[..to.Length].CopyTo(to);
            return;
        }

        var i = wide ? MixRowsWide(to, upper, lower, weight) : 0;
        if (narrow)
        {
            var towardLower = Vector128.Create((ushort)weight);
            var towardUpper = Vector128.Create((ushort)(WeightSteps - weight));
            ref var first = ref MemoryMarshal.GetReference(upper);
            ref var second = ref MemoryMarshal.GetReference(lower);
            ref var target = ref MemoryMarshal.GetReference(to);
            for (; i <= to.Length - VectorBytes; i += VectorBytes)
            {
                var above = Vector128.LoadUnsafe(ref first, (nuint)i);
                var below = Vector128.LoadUnsafe(ref second, (nuint)i);
                var low = ((Vector128.WidenLower(above) * towardUpper) + (Vector128.WidenLower(below) * towardLower)) >>> ByteShift;
                var high = ((Vector128.WidenUpper(above) * towardUpper) + (Vector128.WidenUpper(below) * towardLower)) >>> ByteShift;
                Vector128.Narrow(low, high).StoreUnsafe(ref target, (nuint)i);
            }
        }

        for (; i < to.Length; i++)
        {
            to[i] = (byte)(((upper[i] * (WeightSteps - weight)) + (lower[i] * weight)) >> ByteShift);
        }
    }

    /// <summary>Mixes two rows of pixels 32 bytes at a time, for as many whole 32s as the row has.</summary>
    /// <param name="to">The destination row.</param>
    /// <param name="upper">The upper row.</param>
    /// <param name="lower">The lower row.</param>
    /// <param name="weight">The weight of the lower row, out of 256.</param>
    /// <returns>The bytes written.</returns>
    private static int MixRowsWide(Span<byte> to, ReadOnlySpan<byte> upper, ReadOnlySpan<byte> lower, uint weight)
    {
        var i = 0;
        var towardLower = Vector256.Create((ushort)weight);
        var towardUpper = Vector256.Create((ushort)(WeightSteps - weight));
        ref var first = ref MemoryMarshal.GetReference(upper);
        ref var second = ref MemoryMarshal.GetReference(lower);
        ref var target = ref MemoryMarshal.GetReference(to);
        for (; i <= to.Length - Vector256<byte>.Count; i += Vector256<byte>.Count)
        {
            var above = Vector256.LoadUnsafe(ref first, (nuint)i);
            var below = Vector256.LoadUnsafe(ref second, (nuint)i);
            var low = ((Vector256.WidenLower(above) * towardUpper) + (Vector256.WidenLower(below) * towardLower)) >>> ByteShift;
            var high = ((Vector256.WidenUpper(above) * towardUpper) + (Vector256.WidenUpper(below) * towardLower)) >>> ByteShift;
            Vector256.Narrow(low, high).StoreUnsafe(ref target, (nuint)i);
        }

        return i;
    }

    /// <summary>Blends one premultiplied pixel over another.</summary>
    /// <param name="source">The source pixel.</param>
    /// <param name="target">The destination pixel.</param>
    /// <param name="inverse">255 minus the source alpha.</param>
    /// <returns>The blended pixel.</returns>
    private static uint OverPixel(uint source, uint target, int inverse)
    {
        var result = 0U;
        for (var shift = 0; shift <= AlphaShift; shift += ByteShift)
        {
            var channel = (int)((source >> shift) & ChannelMax) + PremultipliedColor.DivideBy255((int)((target >> shift) & ChannelMax) * inverse);
            result |= (uint)Math.Min(ChannelMax, channel) << shift;
        }

        return result;
    }

    /// <summary>Blends four premultiplied source pixels over four destination pixels.</summary>
    /// <param name="source">The source pixels.</param>
    /// <param name="inverse">255 minus the source alpha, repeated for each channel of its pixel.</param>
    /// <param name="target">The destination pixels.</param>
    /// <returns>The blended pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<byte> Over(Vector128<byte> source, Vector128<byte> inverse, Vector128<byte> target)
    {
        var low = DivideBy255(Vector128.WidenLower(target) * Vector128.WidenLower(inverse));
        var high = DivideBy255(Vector128.WidenUpper(target) * Vector128.WidenUpper(inverse));
        return Vector128.AddSaturate(source, Vector128.Narrow(low, high));
    }

    /// <summary>Divides eight products of two channel values by 255 and rounds to nearest.</summary>
    /// <param name="product">The products.</param>
    /// <returns>The rounded quotients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<ushort> DivideBy255(Vector128<ushort> product)
    {
        var biased = product + Vector128.Create((ushort)RoundingBias);
        return (biased + (biased >>> ByteShift)) >>> ByteShift;
    }
}
