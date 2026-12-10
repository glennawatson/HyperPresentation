// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using CsCheck;
using HyperCodecs.Images;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that images decode to the premultiplied pixels their encoding holds, and that any bytes decode or are refused as the codecs document.</summary>
public sealed class ImagePixelsFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The largest side of a generated image.</summary>
    private const int MostSide = 9;

    /// <summary>The most bytes of a random file.</summary>
    private const int MostBytes = 400;

    /// <summary>The largest channel value.</summary>
    private const double Full = 255;

    /// <summary>The place of blue in a premultiplied BGRA pixel, and of blue in a straight RGBA pixel.</summary>
    private const int Blue = 2;

    /// <summary>The place of alpha in both pixel layouts.</summary>
    private const int Alpha = 3;

    /// <summary>Gets small images as straight RGBA, with fully clear and fully opaque pixels on purpose.</summary>
    private static Gen<(int Width, int Height, byte[] Rgba)> Images { get; } =
        from width in Gen.Int[1, MostSide]
        from height in Gen.Int[1, MostSide]
        from rgba in Gen.Frequency((FuzzCounts.Common, Gen.Byte), (FuzzCounts.Rare, Gen.OneOf(Gen.Const(byte.MinValue), Gen.Const(byte.MaxValue)))).Array[width * height * PixelBytes]
        select (width, height, rgba);

    /// <summary>Verifies that a PNG of any small image decodes to its size and to each pixel's colour multiplied by its alpha, in BGRA order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_GivesThePremultipliedPixelsAnEncodingHolds()
    {
        var checkedCases = 0;
        Images.Sample(
            (width, height, rgba) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var size = new ImageSize(width, height);
                var encoded = new ArrayBufferWriter<byte>();
                ImageEncoders.Encode(ImageFileFormat.Png, rgba, size, encoded, CancellationToken.None);
                var image = ImagePixels.Decode(encoded.WrittenMemory, CancellationToken.None);
                return image.Width == width && image.Height == height && image.IsComplete && image.Bgra.Span.SequenceEqual(Premultiplied(rgba));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that any bytes, a valid image cut short or changed, or no image at all, either decode to a complete image or are
    /// refused with the errors the codecs document: an unknown format, or data that does not hold an image.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_AnyBytes_GivesACompleteImageOrRefusesThem()
    {
        var checkedCases = 0;
        var damaged = from image in Images
                      from cut in Gen.Int[0, MostBytes]
                      from flips in Gen.Select(Gen.Int[0, MostBytes], Gen.Byte).Array[0, PixelBytes]
                      select Damage(image, cut, flips);
        Gen.Frequency((FuzzCounts.Common, damaged), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBytes])).Sample(
            bytes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    return ImagePixels.Decode(bytes, CancellationToken.None).IsComplete;
                }
                catch (Exception exception) when (exception is NotSupportedException or InvalidDataException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Encodes an image as PNG, then cuts it short and changes some of its bytes.</summary>
    /// <param name="image">The image.</param>
    /// <param name="cut">How many bytes to keep, past the encoding's length keeping it whole.</param>
    /// <param name="flips">Places to change and the values to put there.</param>
    /// <returns>The damaged bytes.</returns>
    private static byte[] Damage((int Width, int Height, byte[] Rgba) image, int cut, (int Place, byte Value)[] flips)
    {
        var encoded = new ArrayBufferWriter<byte>();
        ImageEncoders.Encode(ImageFileFormat.Png, image.Rgba, new(image.Width, image.Height), encoded, CancellationToken.None);
        var bytes = encoded.WrittenSpan[..Math.Min(cut, encoded.WrittenCount)].ToArray();
        foreach (var (place, value) in flips)
        {
            if (place < bytes.Length)
            {
                bytes[place] = value;
            }
        }

        return bytes;
    }

    /// <summary>Works out premultiplied BGRA from straight RGBA, rounding each channel times alpha over 255 to the nearest.</summary>
    /// <param name="rgba">The straight pixels.</param>
    /// <returns>The premultiplied pixels.</returns>
    private static byte[] Premultiplied(byte[] rgba)
    {
        var bgra = new byte[rgba.Length];
        for (var at = 0; at < rgba.Length; at += PixelBytes)
        {
            var alpha = rgba[at + Alpha];
            bgra[at] = Times(rgba[at + Blue], alpha);
            bgra[at + 1] = Times(rgba[at + 1], alpha);
            bgra[at + Blue] = Times(rgba[at], alpha);
            bgra[at + Alpha] = alpha;
        }

        return bgra;
    }

    /// <summary>Multiplies a channel by an alpha, both out of 255.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="alpha">The alpha.</param>
    /// <returns>The product, rounded to the nearest.</returns>
    private static byte Times(byte channel, byte alpha) => (byte)Math.Round(channel * alpha / Full);
}
