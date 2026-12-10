// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the colour helpers against plain rounded arithmetic over every input they document.</summary>
public sealed class PremultipliedColorFuzzTests
{
    /// <summary>The largest channel value.</summary>
    private const int ChannelMax = 255;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of the third byte of a pixel, red in RGBA and blue in BGRA.</summary>
    private const int RedByte = 2;

    /// <summary>The place of the alpha byte of a pixel.</summary>
    private const int AlphaByte = 3;

    /// <summary>The most bytes swapped at once, a few pixels and a ragged end.</summary>
    private const int MostBytes = 64;

    /// <summary>Verifies that dividing any product of two channels by 255 rounds to the nearest whole number, as plain division does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DivideBy255_EveryProduct_RoundsToNearest()
    {
        var wrong = Enumerable.Range(0, (ChannelMax * ChannelMax) + 1).Where(static product => PremultipliedColor.DivideBy255(product) != Rounded(product)).ToArray();

        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>Verifies that premultiplying any colour scales each channel by its alpha, and that the vertex form only swaps red and blue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FromArgb_AnyColour_ScalesEachChannelByAlpha()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            argb =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var alpha = (int)(argb >> 24);
                var expected = ((uint)alpha << 24)
                    | ((uint)Rounded((int)((argb >> 16) & ChannelMax) * alpha) << 16)
                    | ((uint)Rounded((int)((argb >> 8) & ChannelMax) * alpha) << 8)
                    | (uint)Rounded((int)(argb & ChannelMax) * alpha);
                var swapped = (expected & 0xFF00FF00) | ((expected >> 16) & ChannelMax) | ((expected & ChannelMax) << 16);
                return PremultipliedColor.FromArgb(argb) == expected && PremultipliedColor.ToVertexColor(argb) == swapped;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that swapping red and blue in any bytes trades the first and third byte of every pixel, that swapping twice gives the
    /// bytes back, and that bytes which are not whole pixels are refused.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SwapRedBlue_AnyPixels_TradesTheFirstAndThirdBytes()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, MostBytes].Sample(
            bytes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var swapped = (byte[])bytes.Clone();
                try
                {
                    PremultipliedColor.SwapRedBlue(swapped);
                }
                catch (ArgumentException)
                {
                    return bytes.Length % PixelBytes != 0;
                }

                for (var at = 0; at < bytes.Length; at += PixelBytes)
                {
                    if (swapped[at] != bytes[at + RedByte] || swapped[at + 1] != bytes[at + 1] || swapped[at + RedByte] != bytes[at] || swapped[at + AlphaByte] != bytes[at + AlphaByte])
                    {
                        return false;
                    }
                }

                PremultipliedColor.SwapRedBlue(swapped);
                return swapped.AsSpan().SequenceEqual(bytes);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that HyperCodecs, given the colour <see cref="PremultipliedColor.ToBgraImageColor"/> makes, paints exactly the BGRA pixel
    /// the backends premultiply themselves, so a colour comes out the same on the CPU and on each GPU.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToBgraImageColor_AnyColour_PaintsThePremultipliedBgraPixel()
    {
        var checkedCases = 0;
        var onePixel = new ImageSize(1, 1);
        Gen.UInt.Sample(
            argb =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pixel = new byte[PixelBytes];
                ImageFill.Fill(pixel, new(onePixel, PixelBytes), ImageRectangle.Cover(onePixel), PremultipliedColor.ToBgraImageColor(argb), ImageBlendMode.Source, CancellationToken.None);
                return BitConverter.ToUInt32(pixel) == PremultipliedColor.FromArgb(argb);
            },
            iter: FuzzCounts.Iterations,
            print: static argb => $"{argb:X8}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Divides by 255 the plain way, rounding to the nearest; a product of whole numbers never lands on a half.</summary>
    /// <param name="product">The product.</param>
    /// <returns>The rounded quotient.</returns>
    private static int Rounded(int product) => (int)Math.Round(product / (double)ChannelMax);
}
