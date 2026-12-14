// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Images;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Copies and scales BGRA pixels into a frame buffer without allocating.</summary>
public static class CpuBlit
{
    /// <summary>Draws a source image over a destination rectangle, scaling it to fit and clipping it to the frame.</summary>
    /// <param name="frame">The frame pixels.</param>
    /// <param name="frameGrid">The frame shape.</param>
    /// <param name="source">The source pixels.</param>
    /// <param name="sourceGrid">The source shape.</param>
    /// <param name="request">Where the source goes.</param>
    public static void Draw(Span<byte> frame, in PixelGrid frameGrid, ReadOnlySpan<byte> source, in PixelGrid sourceGrid, in BlitRequest request)
    {
        // A window of no size, as when it is minimised, has a frame with nothing to draw on.
        if (frameGrid.Width <= 0 || frameGrid.Height <= 0
            || request.Width <= 0 || request.Height <= 0 || sourceGrid.Width <= 0 || sourceGrid.Height <= 0 || request.Clip is { Width: <= 0 } or { Height: <= 0 })
        {
            return;
        }

        // A frame is drawn whole once it starts, so the draw takes no cancellation.
        ImageDrawing.DrawPremultiplied(source, LayoutOf(sourceGrid), frame, LayoutOf(frameGrid), OptionsOf(request, sourceGrid), CancellationToken.None);
    }

    /// <summary>Gets the HyperCodecs layout of a grid.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The layout.</returns>
    public static ImageBufferLayout LayoutOf(in PixelGrid grid) => new(new(grid.Width, grid.Height), grid.Stride);

    /// <summary>Gets the HyperCodecs draw that puts a whole source where a request says.</summary>
    /// <param name="request">Where the source goes.</param>
    /// <param name="sourceGrid">The source shape.</param>
    /// <returns>The draw.</returns>
    public static ImageDrawOptions OptionsOf(in BlitRequest request, in PixelGrid sourceGrid)
    {
        var sampling = request.Smooth ? ImageSampling.Bilinear : ImageSampling.Nearest;

        // An opaque source covers what is under it, so it is copied rather than blended.
        var blend = request.Opaque ? ImageBlendMode.Source : ImageBlendMode.SourceOver;
        ImageRectangle? clip = request.Clip is { } area ? new(area.Left, area.Top, area.Width, area.Height) : null;
        return new(new(0, 0, sourceGrid.Width, sourceGrid.Height), new(request.X, request.Y, request.Width, request.Height), sampling, blend) { Clip = clip };
    }
}
