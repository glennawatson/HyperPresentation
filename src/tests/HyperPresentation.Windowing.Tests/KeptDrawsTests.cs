// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a group of draws that is the same from frame to frame has its pixels kept, put back, and forgotten.</summary>
public sealed class KeptDrawsTests
{
    /// <summary>The width of the frame the groups are drawn into.</summary>
    private const int FrameWidth = 16;

    /// <summary>The height of the frame.</summary>
    private const int FrameHeight = 16;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bytes of one frame row.</summary>
    private const int Stride = FrameWidth * BytesPerPixel;

    /// <summary>The side of the square a group covers.</summary>
    private const int Side = 4;

    /// <summary>The colour the group notes.</summary>
    private const uint Colour = 0xFF336699;

    /// <summary>The value written into the frame where the group drew.</summary>
    private const byte Ink = 0x7A;

    /// <summary>The kind of draw the groups note.</summary>
    private const int FillKind = 1;

    /// <summary>The first row and column the overlapping covers start from.</summary>
    private const int Low = 4;

    /// <summary>One past the last row and column of the largest cover.</summary>
    private const int High = 10;

    /// <summary>A row and column inside the largest cover.</summary>
    private const int Inside = 5;

    /// <summary>The end of a cover that lies inside the largest one.</summary>
    private const int Middle = 8;

    /// <summary>A row or column just before the largest cover starts.</summary>
    private const int Before = 3;

    /// <summary>A row or column just past where the largest cover ends.</summary>
    private const int Past = 11;

    /// <summary>The frames a group is drawn the same way, enough to be kept.</summary>
    private const int SettledFrames = 2;

    /// <summary>The most frames the tests draw a group before giving up on it being kept.</summary>
    private const int MostFrames = 80;

    /// <summary>Verifies that a group drawn the same way twice running is kept, matches the next time, and is put back where it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AGroupDrawnTheSameWayTwice_IsKeptAndPutBack()
    {
        var kept = new KeptDraws();
        var frame = Painted();

        Group(kept, frame, true, 0);
        var afterOne = kept.HasKept;
        Group(kept, frame, true, 0);
        var afterTwo = kept.HasKept;
        kept.Begin();
        kept.Note(FillKind, Rows(0), Colour, 0);
        kept.Cover(Rows(0), true);
        var matches = kept.Matches(FrameWidth, FrameHeight);
        var otherSize = kept.Matches(FrameWidth + 1, FrameHeight);
        var blank = new byte[frame.Length];
        kept.Restore(blank, Stride);

        await Assert.That(afterOne).IsFalse();
        await Assert.That(afterTwo).IsTrue();
        await Assert.That(matches).IsTrue();
        await Assert.That(otherSize).IsFalse();
        await Assert.That(blank[0]).IsEqualTo(Ink);
        await Assert.That(blank[((Side - 1) * Stride) + (Side * BytesPerPixel) - 1]).IsEqualTo(Ink);
        await Assert.That(blank[Side * Stride]).IsEqualTo(0);
    }

    /// <summary>Verifies that pixels put back and then forgotten are kept again after the usual wait, and pixels never put back make the wait longer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForgettingKeptPixels_SetsHowLongTheGroupMustSettle()
    {
        var kept = new KeptDraws();
        var frame = Painted();
        Group(kept, frame, true, 0);
        Group(kept, frame, true, 0);

        kept.Forget();
        var forgotten = kept.HasKept;
        var longer = FramesUntilKept(kept, frame);

        Group(kept, frame, true, 0);
        kept.Begin();
        kept.Restore(new byte[frame.Length], Stride);
        kept.Forget();
        var usual = FramesUntilKept(kept, frame);

        await Assert.That(forgotten).IsFalse();
        await Assert.That(longer).IsGreaterThan(usual);
    }

    /// <summary>Verifies that a group with nothing covered, one with a draw that shows the frame through, and one that was spoiled are not kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AGroupThatDecidesNotAllOfItsPixels_IsNotKept()
    {
        var frame = Painted();
        var empty = new KeptDraws();
        var seeThrough = new KeptDraws();
        var spoiled = new KeptDraws();

        for (var i = 0; i < MostFrames; i++)
        {
            empty.Begin();
            empty.Note(FillKind, Rows(0), Colour, 0);
            empty.Cover(new(Side, Side, Side, Side), true);
            empty.Capture(frame, Stride, FrameHeight);
            Group(seeThrough, frame, false, 0);
            spoiled.Begin();
            spoiled.Note(FillKind, Rows(0), Colour, 0);
            spoiled.Cover(Rows(0), true);
            spoiled.Spoil();
            spoiled.Capture(frame, Stride, FrameHeight);
        }

        await Assert.That(empty.HasKept).IsFalse();
        await Assert.That(seeThrough.HasKept).IsFalse();
        await Assert.That(spoiled.HasKept).IsFalse();
    }

    /// <summary>Verifies that a rectangle inside one already covered adds nothing, and one that sticks out on any side is covered too, so the group is still kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OverlappingCovers_AreAllKept()
    {
        var kept = new KeptDraws();
        var frame = Painted();
        BlitRows[] covers =
        [
            new(Low, Low, High, High),
            new(Inside, Inside, Middle, Middle),
            new(Before, Low, Middle, Middle),
            new(Low, Before, Middle, Middle),
            new(Low, Low, Past, Middle),
            new(Low, Low, Middle, Past),
        ];

        for (var i = 0; i < SettledFrames; i++)
        {
            kept.Begin();
            kept.Note(FillKind, Rows(0), Colour, 0);
            foreach (var cover in covers)
            {
                kept.Cover(cover, true);
            }

            kept.Capture(frame, Stride, FrameHeight);
        }

        await Assert.That(kept.HasKept).IsTrue();
    }

    /// <summary>Makes a frame with the group's pixels painted in its first square.</summary>
    /// <returns>The frame.</returns>
    private static byte[] Painted()
    {
        var frame = new byte[Stride * FrameHeight];
        for (var row = 0; row < Side; row++)
        {
            frame.AsSpan(row * Stride, Side * BytesPerPixel).Fill(Ink);
        }

        return frame;
    }

    /// <summary>Gets where a group's square is.</summary>
    /// <param name="left">The first column.</param>
    /// <returns>The rows.</returns>
    private static BlitRows Rows(int left) => new(left, 0, left + Side, Side);

    /// <summary>Follows and captures one frame of a group.</summary>
    /// <param name="kept">The kept draws.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="opaque">Whether the group's draw replaces every pixel it lands on.</param>
    /// <param name="left">The first column of the group's square.</param>
    private static void Group(KeptDraws kept, byte[] frame, bool opaque, int left)
    {
        kept.Begin();
        kept.Note(FillKind, Rows(left), Colour, 0);
        kept.Cover(Rows(left), opaque);
        kept.Capture(frame, Stride, FrameHeight);
    }

    /// <summary>Counts the frames of the same group it takes to be kept.</summary>
    /// <param name="kept">The kept draws.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The frames.</returns>
    private static int FramesUntilKept(KeptDraws kept, byte[] frame)
    {
        var frames = 0;
        while (!kept.HasKept && frames < MostFrames)
        {
            Group(kept, frame, true, 0);
            frames++;
        }

        return frames;
    }
}
