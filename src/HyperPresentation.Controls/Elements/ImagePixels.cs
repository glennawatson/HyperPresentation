// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs.Images;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>A picture an app gives an image view: premultiplied BGRA pixels, rows top to bottom with no gap between them.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Bgra">The pixels, four bytes each.</param>
[DebuggerDisplay("ImagePixels {Width}x{Height}")]
public sealed record ImagePixels(int Width, int Height, ReadOnlyMemory<byte> Bgra)
{
    /// <summary>
    /// Gets the most pixels an image is decoded with unless the caller says otherwise: 2 to the power of 27, about 134 million, which
    /// a 100 megapixel photo fits and which needs 512 MiB of pixels. An image's header gives its size before any pixel is read, so a
    /// few bytes could otherwise ask for gigabytes.
    /// </summary>
    public static long DefaultMostPixels => 1L << 27;

    /// <summary>Gets the bytes in one row.</summary>
    public int Stride => Width * BytesPerPixel;

    /// <summary>Gets a value indicating whether the pixels fill the size given.</summary>
    public bool IsComplete => Width > 0 && Height > 0 && (long)Width * Height <= Bgra.Length / BytesPerPixel;

    /// <summary>Gets the bytes in one pixel.</summary>
    private static int BytesPerPixel => sizeof(uint);

    /// <summary>Decodes a still image using the HyperCodecs format registry, refusing one of more than <see cref="DefaultMostPixels"/>.</summary>
    /// <param name="encoded">The complete encoded image.</param>
    /// <param name="cancellationToken">Cancels parsing, decoding or pixel conversion.</param>
    /// <returns>Pixels ready for an image view.</returns>
    /// <exception cref="NotSupportedException">The bytes are not in a format the codecs read.</exception>
    /// <exception cref="InvalidDataException">The bytes do not hold a whole image, or it has more pixels than the limit or one buffer holds.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ImagePixels Decode(ReadOnlyMemory<byte> encoded, CancellationToken cancellationToken) => Decode(encoded, DefaultMostPixels, cancellationToken);

    /// <summary>Decodes a still image using the HyperCodecs format registry, refusing one of more pixels than a limit.</summary>
    /// <param name="encoded">The complete encoded image.</param>
    /// <param name="mostPixels">The most pixels to decode; <see cref="long.MaxValue"/> sets no limit beyond what one buffer holds.</param>
    /// <param name="cancellationToken">Cancels parsing, decoding or pixel conversion.</param>
    /// <returns>Pixels ready for an image view.</returns>
    /// <exception cref="NotSupportedException">The bytes are not in a format the codecs read.</exception>
    /// <exception cref="InvalidDataException">The bytes do not hold a whole image, or it has more pixels than the limit or one buffer holds.</exception>
    public static ImagePixels Decode(ReadOnlyMemory<byte> encoded, long mostPixels, CancellationToken cancellationToken)
    {
        var size = Limited(ImageDecoders.GetSize(encoded.Span, cancellationToken), mostPixels);
        var pixels = GC.AllocateUninitializedArray<byte>(size.RedGreenBlueAlphaByteCount);
        _ = ImageDecoders.Decode(encoded, pixels, cancellationToken);
        return Convert(size, pixels, cancellationToken);
    }

    /// <summary>
    /// Loads any still image format the HyperCodecs file reader supports, at whatever size its header gives. For a file the app
    /// did not choose, read its bytes and call <see cref="Decode(ReadOnlyMemory{byte}, long, CancellationToken)"/>, which limits the size.
    /// </summary>
    /// <param name="path">The image file, including its extension for formats with no signature.</param>
    /// <param name="cancellationToken">Cancels reading, decoding or pixel conversion.</param>
    /// <returns>A task that yields pixels ready for an image view.</returns>
    public static async ValueTask<ImagePixels> LoadAsync(string path, CancellationToken cancellationToken)
    {
        var image = await ImageFiles.LoadAsync(path, cancellationToken).ConfigureAwait(false);
        return FromDecoded(image, cancellationToken);
    }

    /// <summary>Renders static SVG or SVGZ at the requested size.</summary>
    /// <param name="encoded">The SVG document or its compressed form.</param>
    /// <param name="viewport">The output size in pixels.</param>
    /// <param name="cancellationToken">Cancels rendering or pixel conversion.</param>
    /// <returns>Pixels ready for an image view.</returns>
    public static ImagePixels RenderSvg(ReadOnlyMemory<byte> encoded, ImageSize viewport, CancellationToken cancellationToken)
    {
        var pixels = GC.AllocateUninitializedArray<byte>(viewport.RedGreenBlueAlphaByteCount);
        SvgRenderer.Render(encoded, viewport, pixels, cancellationToken);
        return Convert(viewport, pixels, cancellationToken);
    }

    /// <summary>Loads and renders an SVG or SVGZ file at the requested size.</summary>
    /// <param name="path">The SVG file.</param>
    /// <param name="viewport">The output size in pixels.</param>
    /// <param name="cancellationToken">Cancels reading, rendering or pixel conversion.</param>
    /// <returns>A task that yields pixels ready for an image view.</returns>
    public static async ValueTask<ImagePixels> LoadSvgAsync(string path, ImageSize viewport, CancellationToken cancellationToken)
    {
        var image = await ImageFiles.LoadSvgAsync(path, viewport, cancellationToken).ConfigureAwait(false);
        return FromDecoded(image, cancellationToken);
    }

    /// <summary>Decodes a composited GIF, APNG or WebP frame, refusing an animation of more than <see cref="DefaultMostPixels"/>.</summary>
    /// <param name="encoded">The complete animated image.</param>
    /// <param name="index">The zero-based display frame index.</param>
    /// <param name="cancellationToken">Cancels decoding or pixel conversion.</param>
    /// <returns>The display canvas at the selected frame.</returns>
    /// <exception cref="NotSupportedException">The bytes are not an animated format the codecs read.</exception>
    /// <exception cref="InvalidDataException">The bytes do not hold a whole animation, or it has more pixels than the limit or one buffer holds.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ImagePixels DecodeFrame(ReadOnlyMemory<byte> encoded, int index, CancellationToken cancellationToken) =>
        DecodeFrame(encoded, index, DefaultMostPixels, cancellationToken);

    /// <summary>Decodes a composited GIF, APNG or WebP frame, refusing an animation of more pixels than a limit.</summary>
    /// <param name="encoded">The complete animated image.</param>
    /// <param name="index">The zero-based display frame index.</param>
    /// <param name="mostPixels">The most pixels to decode; <see cref="long.MaxValue"/> sets no limit beyond what one buffer holds.</param>
    /// <param name="cancellationToken">Cancels decoding or pixel conversion.</param>
    /// <returns>The display canvas at the selected frame.</returns>
    /// <exception cref="NotSupportedException">The bytes are not an animated format the codecs read.</exception>
    /// <exception cref="InvalidDataException">The bytes do not hold a whole animation, or it has more pixels than the limit or one buffer holds.</exception>
    public static ImagePixels DecodeFrame(ReadOnlyMemory<byte> encoded, int index, long mostPixels, CancellationToken cancellationToken)
    {
        var size = Limited(ImageFrames.GetSize(encoded.Span, cancellationToken), mostPixels);
        var pixels = GC.AllocateUninitializedArray<byte>(size.RedGreenBlueAlphaByteCount);
        _ = ImageFrames.Decode(encoded, index, pixels, cancellationToken);
        return Convert(size, pixels, cancellationToken);
    }

    /// <summary>Converts a decoded straight-alpha image to the renderer's pixel layout.</summary>
    /// <param name="image">The decoded HyperCodecs image.</param>
    /// <param name="cancellationToken">Cancels copying or conversion.</param>
    /// <returns>Pixels ready for an image view.</returns>
    public static ImagePixels FromDecoded(RedGreenBlueAlphaImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        cancellationToken.ThrowIfCancellationRequested();
        return Convert(image.Size, image.Pixels.ToArray(), cancellationToken);
    }

    /// <summary>Saves the image using the HyperCodecs encoder for the file extension.</summary>
    /// <param name="path">The destination path ending with a supported image extension.</param>
    /// <param name="cancellationToken">Cancels conversion, encoding or writing.</param>
    /// <returns>A task that completes after saving.</returns>
    public ValueTask SaveAsync(string path, CancellationToken cancellationToken)
    {
        var image = RedGreenBlueAlphaImage.CopyFromPremultipliedBlueGreenRedAlpha(new(Width, Height), Bgra.Span, Stride, cancellationToken);
        return ImageFiles.SaveAsync(path, image, cancellationToken);
    }

    /// <summary>Gives back an image's size when it has no more pixels than a limit, before anything is allocated for them.</summary>
    /// <param name="size">The size the image's header gives.</param>
    /// <param name="mostPixels">The most pixels allowed.</param>
    /// <returns>The size.</returns>
    /// <exception cref="InvalidDataException">The image has more pixels than the limit.</exception>
    internal static ImageSize Limited(ImageSize size, long mostPixels) =>
        (long)size.Width * size.Height <= mostPixels
            ? size
            : throw new InvalidDataException($"The image is {size.Width} by {size.Height} pixels, more than the {mostPixels} pixels allowed.");

    /// <summary>Converts an owned image from straight RGBA to premultiplied BGRA in place.</summary>
    /// <param name="size">The image dimensions.</param>
    /// <param name="pixels">The owned image bytes.</param>
    /// <param name="cancellationToken">Cancels pixel conversion.</param>
    /// <returns>The converted image.</returns>
    private static ImagePixels Convert(ImageSize size, byte[] pixels, CancellationToken cancellationToken)
    {
        var stride = size.Width * BytesPerPixel;
        for (var row = 0; row < pixels.Length; row += stride)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ConvertRow(pixels.AsSpan(row, stride));
        }

        return new(size.Width, size.Height, pixels);
    }

    /// <summary>Converts one packed row in place.</summary>
    /// <param name="row">The pixels.</param>
    private static void ConvertRow(Span<byte> row)
    {
        const int blueOffset = 1 + 1;
        const int alphaOffset = blueOffset + 1;
        for (var offset = 0; offset < row.Length; offset += BytesPerPixel)
        {
            var alpha = row[offset + alphaOffset];
            var red = row[offset];
            row[offset] = (byte)PremultipliedColor.DivideBy255(row[offset + blueOffset] * alpha);
            row[offset + 1] = (byte)PremultipliedColor.DivideBy255(row[offset + 1] * alpha);
            row[offset + blueOffset] = (byte)PremultipliedColor.DivideBy255(red * alpha);
        }
    }
}
