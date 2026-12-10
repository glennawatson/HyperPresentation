// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks filling and drawing a colour over a row of any pixels, and blending one row over another, against plain per-channel
/// arithmetic on premultiplied pixels: a fill replaces each whole pixel, and source over gives the source plus the destination scaled
/// by what the source leaves showing. Bytes past the last whole pixel are never touched.
/// </summary>
public sealed class CpuFillFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most bytes in a row, enough for the vector paths and a ragged end.</summary>
    private const int MostBytes = 160;

    /// <summary>The largest channel value.</summary>
    private const int ChannelMax = 255;

    /// <summary>Gets colours, opaque and see-through, including fully clear.</summary>
    private static Gen<uint> Colours { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.UInt),
        (FuzzCounts.Rare, Gen.OneOf(0U, 0xFF000000U, 0xFFFFFFFFU, 0x80FFFFFFU, 0x01020304U)));

    /// <summary>Verifies that a fill writes the premultiplied colour to every whole pixel and nothing else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fill_AnyRow_WritesTheColourToEveryWholePixel()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Byte.Array[0, MostBytes], Colours).Sample(
            (row, argb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = (byte[])row.Clone();
                var pixel = Premultiplied(argb);
                for (var at = 0; at + PixelBytes <= expected.Length; at += PixelBytes)
                {
                    pixel.CopyTo(expected, at);
                }

                CpuFill.Fill(row, argb);
                return row.AsSpan().SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that drawing a colour over any row blends each whole pixel as source over and leaves the ragged end alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Over_AnyRow_BlendsSourceOverEachWholePixel()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Byte.Array[0, MostBytes], Colours).Sample(
            (row, argb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = (byte[])row.Clone();
                var source = Premultiplied(argb);
                for (var at = 0; at + PixelBytes <= expected.Length; at += PixelBytes)
                {
                    SourceOver(expected.AsSpan(at, PixelBytes), source);
                }

                CpuFill.Over(row, argb);
                return row.AsSpan().SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that blending one row of premultiplied pixels over another is source over for each whole pixel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlendRow_AnyRows_BlendsSourceOverEachWholePixel()
    {
        var checkedCases = 0;
        Gen.Int[0, MostBytes / PixelBytes].SelectMany(static pixels => Gen.Select(Gen.Byte.Array[pixels * PixelBytes], PremultipliedRow(pixels))).Sample(
            (to, from) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = (byte[])to.Clone();
                for (var at = 0; at < expected.Length; at += PixelBytes)
                {
                    SourceOver(expected.AsSpan(at, PixelBytes), from.AsSpan(at, PixelBytes));
                }

                CpuBlend.BlendRow(to, from);
                return to.AsSpan().SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gets rows of valid premultiplied pixels, each channel at most its alpha.</summary>
    /// <param name="pixels">The pixels in the row.</param>
    /// <returns>The generator.</returns>
    private static Gen<byte[]> PremultipliedRow(int pixels) =>
        Colours.Select(Premultiplied).Array[pixels].Select(static row => row.SelectMany(static pixel => pixel).ToArray());

    /// <summary>Premultiplies a colour the plain way, giving its bytes in pixel order: blue, green, red, alpha.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <returns>The pixel's bytes.</returns>
    private static byte[] Premultiplied(uint argb)
    {
        var alpha = (int)(argb >> 24);
        return [Scale((int)(argb & ChannelMax), alpha), Scale((int)((argb >> 8) & ChannelMax), alpha), Scale((int)((argb >> 16) & ChannelMax), alpha), (byte)alpha];
    }

    /// <summary>Draws a premultiplied source pixel over a destination pixel, the plain way.</summary>
    /// <param name="destination">The destination pixel, changed in place.</param>
    /// <param name="source">The source pixel.</param>
    private static void SourceOver(Span<byte> destination, ReadOnlySpan<byte> source)
    {
        var showing = ChannelMax - source[PixelBytes - 1];
        for (var channel = 0; channel < PixelBytes; channel++)
        {
            destination[channel] = (byte)Math.Min(ChannelMax, source[channel] + Scale(destination[channel], showing));
        }
    }

    /// <summary>Scales a channel by a weight out of 255, rounding to the nearest.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="weight">The weight.</param>
    /// <returns>The scaled channel.</returns>
    private static byte Scale(int channel, int weight) => (byte)Math.Round(channel * weight / (double)ChannelMax);
}
