// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the blit for requests with nothing to draw, and for a smooth stretch of a flat picture, which needs no mixing.</summary>
public sealed class CpuBlitFlatStretchTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The side of the source picture.</summary>
    private const int SourceSide = 8;

    /// <summary>The side of the frame.</summary>
    private const int FrameSide = 40;

    /// <summary>The side the picture is stretched to, wide enough for the four pixel path.</summary>
    private const int StretchedSide = 33;

    /// <summary>The colour of every source pixel.</summary>
    private const byte Ink = 0x6B;

    /// <summary>Verifies that a request with no width or height, or a source with none, draws nothing.</summary>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    /// <param name="sourceSide">The side of the source.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 5, SourceSide)]
    [Arguments(5, 0, SourceSide)]
    [Arguments(5, 5, 0)]
    public async Task ARequestWithNothingToDraw_DrawsNothing(int width, int height, int sourceSide)
    {
        var frame = new byte[FrameSide * FrameSide * BytesPerPixel];
        var source = Flat(SourceSide);

        CpuBlit.Draw(frame, new(FrameSide, FrameSide, FrameSide * BytesPerPixel), source, new(sourceSide, sourceSide, sourceSide * BytesPerPixel), new(0, 0, width, height, true, true));

        await Assert.That(frame.AsSpan().IndexOfAnyExcept((byte)0)).IsEqualTo(-1);
    }

    /// <summary>Verifies that stretching a flat picture smoothly gives the same flat colour everywhere it lands.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AFlatPicture_StretchesToTheSameColour()
    {
        var frame = new byte[FrameSide * FrameSide * BytesPerPixel];
        var source = Flat(SourceSide);

        CpuBlit.Draw(frame, new(FrameSide, FrameSide, FrameSide * BytesPerPixel), source, new(SourceSide, SourceSide, SourceSide * BytesPerPixel), new(0, 0, StretchedSide, StretchedSide, true, true));

        const int lastRow = (StretchedSide - 1) * FrameSide * BytesPerPixel;
        var drawn = frame.AsSpan(lastRow, StretchedSide * BytesPerPixel);
        await Assert.That(drawn.IndexOfAnyExcept(Ink)).IsEqualTo(-1);
        await Assert.That(frame[BytesPerPixel + 1]).IsEqualTo(Ink);
        await Assert.That(frame[StretchedSide * BytesPerPixel]).IsEqualTo(0);
    }

    /// <summary>Makes a picture of one colour.</summary>
    /// <param name="side">The side of the picture.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Flat(int side)
    {
        var pixels = new byte[side * side * BytesPerPixel];
        pixels.AsSpan().Fill(Ink);
        return pixels;
    }
}
