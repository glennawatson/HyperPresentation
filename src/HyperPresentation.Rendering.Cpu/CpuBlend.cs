// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>
/// Checks and mixes rows of premultiplied BGRA pixels, 16 or 32 bytes at a time where the processor has vectors. HyperCodecs draws
/// and blends pixels; these are the two jobs it has no call for: telling whether a row is opaque, and fading between two rows.
/// </summary>
public static class CpuBlend
{
    /// <summary>The bytes one narrow vector step mixes.</summary>
    private const int VectorBytes = 16;

    /// <summary>The number of weight steps when two rows are mixed.</summary>
    private const uint WeightSteps = 256;

    /// <summary>The shift that divides by 256.</summary>
    private const int ByteShift = 8;

    /// <summary>The alpha bits of a pixel read as a little endian integer.</summary>
    private const uint AlphaMask = 0xFF000000;

    /// <summary>Tells whether every pixel of a row is fully opaque, so the row can be copied as it is.</summary>
    /// <param name="row">The BGRA row.</param>
    /// <returns><see langword="true"/> when every alpha byte is 255.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOpaque(ReadOnlySpan<byte> row) => IsOpaque(row, Vector128.IsHardwareAccelerated);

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
}
