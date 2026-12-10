// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperCodecs.Images;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks decoding, rendering, loading and saving through <see cref="ImagePixels"/>.</summary>
public sealed class ImagePixelsTests
{
    /// <summary>The side of the rendered SVG.</summary>
    private const int SvgSide = 16;

    /// <summary>Gets a small red SVG square.</summary>
    private static ReadOnlySpan<byte> RedSvg => """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1 1"><rect width="1" height="1" fill="red"/></svg>"""u8;

    /// <summary>Gets one straight-alpha orange pixel at half opacity, in RGBA order.</summary>
    private static ReadOnlySpan<byte> StraightPixel => [0xFF, 0x80, 0x40, 0x80];

    /// <summary>Gets the same pixel premultiplied, in BGRA order.</summary>
    private static ReadOnlySpan<byte> PremultipliedPixel => [0x20, 0x40, 0x80, 0x80];

    /// <summary>Decodes different registered formats into the same premultiplied BGRA pixels.</summary>
    /// <param name="format">The format of the encoded bytes.</param>
    /// <param name="cancellationToken">Cancels encoding and decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ImageFileFormat.Png)]
    [Arguments(ImageFileFormat.Qoi)]
    public async Task Decode_UsesTheFormatRegistryAndConvertsAlpha(ImageFileFormat format, CancellationToken cancellationToken)
    {
        var image = ImagePixels.Decode(Encode(format, cancellationToken), cancellationToken);

        await Assert.That(image.Bgra.Span.SequenceEqual(PremultipliedPixel)).IsTrue();
        await Assert.That(image.IsComplete).IsTrue();
        await Assert.That(image.Stride).IsEqualTo(sizeof(uint));
    }

    /// <summary>Verifies that a still PNG decodes as a single-frame animation.</summary>
    /// <param name="cancellationToken">Cancels encoding and decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecodeFrame_ReadsTheFirstFrame(CancellationToken cancellationToken)
    {
        var image = ImagePixels.DecodeFrame(Encode(ImageFileFormat.Png, cancellationToken), 0, cancellationToken);

        await Assert.That(image.Bgra.Span.SequenceEqual(PremultipliedPixel)).IsTrue();
    }

    /// <summary>
    /// Verifies that an image of more pixels than the limit is refused before its pixels are allocated, and one of exactly the
    /// limit is decoded, still or as a frame.
    /// </summary>
    /// <param name="cancellationToken">Cancels encoding and decoding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_MorePixelsThanTheLimit_IsRefused(CancellationToken cancellationToken)
    {
        var encoded = Encode(ImageFileFormat.Png, cancellationToken);

        using (Assert.Multiple())
        {
            await Assert.That(() => ImagePixels.Decode(encoded, 0, cancellationToken)).Throws<InvalidDataException>();
            await Assert.That(() => ImagePixels.DecodeFrame(encoded, 0, 0, cancellationToken)).Throws<InvalidDataException>();
            await Assert.That(ImagePixels.Decode(encoded, 1, cancellationToken).IsComplete).IsTrue();
            await Assert.That(ImagePixels.DecodeFrame(encoded, 0, 1, cancellationToken).IsComplete).IsTrue();
        }
    }

    /// <summary>Verifies that the default limit lets a 100 megapixel photo through and refuses a size a few header bytes could claim.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Limited_DefaultLimit_KeepsLargePhotosAndRefusesHugeSizes()
    {
        const int photoWidth = 11_648;
        const int photoHeight = 8_736;
        const int hugeSide = 46_340;
        var photo = new ImageSize(photoWidth, photoHeight);

        using (Assert.Multiple())
        {
            await Assert.That(ImagePixels.Limited(photo, ImagePixels.DefaultMostPixels)).IsEqualTo(photo);
            await Assert.That(static () => ImagePixels.Limited(new(hugeSide, hugeSide), ImagePixels.DefaultMostPixels)).Throws<InvalidDataException>();
        }
    }

    /// <summary>Renders SVG artwork at the size requested by the control.</summary>
    /// <param name="cancellationToken">Cancels rendering.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderSvg_UsesTheRequestedViewport(CancellationToken cancellationToken)
    {
        var image = ImagePixels.RenderSvg(RedSvg.ToArray(), new(SvgSide, SvgSide), cancellationToken);

        await Assert.That(image.Width).IsEqualTo(SvgSide);
        ReadOnlySpan<byte> expected = [0x00, 0x00, 0xFF, 0xFF];
        await Assert.That(image.Bgra.Span[..sizeof(uint)].SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies that an SVG file loads at the requested size.</summary>
    /// <param name="cancellationToken">Cancels writing, reading and rendering.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadSvgAsync_RendersTheFile(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteAsync("red.svg", RedSvg.ToArray(), cancellationToken);

        var image = await ImagePixels.LoadSvgAsync(file.Path, new(SvgSide, SvgSide), cancellationToken);

        await Assert.That(image.Height).IsEqualTo(SvgSide);
    }

    /// <summary>Verifies that a saved picture loads back with the same premultiplied pixels.</summary>
    /// <param name="cancellationToken">Cancels conversion, encoding and file access.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaveAsync_RoundTripsThroughLoadAsync(CancellationToken cancellationToken)
    {
        using var file = TemporaryFile.Create("pixel.png");
        var original = new ImagePixels(1, 1, PremultipliedPixel.ToArray());

        await original.SaveAsync(file.Path, cancellationToken);
        var loaded = await ImagePixels.LoadAsync(file.Path, cancellationToken);

        await Assert.That(loaded.Bgra.Span.SequenceEqual(PremultipliedPixel)).IsTrue();
    }

    /// <summary>Verifies that a decoded image must not be null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FromDecoded_Null_Throws() =>
        await Assert.That(static () => ImagePixels.FromDecoded(null!, CancellationToken.None)).Throws<ArgumentNullException>();

    /// <summary>Verifies that a picture is complete only with a positive size and enough pixels.</summary>
    /// <param name="width">The picture width.</param>
    /// <param name="height">The picture height.</param>
    /// <param name="bytes">The number of pixel bytes.</param>
    /// <param name="complete">Whether the picture is complete.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 1, 4, false)]
    [Arguments(1, 0, 4, false)]
    [Arguments(2, 1, 4, false)]
    [Arguments(1, 1, 4, true)]
    public async Task IsComplete_NeedsSizeAndPixels(int width, int height, int bytes, bool complete) =>
        await Assert.That(new ImagePixels(width, height, new byte[bytes]).IsComplete).IsEqualTo(complete);

    /// <summary>Encodes the test pixel in a format.</summary>
    /// <param name="format">The format.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The encoded bytes.</returns>
    private static ReadOnlyMemory<byte> Encode(ImageFileFormat format, CancellationToken cancellationToken)
    {
        var bytes = new ArrayBufferWriter<byte>();
        ImageEncoders.Encode(format, StraightPixel, new(1, 1), bytes, cancellationToken);
        return bytes.WrittenMemory;
    }
}
