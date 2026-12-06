// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and draws image views, keeping each picture's backend surface.</summary>
internal static class ElementImages
{
    /// <summary>Measures an image view: its picture's size, or nothing.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ImageView view) => view.Image is { IsComplete: true } image ? new(image.Width, image.Height) : default;

    /// <summary>Gets where a picture is drawn: as large as fits without stretching or growing past its pixels, centred.</summary>
    /// <param name="bounds">The view's box.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The picture's box.</returns>
    internal static LayoutRect Fit(in LayoutRect bounds, ImagePixels image)
    {
        var scale = Math.Min(1, Math.Min(bounds.Width / image.Width, bounds.Height / image.Height));
        var width = Math.Round(image.Width * scale);
        var height = Math.Round(image.Height * scale);
        return new(Math.Round(bounds.X + ((bounds.Width - width) * Ink.Half)), Math.Round(bounds.Y + ((bounds.Height - height) * Ink.Half)), width, height);
    }

    /// <summary>Draws an image view's picture, sending its pixels to the backend first when they are new.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    internal static void Draw(IFramePass pass, ControlLook look, ImageView view)
    {
        if (view.Image is not { IsComplete: true } image || view.Bounds.Width <= 0 || view.Bounds.Height <= 0)
        {
            return;
        }

        var surface = SurfaceOf(look.Shapes.Surfaces, view, image);
        var place = Fit(view.Bounds, image);
        pass.DrawSurface(surface, place, place.Width < image.Width || place.Height < image.Height);
    }

    /// <summary>Makes a surface on a backend and copies a picture into it.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The surface.</returns>
    internal static IRenderSurface Upload(IRenderSurfaceFactory maker, ImagePixels image)
    {
        var surface = maker.Create(image.Width, image.Height);
        _ = surface.Write(image, static (target, in pixels) => Copy(target, pixels));
        return surface;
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

    /// <summary>Copies a picture's rows into a surface.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="image">The picture.</param>
    /// <returns><see langword="true"/> once written.</returns>
    private static bool Copy(RenderTarget target, ImagePixels image)
    {
        var source = image.Bgra.Span;
        var stride = image.Stride;
        for (var row = 0; row < image.Height; row++)
        {
            source.Slice(row * stride, stride).CopyTo(target.Pixels.Slice(row * target.Stride, stride));
        }

        return true;
    }
}
