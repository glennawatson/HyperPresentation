// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks that a see-through picture drawn stretched is blended over the frame, as it is when drawn at its own size, so a
/// shadow's edge strip stretched along a menu darkens the window instead of punching a hole in it.
/// </summary>
public sealed class CpuBlitTranslucentTests
{
    /// <summary>The bytes of one BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The source picture's height: a strip one pixel wide.</summary>
    private const int SourceHeight = 4;

    /// <summary>The side the strip is stretched to.</summary>
    private const int DrawnSide = 8;

    /// <summary>The alpha of the strip's half-black pixels.</summary>
    private const byte HalfAlpha = 0x80;

    /// <summary>The place of alpha in a BGRA pixel.</summary>
    private const int AlphaByte = 3;

    /// <summary>The grey that half-black over white leaves, give or take rounding.</summary>
    private const int Grey = 127;

    /// <summary>How far from the grey a channel may be for rounding.</summary>
    private const int Tolerance = 1;

    /// <summary>A half-black strip stretched over white leaves opaque grey everywhere.</summary>
    /// <param name="smooth">Whether neighbouring pixels are mixed, or the nearest one is picked.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StretchedTranslucentStripBlendsOverTheFrame(bool smooth)
    {
        var source = new byte[SourceHeight * BytesPerPixel];
        for (var i = AlphaByte; i < source.Length; i += BytesPerPixel)
        {
            source[i] = HalfAlpha;
        }

        var frame = new byte[DrawnSide * DrawnSide * BytesPerPixel];
        Array.Fill(frame, byte.MaxValue);
        CpuBlit.Draw(frame, new(DrawnSide, DrawnSide, DrawnSide * BytesPerPixel), source, new(1, SourceHeight, BytesPerPixel), new(0, 0, DrawnSide, DrawnSide, smooth, false));

        for (var i = 0; i < frame.Length; i += BytesPerPixel)
        {
            await Assert.That((int)frame[i]).IsBetween(Grey - Tolerance, Grey + Tolerance);
            await Assert.That(frame[i + AlphaByte]).IsEqualTo(byte.MaxValue);
        }
    }
}
