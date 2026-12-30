// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that a glyph is filled once and kept, by the backend's filler when it has one and in managed code when not.</summary>
public sealed class GlyphMasksTests
{
    /// <summary>The glyph the test font draws: a triangle a tenth of an em wide and high, standing on the baseline.</summary>
    private const int Triangle = 1;

    /// <summary>The glyph the test font leaves empty.</summary>
    private const int Empty = 0;

    /// <summary>The size at which the triangle is ten pixels wide and high.</summary>
    private const float TenPixels = 100;

    /// <summary>The side of the triangle at <see cref="TenPixels"/>.</summary>
    private const int Side = 10;

    /// <summary>A size at which the triangle's coverage takes more than half of what is kept.</summary>
    private const float Huge = 15_000;

    /// <summary>A size at which the triangle's coverage is more than is ever kept.</summary>
    private const float TooLarge = 30_000;

    /// <summary>More small outlines than are kept before everything is thrown away.</summary>
    private const int ManyOutlines = 150_000;

    /// <summary>The coverage the counting filler gives.</summary>
    private const byte Level = 200;

    /// <summary>A font whose only drawn glyph is a flat line, which covers nothing.</summary>
    private const string FlatGlyph = "1 0 0 200 0 2 0 b:31 b:33 b:33 b:64 b:64";

    /// <summary>Verifies a glyph asked for twice is filled once, and sits where its outline says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_SameGlyphTwice_FillsOnce()
    {
        var filler = new CountingFiller(true, Level);
        var masks = new GlyphMasks(filler);
        var face = TriangleFace();

        var first = masks.Get(face, Triangle, TenPixels, 0, 0);
        var again = masks.Get(face, Triangle, TenPixels, 0, 0);
        var covered = masks.CoverageOf(first).ToArray();
        GlyphMask expected = new(0, -Side, Side, Side, 0);

        using (Assert.Multiple())
        {
            await Assert.That(filler.Asked).IsEqualTo(1);
            await Assert.That(again).IsEqualTo(first);
            await Assert.That(first).IsEqualTo(expected);
            await Assert.That(covered).Count().IsEqualTo(Side * Side);
            await Assert.That(Array.TrueForAll(covered, static level => level == Level)).IsTrue();
        }
    }

    /// <summary>Verifies a glyph at another quarter pixel is filled again from the outline that was kept, moved by that quarter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_AnotherStep_FillsTheKeptOutlineAgain()
    {
        const float Quarter = 0.25F;
        var filler = new CountingFiller(true, Level);
        var masks = new GlyphMasks(filler);
        var face = TriangleFace();

        var whole = masks.Get(face, Triangle, TenPixels, 0, 0);
        var numbers = filler.LastNumbers;
        var moved = masks.Get(face, Triangle, TenPixels, 1, 1);

        using (Assert.Multiple())
        {
            await Assert.That(filler.Asked).IsEqualTo(1 + 1);
            await Assert.That(filler.LastNumbers).IsEqualTo(numbers);
            await Assert.That(filler.LastShiftX).IsEqualTo(Quarter);
            await Assert.That(moved.Width).IsEqualTo(Side + 1);
            await Assert.That(moved.Height).IsEqualTo(Side + 1);
            await Assert.That(moved.Start).IsEqualTo(whole.Width * whole.Height);
        }
    }

    /// <summary>Verifies a filler that declines, and no filler at all, leave the glyph filled in managed code, the same both ways.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_NoFillerOrOneThatDeclines_FillsInManagedCode()
    {
        var declining = new CountingFiller(false, Level);
        var declined = new GlyphMasks(declining);
        var managed = new GlyphMasks(null);
        var face = TriangleFace();

        var first = declined.CoverageOf(declined.Get(face, Triangle, TenPixels, 0, 0)).ToArray();
        var second = managed.CoverageOf(managed.Get(face, Triangle, TenPixels, 0, 0)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(declining.Asked).IsEqualTo(1);
            await Assert.That(first).IsEquivalentTo(second);

            // The triangle covers the half of its box under the diagonal: some pixels whole, some not at all.
            await Assert.That(first).Contains(byte.MaxValue);
            await Assert.That(first).Contains((byte)0);
        }
    }

    /// <summary>Verifies glyphs with nothing to fill have no ink and ask the filler for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_GlyphWithNothingToFill_HasNoInk()
    {
        var filler = new CountingFiller(true, Level);
        var masks = new GlyphMasks(filler);
        var face = TriangleFace();
        var flat = FontFace.Open(TestFonts.Minimal(string.Empty, FlatGlyph), 0)!;

        var empty = masks.Get(face, Empty, TenPixels, 0, 0);
        var line = masks.Get(flat, Triangle, TenPixels, 0, 0);
        var tooLarge = masks.Get(face, Triangle, TooLarge, 0, 0);

        using (Assert.Multiple())
        {
            await Assert.That(empty).IsEqualTo(default(GlyphMask));
            await Assert.That(line).IsEqualTo(default(GlyphMask));
            await Assert.That(tooLarge).IsEqualTo(default(GlyphMask));
            await Assert.That(filler.Asked).IsEqualTo(0);
            await Assert.That(static () => new GlyphMasks(null).Get(null!, Triangle, TenPixels, 0, 0)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies glyphs are kept while they hold their share of memory, and all thrown away once their coverage holds more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_CoverageOverItsShare_ThrowsEverythingAway()
    {
        var filler = new CountingFiller(true, Level);
        var masks = new GlyphMasks(filler);
        var face = TriangleFace();

        _ = masks.Get(face, Triangle, Huge, 0, 0);
        masks.Trim();
        _ = masks.Get(face, Triangle, Huge, 0, 0);
        var kept = filler.Asked;
        _ = masks.Get(face, Triangle, Huge + 1, 0, 0);
        masks.Trim();
        var again = masks.Get(face, Triangle, Huge, 0, 0);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsEqualTo(1);
            await Assert.That(filler.Asked).IsEqualTo(kept + 1 + 1);
            await Assert.That(again.Start).IsEqualTo(0);
        }
    }

    /// <summary>Verifies everything is thrown away once the kept outlines hold more than their share, though their coverage is small.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_OutlinesOverTheirShare_ThrowsEverythingAway()
    {
        const float Step = 0.00005F;
        var filler = new CountingFiller(true, Level);
        var masks = new GlyphMasks(filler);
        var face = TriangleFace();

        // Each size is another outline. They are all under a pixel, so their coverage stays far below its own share.
        for (var at = 0; at < ManyOutlines; at++)
        {
            _ = masks.Get(face, Triangle, 1 + (at * Step), 0, 0);
        }

        var asked = filler.Asked;
        masks.Trim();
        var again = masks.Get(face, Triangle, 1, 0, 0);

        using (Assert.Multiple())
        {
            await Assert.That(asked).IsEqualTo(ManyOutlines);
            await Assert.That(filler.Asked).IsEqualTo(ManyOutlines + 1);
            await Assert.That(again.Start).IsEqualTo(0);
        }
    }

    /// <summary>Opens the test font whose glyph 1 is a triangle.</summary>
    /// <returns>The face.</returns>
    private static FontFace TriangleFace() => FontFace.Open(TestFonts.WithCharacter('A'), 0)!;
}
