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

    /// <summary>How far past the viewport a generated SVG number reaches.</summary>
    private const int Outside = 2;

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

    /// <summary>The attributes a generated SVG shape sets, each to a generated number.</summary>
    private static readonly string[] SvgAttributes = ["x", "y", "width", "height", "cx", "cy", "r", "rx", "ry", "x1", "y1", "x2", "y2", "stroke-width"];

    /// <summary>Gets small images as straight RGBA, with fully clear and fully opaque pixels on purpose.</summary>
    private static Gen<(int Width, int Height, byte[] Rgba)> Images { get; } =
        from width in Gen.Int[1, MostSide]
        from height in Gen.Int[1, MostSide]
        from rgba in Gen.Frequency((FuzzCounts.Common, Gen.Byte), (FuzzCounts.Rare, Gen.OneOf(Gen.Const(byte.MinValue), Gen.Const(byte.MaxValue)))).Array[width * height * PixelBytes]
        select (width, height, rgba);

    /// <summary>Gets a number for an SVG attribute: mostly in the viewport, sometimes negative, huge or not a number at all.</summary>
    private static Gen<string> SvgNumbers { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-Outside, MostSide + Outside].Select(static value => value.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const("1e308"), Gen.Const("-1e308"), Gen.Const("NaN"), Gen.Const(string.Empty), Gen.Const("0.5%"), Gen.Const("x"))));

    /// <summary>Gets one SVG shape with any numbers and colours.</summary>
    private static Gen<string> SvgShapes { get; } = Gen.Select(
        Gen.OneOf("rect", "circle", "ellipse", "line", "path", "polygon", "g"),
        SvgNumbers.Array[SvgAttributes.Length],
        Gen.OneOf("red", "#0f08", "#00ff0080", "none", "url(#missing)", "rgb(1,2,3)", "bogus"),
        static (shape, numbers, colour) => shape == "path"
            ? $"<path d=\"M{numbers[0]} {numbers[1]} L{numbers[2]} {numbers[3]} Q{numbers[4]} {numbers[5]} {numbers[0]} {numbers[3]} Z\" fill=\"{colour}\"/>"
            : $"<{shape} {string.Join(' ', SvgAttributes.Select((name, index) => $"{name}=\"{numbers[index]}\""))} points=\"{string.Join(',', numbers)}\" fill=\"{colour}\" stroke=\"{colour}\"/>");

    /// <summary>Gets SVG documents: well formed ones with any shapes, the same cut short, and any bytes.</summary>
    private static Gen<byte[]> Svgs { get; } =
        from shapes in SvgShapes.Array[0, PixelBytes]
        from size in SvgNumbers
        from cut in Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, MostBytes]))
        from noise in Gen.Frequency((FuzzCounts.Common, Gen.Const(Array.Empty<byte>())), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBytes]))
        let text = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{size}\" height=\"{size}\" viewBox=\"0 0 {MostSide} {MostSide}\">{string.Concat(shapes)}</svg>"
        let bytes = System.Text.Encoding.UTF8.GetBytes(text)
        select noise.Length > 0 ? noise : bytes[..Math.Min(cut, bytes.Length)];

    /// <summary>Verifies that a PNG of any small image decodes to its size and to each pixel's colour multiplied by its alpha, in BGRA order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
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
    [Category("Fuzz")]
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

    /// <summary>Verifies that a decoded image converts to each pixel's colour multiplied by its alpha, in BGRA order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task FromDecoded_GivesThePremultipliedPixels()
    {
        var checkedCases = 0;
        Images.Sample(
            (width, height, rgba) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var image = ImagePixels.FromDecoded(RedGreenBlueAlphaImage.CopyFrom(new(width, height), rgba, CancellationToken.None), CancellationToken.None);
                return image.Width == width && image.Height == height && image.Bgra.Span.SequenceEqual(Premultiplied(rgba));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any bytes and any frame either decode to a complete frame or are refused as the codecs document.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DecodeFrame_AnyBytes_GivesACompleteFrameOrRefusesThem()
    {
        var checkedCases = 0;
        var damaged = from image in Images
                      from cut in Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, MostBytes]))
                      select Damage(image, cut, []);
        var encodings = Gen.Frequency((FuzzCounts.Common, damaged), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBytes]));
        Gen.Select(encodings, Gen.Int[-1, PixelBytes], Gen.Int[0, MostSide * MostSide]).Sample(
            (bytes, frame, mostPixels) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    return ImagePixels.DecodeFrame(bytes, frame, mostPixels, CancellationToken.None).IsComplete
                        && ImagePixels.DecodeFrame(bytes, frame, CancellationToken.None).IsComplete;
                }
                catch (Exception exception) when (exception is NotSupportedException or InvalidDataException or ArgumentOutOfRangeException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that SVG documents with any shapes, numbers and colours, broken ones among them, render to a complete image of the
    /// viewport's size or are refused as invalid.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RenderSvg_AnyDocument_GivesTheViewportOrRefusesIt()
    {
        var checkedCases = 0;
        Gen.Select(Svgs, Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (svg, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    var image = ImagePixels.RenderSvg(svg, new(width, height), CancellationToken.None);
                    return image.Width == width && image.Height == height && image.IsComplete;
                }
                catch (InvalidDataException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies that an opaque image saved as PNG loads back the same, and an SVG file loads as the same bytes render, through files
    /// in a folder of the test's own.
    /// </summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SaveAndLoad_RoundTripThroughFiles(CancellationToken cancellationToken)
    {
        var folder = Directory.CreateTempSubdirectory("hyperpresentation-images");
        var checkedCases = 0;
        try
        {
            var opaque = Images.Select(static image => (image.Width, image.Height, Rgba: Opaque(image.Rgba)));
            await Gen.Select(opaque, Svgs).SampleAsync(
                async (image, svg) =>
                {
                    var number = Interlocked.Increment(ref checkedCases);
                    var pixels = ImagePixels.FromDecoded(RedGreenBlueAlphaImage.CopyFrom(new(image.Width, image.Height), image.Rgba, cancellationToken), cancellationToken);
                    var png = Path.Combine(folder.FullName, $"{number}.png");
                    await pixels.SaveAsync(png, cancellationToken);
                    var loaded = await ImagePixels.LoadAsync(png, cancellationToken);
                    var svgFile = Path.Combine(folder.FullName, $"{number}.svg");
                    await File.WriteAllBytesAsync(svgFile, svg, cancellationToken);
                    var size = new ImageSize(image.Width, image.Height);
                    return loaded.Bgra.Span.SequenceEqual(pixels.Bgra.Span) && await SameRenderingAsync(svg, svgFile, size, cancellationToken);
                },
                iter: FuzzCounts.CostlyIterations);
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether an SVG file loads as its bytes render, or is refused both ways.</summary>
    /// <param name="svg">The document's bytes.</param>
    /// <param name="file">The file holding them.</param>
    /// <param name="size">The viewport.</param>
    /// <param name="cancellationToken">Cancels rendering.</param>
    /// <returns><see langword="true"/> when the two agree.</returns>
    private static async Task<bool> SameRenderingAsync(byte[] svg, string file, ImageSize size, CancellationToken cancellationToken)
    {
        ImagePixels? loaded;
        try
        {
            loaded = await ImagePixels.LoadSvgAsync(file, size, cancellationToken);
        }
        catch (InvalidDataException)
        {
            loaded = null;
        }

        var rendered = RenderOrNothing(svg, size, cancellationToken);
        return rendered is null ? loaded is null : loaded is not null && rendered.Bgra.Span.SequenceEqual(loaded.Bgra.Span);
    }

    /// <summary>Renders an SVG document, giving nothing for one the renderer refuses as invalid.</summary>
    /// <param name="svg">The document's bytes.</param>
    /// <param name="size">The viewport.</param>
    /// <param name="cancellationToken">Cancels rendering.</param>
    /// <returns>The pixels, or <see langword="null"/>.</returns>
    private static ImagePixels? RenderOrNothing(byte[] svg, ImageSize size, CancellationToken cancellationToken)
    {
        try
        {
            return ImagePixels.RenderSvg(svg, size, cancellationToken);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Makes every pixel of an image opaque, so saving its premultiplied form loses nothing.</summary>
    /// <param name="rgba">The straight pixels.</param>
    /// <returns>The pixels with full alpha.</returns>
    private static byte[] Opaque(byte[] rgba)
    {
        var opaque = (byte[])rgba.Clone();
        for (var at = Alpha; at < opaque.Length; at += PixelBytes)
        {
            opaque[at] = byte.MaxValue;
        }

        return opaque;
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
