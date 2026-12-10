// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Fills BGRA pixels with one colour.</summary>
public static class CpuFill
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Fills a span with one colour, stored premultiplied. The colour replaces what was there.</summary>
    /// <param name="span">The pixels to fill.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Fill(Span<byte> span, uint argb) => Paint(span, argb, ImageBlendMode.Source);

    /// <summary>Draws one colour over a span: an opaque colour replaces the pixels and any other colour is blended over them.</summary>
    /// <param name="span">The pixels to draw over.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Over(Span<byte> span, uint argb) => Paint(span, argb, ImageBlendMode.SourceOver);

    /// <summary>Paints one colour across a span of whole pixels, read as a single row.</summary>
    /// <param name="span">The pixels.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="blend">How the colour meets the pixels.</param>
    private static void Paint(Span<byte> span, uint argb, ImageBlendMode blend)
    {
        var width = span.Length / BytesPerPixel;
        if (width == 0)
        {
            return;
        }

        var row = new ImageSize(width, 1);

        // Filling a row cannot be cancelled part way, since a half-filled frame row is never shown.
        ImageFill.Fill(span, new(row, span.Length), ImageRectangle.Cover(row), PremultipliedColor.ToBgraImageColor(argb), blend, CancellationToken.None);
    }
}
