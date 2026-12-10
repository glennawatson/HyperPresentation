// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Windowing.Rendering;

/// <summary>Paints HyperCodecs shapes into the premultiplied BGRA pixels a surface hands out to be written.</summary>
public static class RenderTargetShapes
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Gets the HyperCodecs layout of a target's pixels.</summary>
    /// <param name="target">The target.</param>
    /// <returns>The layout.</returns>
    public static ImageBufferLayout LayoutOf(RenderTarget target) => new(new(target.Width, target.Height), target.Stride);

    /// <summary>Makes every pixel of a target clear, leaving its row padding alone.</summary>
    /// <param name="target">The target.</param>
    public static void Clear(RenderTarget target)
    {
        var pixels = target.Pixels;
        for (var y = 0; y < target.Height; y++)
        {
            pixels.Slice(y * target.Stride, target.Width * BytesPerPixel).Clear();
        }
    }

    /// <summary>Fills a path, in the target's pixels, in one colour over what the target holds.</summary>
    /// <param name="target">The target.</param>
    /// <param name="path">The path.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="rule">Which points the path encloses.</param>
    public static void Fill(RenderTarget target, ImagePath path, uint argb, ImageFillRule rule)
    {
        // A surface is written whole once it starts, so the fill takes no cancellation.
        ImageShapes.Fill(target.Pixels, LayoutOf(target), path, Matrix3x2.Identity, PremultipliedColor.ToBgraImageColor(argb), rule, CancellationToken.None);
    }
}
