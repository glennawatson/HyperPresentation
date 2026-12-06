// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the part of a frame that two lists of draws change is found, and which draws reach it.</summary>
public sealed class FrameChangeTests
{
    /// <summary>The frame's width and height.</summary>
    private const int FrameSize = 32;

    /// <summary>An opaque colour.</summary>
    private const uint Opaque = 0xFF102030;

    /// <summary>The side of a fill.</summary>
    private const double Side = 8;

    /// <summary>The opacity of a layer that fades.</summary>
    private const double Half = 0.5;

    /// <summary>The first row and column of a clip inside the frame.</summary>
    private const int ClipStart = 2;

    /// <summary>Where the second fill is, away from the first.</summary>
    private const double Far = 20;

    /// <summary>Verifies that two lists that are the same change nothing, and the box is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TheSameDraws_ChangeNothing()
    {
        PassCommand[] draws = [Clear(), Fill(0)];

        var found = FrameChange.TryFind(draws, draws, FrameSize, FrameSize, out var changed);

        await Assert.That(found).IsTrue();
        await Assert.That(changed).IsEqualTo(default(PixelClip));
    }

    /// <summary>Verifies that draws that differ are found within a box that holds both, and that the start and end of a kept group do not stop the search.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawsThatDiffer_AreHeldInOneBox()
    {
        PassCommand[] before = [Clear(), Fill(0)];
        PassCommand[] after = [Clear(), Fill(Far), Kept(PassCommandKind.BeginKept), Kept(PassCommandKind.EndKept)];

        var found = FrameChange.TryFind(before, after, FrameSize, FrameSize, out var changed);

        await Assert.That(found).IsTrue();
        await Assert.That(changed.Left).IsEqualTo(0);
        await Assert.That(changed.Right).IsEqualTo((int)(Far + Side));
    }

    /// <summary>Verifies that a list that does not start with an opaque clear, fades a layer, changes the clip, or draws a picture that is gone has to be drawn whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SomeDraws_HaveToBeDrawnWhole()
    {
        var gone = new CpuPixelSurface(1, 1);
        gone.Dispose();
        PassCommand[] plain = [Clear(), Fill(0)];

        var notClear = FrameChange.TryFind([Fill(0)], plain, FrameSize, FrameSize, out _);
        var translucent = FrameChange.TryFind([new(PassCommandKind.Clear, default, 0x80102030, null, 0, false, 0)], plain, FrameSize, FrameSize, out _);
        var empty = FrameChange.TryFind([], plain, FrameSize, FrameSize, out _);
        var fades = FrameChange.TryFind(plain, [Clear(), new(PassCommandKind.SetOpacity, default, 0, null, 0, false, Half)], FrameSize, FrameSize, out _);
        var clips = FrameChange.TryFind(plain, [Clear(), new(PassCommandKind.SetClip, new(0, 0, 1, 1), 0, null, 0, false, 0)], FrameSize, FrameSize, out _);
        var goneAsked = FrameChange.TryFind(plain, [Clear(), new(PassCommandKind.Picture, new(0, 0, 1, 1), 0, gone, 0, false, 0)], FrameSize, FrameSize, out _);

        await Assert.That(notClear).IsFalse();
        await Assert.That(translucent).IsFalse();
        await Assert.That(empty).IsFalse();
        await Assert.That(fades).IsFalse();
        await Assert.That(clips).IsFalse();
        await Assert.That(goneAsked).IsFalse();
    }

    /// <summary>Verifies which draws reach a box: a fill inside it does, one beyond it does not, and any draw that is not a fill or a picture does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reaches_OnlyWhereADrawLands()
    {
        var box = new PixelClip(0, 0, (int)Side, (int)Side);

        await Assert.That(FrameChange.Reaches(Fill(0), box, FrameSize, FrameSize)).IsTrue();
        await Assert.That(FrameChange.Reaches(Fill(Far), box, FrameSize, FrameSize)).IsFalse();
        await Assert.That(FrameChange.Reaches(Clear(), box, FrameSize, FrameSize)).IsTrue();
    }

    /// <summary>Verifies that a clip is cut to the box, and left as it was when the whole frame is drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Within_CutsAClipToTheBox()
    {
        var clip = new PixelClip(ClipStart, ClipStart, FrameSize, FrameSize);
        var box = new PixelClip(0, 0, (int)Side, (int)Side);
        var cut = FrameChange.Within(clip, box);

        await Assert.That(FrameChange.Within(clip, null)).IsEqualTo(clip);
        await Assert.That(cut.Left).IsEqualTo(ClipStart);
        await Assert.That(cut.Right).IsEqualTo((int)Side);
    }

    /// <summary>Makes an opaque clear.</summary>
    /// <returns>The draw.</returns>
    private static PassCommand Clear() => new(PassCommandKind.Clear, default, Opaque, null, 0, false, 0);

    /// <summary>Makes a fill of a square.</summary>
    /// <param name="at">Where its top left is, both across and down.</param>
    /// <returns>The draw.</returns>
    private static PassCommand Fill(double at) => new(PassCommandKind.Fill, new(at, at, Side, Side), Opaque, null, 0, false, 0);

    /// <summary>Makes a draw that starts or ends a kept group.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The draw.</returns>
    private static PassCommand Kept(PassCommandKind kind) => new(kind, default, 0, null, 0, false, 0);
}
