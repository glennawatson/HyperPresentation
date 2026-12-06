// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text;

/// <summary>Converts coverage from the outline rasterizer into premultiplied pixels.</summary>
internal static class CoveragePixels
{
    /// <summary>The shift of alpha in an ARGB color.</summary>
    private const int AlphaShift = 24;

    /// <summary>The shift of red in an ARGB color.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in an ARGB color.</summary>
    private const int GreenShift = 8;

    /// <summary>The largest channel value.</summary>
    private const uint ChannelMax = 255;

    /// <summary>Replaces the destination with the coverage multiplied by the ink's alpha and color.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">The coverage and the straight-alpha color.</param>
    /// <returns>True when the surface holds the pixels.</returns>
    internal static bool Write(RenderTarget target, in CoverageInk ink)
    {
        var row = ArrayPool<byte>.Shared.Rent(target.Width);
        try
        {
            WriteRows(target, ink, row);
            return true;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(row);
        }
    }

    /// <summary>Writes one premultiplied pixel for each coverage byte.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">The coverage and color.</param>
    /// <param name="row">Scratch coverage storage for a row.</param>
    private static void WriteRows(RenderTarget target, in CoverageInk ink, Span<byte> row)
    {
        var alpha = ink.Color >> AlphaShift;
        var red = (ink.Color >> RedShift) & ChannelMax;
        var green = (ink.Color >> GreenShift) & ChannelMax;
        var blue = ink.Color & ChannelMax;
        for (var y = 0; y < target.Height; y++)
        {
            ink.Coverage.ReadRow(y, row);
            var pixels = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(y * target.Stride, target.Width * sizeof(uint)));
            for (var x = 0; x < pixels.Length; x++)
            {
                var covered = (uint)PremultipliedColor.DivideBy255((int)(row[x] * alpha));
                pixels[x] = (covered << AlphaShift) | (Scale(red, covered) << RedShift) | (Scale(green, covered) << GreenShift) | Scale(blue, covered);
            }
        }
    }

    /// <summary>Premultiplies one color channel.</summary>
    /// <param name="channel">The channel value.</param>
    /// <param name="alpha">The covered alpha.</param>
    /// <returns>The premultiplied channel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Scale(uint channel, uint alpha) => (uint)PremultipliedColor.DivideBy255((int)(channel * alpha));
}
