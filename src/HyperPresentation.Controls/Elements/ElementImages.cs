// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and draws image views, keeping each picture's backend surface.</summary>
public static class ElementImages
{
    /// <summary>Measures an image view: its picture's size, or nothing.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ImageView view)
    {
        if (!view.VideoSize.IsEmpty)
        {
            return new(view.VideoSize.Width, view.VideoSize.Height);
        }

        return view.Image is { IsComplete: true } image ? new(image.Width, image.Height) : default;
    }

    /// <summary>Gets where a picture is drawn: as large as fits without stretching or growing past its pixels, centred.</summary>
    /// <param name="bounds">The view's box.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The picture's box.</returns>
    public static LayoutRect Fit(in LayoutRect bounds, ImagePixels image)
    {
        ArgumentNullException.ThrowIfNull(image);
        return Fit(bounds, image.Width, image.Height);
    }

    /// <summary>Draws an image view's picture, sending its pixels to the backend first when they are new.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    public static void Draw(IFramePass pass, ControlLook look, ImageView view)
    {
        if (view.Bounds.Width <= 0 || view.Bounds.Height <= 0)
        {
            return;
        }

        var maker = look.Shapes.Surfaces;
        var surface = view.Video?.GetSurface(maker);
        if (surface is null && view.Image is { IsComplete: true } image)
        {
            surface = SurfaceOf(maker, view, image);
        }

        if (surface is null)
        {
            return;
        }

        var place = Fit(view.Bounds, surface.Width, surface.Height);
        pass.DrawSurface(surface, place, place.Width < surface.Width || place.Height < surface.Height);
    }

    /// <summary>Makes a surface on a backend and copies a picture into it.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The surface.</returns>
    public static IRenderSurface Upload(IRenderSurfaceFactory maker, ImagePixels image)
    {
        ArgumentNullException.ThrowIfNull(maker);
        ArgumentNullException.ThrowIfNull(image);
        var surface = maker.Create(image.Width, image.Height);
        _ = surface.Write(image.Bgra, static (target, in pixels) => CopyRows(target, pixels.Span));
        return surface;
    }

    /// <summary>Copies a picture's rows into a surface.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="source">The tightly packed BGRA pixels.</param>
    /// <returns><see langword="true"/> once written.</returns>
    public static bool CopyRows(RenderTarget target, ReadOnlySpan<byte> source)
    {
        var stride = target.Width * sizeof(uint);
        for (var row = 0; row < target.Height; row++)
        {
            source.Slice(row * stride, stride).CopyTo(target.Pixels.Slice(row * target.Stride, stride));
        }

        return true;
    }

    /// <summary>Fits the pixels in the given bounds without enlarging them.</summary>
    /// <param name="bounds">The view's box.</param>
    /// <param name="pixelWidth">The source width.</param>
    /// <param name="pixelHeight">The source height.</param>
    /// <returns>The image's box.</returns>
    private static LayoutRect Fit(in LayoutRect bounds, int pixelWidth, int pixelHeight)
    {
        var scale = Math.Min(1, Math.Min(bounds.Width / pixelWidth, bounds.Height / pixelHeight));
        var width = Math.Round(pixelWidth * scale);
        var height = Math.Round(pixelHeight * scale);
        return new(Math.Round(bounds.X + ((bounds.Width - width) * Ink.Half)), Math.Round(bounds.Y + ((bounds.Height - height) * Ink.Half)), width, height);
    }

    /// <summary>Gets the surface holding a picture, making it when the picture or the backend is new.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="view">The view.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface SurfaceOf(IRenderSurfaceFactory maker, ImageView view, ImagePixels image)
    {
        if (view.Surface is { } kept && ReferenceEquals(view.SurfaceImage, image) && ReferenceEquals(view.SurfaceMaker, maker))
        {
            return kept;
        }

        view.Surface?.Dispose();
        var surface = Upload(maker, image);
        view.Surface = surface;
        view.SurfaceImage = image;
        view.SurfaceMaker = maker;
        return surface;
    }
}
