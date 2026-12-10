// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Images;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Controls.Tests;

/// <summary>A CPU backend of a fixed size whose pixels the tests read back, with a shape cache made for it.</summary>
internal sealed class CpuFrame : IDisposable
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of red in a BGRA pixel.</summary>
    private const int RedByte = 2;

    /// <summary>The place of alpha in a BGRA pixel.</summary>
    private const int AlphaByte = 3;

    /// <summary>The shift of alpha in an ARGB colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The shift of red in an ARGB colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in an ARGB colour.</summary>
    private const int GreenShift = 8;

    /// <summary>Initializes a new instance of the <see cref="CpuFrame"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal CpuFrame(int width, int height)
    {
        Backend = new(static (_, _, _) => { });
        Backend.Resize(new(width, height));
        Shapes = new(Backend.Surfaces);
    }

    /// <summary>Gets the backend.</summary>
    internal CpuRenderBackend Backend { get; }

    /// <summary>Gets the shape cache of the backend.</summary>
    internal ShapeCache Shapes { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Shapes.Dispose();
        Backend.Dispose();
    }

    /// <summary>Saves the last frame beside the test binaries.</summary>
    /// <param name="file">The image file name.</param>
    /// <param name="cancellationToken">Cancels conversion, encoding or writing.</param>
    /// <returns>A task that completes when the image is saved.</returns>
    internal ValueTask SaveAsync(string file, CancellationToken cancellationToken)
    {
        var size = Backend.Size;
        var image = RedGreenBlueAlphaImage.CopyFromPremultipliedBlueGreenRedAlpha(new(size.Width, size.Height), Backend.FramePixels, Backend.Stride, cancellationToken);
        return ImageFiles.SaveAsync(Path.Combine(AppContext.BaseDirectory, file), image, cancellationToken);
    }

    /// <summary>Reads a pixel of the last frame.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The pixel as 0xAARRGGBB.</returns>
    internal uint Pixel(int x, int y)
    {
        var at = (y * Backend.Stride) + (x * PixelBytes);
        var pixels = Backend.FramePixels;
        return ((uint)pixels[at + AlphaByte] << AlphaShift) | ((uint)pixels[at + RedByte] << RedShift) | ((uint)pixels[at + 1] << GreenShift) | pixels[at];
    }
}
