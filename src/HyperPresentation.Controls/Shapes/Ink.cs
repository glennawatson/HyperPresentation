// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Shapes;

/// <summary>Writes premultiplied BGRA pixels for the rasterisers, and the coverage of a point by an anti-aliased edge.</summary>
internal static class Ink
{
    /// <summary>The bytes of one pixel.</summary>
    internal const int PixelBytes = 4;

    /// <summary>Half a pixel: the offset of a pixel's centre, and the width of the anti-aliased ramp either side of an edge.</summary>
    internal const double Half = 0.5;

    /// <summary>The largest channel value.</summary>
    private const double ChannelMax = 255;

    /// <summary>The place of green in a BGRA pixel.</summary>
    private const int GreenByte = 1;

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

    /// <summary>The mask of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>Gets how much of a pixel lies inside an edge.</summary>
    /// <param name="inside">How far the pixel's centre is inside the edge; negative outside.</param>
    /// <returns>The coverage, from 0 to 1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static double Coverage(double inside) => Math.Clamp(inside + Half, 0, 1);

    /// <summary>Writes a pixel made of two colours, each over its own share of the pixel.</summary>
    /// <param name="pixel">The pixel's four bytes.</param>
    /// <param name="first">The first colour as 0xAARRGGBB.</param>
    /// <param name="firstShare">The share of the pixel the first colour covers.</param>
    /// <param name="second">The second colour.</param>
    /// <param name="secondShare">The share the second colour covers.</param>
    internal static void Put(Span<byte> pixel, uint first, double firstShare, uint second, double secondShare)
    {
        var a1 = Alpha(first) * firstShare;
        var a2 = Alpha(second) * secondShare;
        pixel[0] = Premultiplied(first, 0, a1, second, a2);
        pixel[GreenByte] = Premultiplied(first, GreenShift, a1, second, a2);
        pixel[RedByte] = Premultiplied(first, RedShift, a1, second, a2);
        pixel[AlphaByte] = (byte)Math.Round(Math.Clamp(a1 + a2, 0, 1) * ChannelMax);
    }

    /// <summary>Writes a pixel of one colour over a share of the pixel.</summary>
    /// <param name="pixel">The pixel's four bytes.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="share">The share of the pixel it covers.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Put(Span<byte> pixel, uint argb, double share) => Put(pixel, argb, share, 0, 0);

    /// <summary>Gets the alpha of a colour from 0 to 1.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns>The alpha.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Alpha(uint argb) => (argb >> AlphaShift) / ChannelMax;

    /// <summary>Gets one premultiplied channel of two colours over their shares.</summary>
    /// <param name="first">The first colour.</param>
    /// <param name="shift">The channel's shift.</param>
    /// <param name="firstAlpha">The first colour's alpha times its share.</param>
    /// <param name="second">The second colour.</param>
    /// <param name="secondAlpha">The second colour's alpha times its share.</param>
    /// <returns>The channel byte.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte Premultiplied(uint first, int shift, double firstAlpha, uint second, double secondAlpha)
    {
        var value = (((first >> shift) & ChannelMask) * firstAlpha) + (((second >> shift) & ChannelMask) * secondAlpha);
        return (byte)Math.Round(Math.Clamp(value, 0, ChannelMax));
    }
}
