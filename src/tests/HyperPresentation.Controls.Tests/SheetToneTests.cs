// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the sheet tone: identity, equality, and that every vector path tones a pixel as the scalar one does.</summary>
public sealed class SheetToneTests
{
    /// <summary>A dark paper, as 0xRRGGBB.</summary>
    private const uint NightPaper = 0x202830;

    /// <summary>A light ink, as 0xRRGGBB.</summary>
    private const uint NightInk = 0xE0D8C0;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most pixels in a test row; enough for the wide, narrow and scalar paths.</summary>
    private const int MostPixels = 40;

    /// <summary>The offset of the pixel pattern.</summary>
    private const int Seed = 7;

    /// <summary>The step of the pixel pattern, which is odd so every channel value turns up.</summary>
    private const int Step = 37;

    /// <summary>The white pixels a mixed row starts with: one wide block and one narrow block.</summary>
    private const int LeadingWhite = 12;

    /// <summary>The channel value of full opacity and of white.</summary>
    private const byte Full = 255;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaByte = 3;

    /// <summary>The padding bytes after each row of a strided target.</summary>
    private const int Padding = 8;

    /// <summary>The width of the strided target, in pixels.</summary>
    private const int TargetWidth = 5;

    /// <summary>The height of the strided target, in pixels.</summary>
    private const int TargetHeight = 3;

    /// <summary>The paper colour the tones in the equality tests differ by.</summary>
    private const uint OtherPaper = 0x303030;

    /// <summary>The bits above the colour that a tone ignores.</summary>
    private const uint AlphaBits = 0xAB000000;

    /// <summary>Verifies that the tone that leaves sheets alone has id 0, changes nothing, and equals another identity tone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task None_IsIdentityAndLeavesPixelsAlone()
    {
        var pixels = MixedPixels(MostPixels);
        var before = pixels.ToArray();
        SheetTone.None.Apply(pixels);
        var strided = Strided(SheetTone.None, out var untouched);

        await Assert.That(SheetTone.None.IsIdentity).IsTrue();
        await Assert.That(SheetTone.None.Id).IsEqualTo(0);
        await Assert.That(pixels.AsSpan().SequenceEqual(before)).IsTrue();
        await Assert.That(untouched).IsTrue();
        await Assert.That(strided.Length).IsGreaterThan(0);
        await Assert.That(new SheetTone(0xFFFFFFFF, AlphaBits)).IsEqualTo(SheetTone.None);
    }

    /// <summary>Verifies that tones are equal by paper and ink, hash to their id, and a real tone has a non-zero id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tones_AreEqualByPaperAndInk()
    {
        var night = new SheetTone(NightPaper, NightInk);
        var same = new SheetTone(NightPaper | AlphaBits, NightInk);
        var other = new SheetTone(OtherPaper, NightInk);

        await Assert.That(night.IsIdentity).IsFalse();
        await Assert.That(night.Id).IsNotEqualTo(0);
        await Assert.That(night.Equals(same)).IsTrue();
        await Assert.That(night.GetHashCode()).IsEqualTo(night.Id);
        await Assert.That(night.Equals(other)).IsFalse();
        await Assert.That(night.Equals(Nothing())).IsFalse();
        await Assert.That(night.Paper).IsEqualTo(NightPaper);
        await Assert.That(night.Ink).IsEqualTo(NightInk);
    }

    /// <summary>Verifies that blank paper becomes the paper colour and black becomes the ink colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Apply_MapsWhiteToPaperAndBlackToInk()
    {
        var tone = new SheetTone(NightPaper, NightInk);
        byte[] pixels = [Full, Full, Full, Full, 0, 0, 0, Full];

        tone.Apply(pixels);

        await Assert.That(pixels[0]).IsEqualTo((byte)(NightPaper & Full));
        await Assert.That(pixels[1]).IsEqualTo((byte)((NightPaper >> 8) & Full));
        await Assert.That(pixels[2]).IsEqualTo((byte)((NightPaper >> 16) & Full));
        await Assert.That(pixels[AlphaByte]).IsEqualTo(Full);
        await Assert.That(pixels[PixelBytes]).IsEqualTo((byte)(NightInk & Full));
        await Assert.That(pixels[PixelBytes + AlphaByte]).IsEqualTo(Full);
    }

    /// <summary>Verifies that a pixel gets the same result whether the wide, narrow or scalar path tones it, for every row length.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Apply_TonesAPixelTheSameOnEveryPath()
    {
        var tone = new SheetTone(NightPaper, NightInk);
        var mismatches = 0;
        foreach (var source in Rows())
        {
            // A single pixel is too short for any vector, so it is the scalar reference.
            var expected = new byte[source.Length];
            for (var at = 0; at < source.Length; at += PixelBytes)
            {
                var one = source.AsSpan(at, PixelBytes).ToArray();
                tone.Apply(one);
                one.CopyTo(expected, at);
            }

            for (var count = 1; count <= MostPixels; count++)
            {
                var bulk = source.AsSpan(0, count * PixelBytes).ToArray();
                tone.Apply(bulk);
                if (!bulk.AsSpan().SequenceEqual(expected.AsSpan(0, count * PixelBytes)))
                {
                    mismatches++;
                }
            }
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>Verifies that applying a tone to a target with row padding tones the pixels and leaves the padding.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Apply_ToATarget_SkipsRowPadding()
    {
        var tone = new SheetTone(NightPaper, NightInk);

        var toned = Strided(tone, out var paddingKept);

        await Assert.That(paddingKept).IsTrue();
        await Assert.That(toned[0]).IsEqualTo((byte)(NightPaper & Full));
    }

    /// <summary>Makes rows of opaque pixels: all white, random, and white then random.</summary>
    /// <returns>The rows.</returns>
    private static byte[][] Rows()
    {
        var white = new byte[MostPixels * PixelBytes];
        Array.Fill(white, Full);
        var mixed = MixedPixels(MostPixels);
        var leading = mixed.ToArray();
        Array.Fill(leading, Full, 0, LeadingWhite * PixelBytes);
        return [white, mixed, leading];
    }

    /// <summary>Makes random opaque pixels.</summary>
    /// <param name="count">The pixels.</param>
    /// <returns>The BGRA bytes.</returns>
    private static byte[] MixedPixels(int count)
    {
        var pixels = new byte[count * PixelBytes];
        for (var at = 0; at < pixels.Length; at++)
        {
            pixels[at] = (at & AlphaByte) == AlphaByte ? Full : (byte)((at * Step) + Seed);
        }

        return pixels;
    }

    /// <summary>Gives no tone.</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    private static SheetTone? Nothing() => null;

    /// <summary>Tones a white target whose rows are padded, and checks the padding stayed as it was.</summary>
    /// <param name="tone">The tone.</param>
    /// <param name="paddingKept">Whether every padding byte kept its value, and for the identity tone every pixel too.</param>
    /// <returns>The pixel bytes after toning.</returns>
    private static byte[] Strided(SheetTone tone, out bool paddingKept)
    {
        const byte Marker = 0x5A;
        const int stride = (TargetWidth * PixelBytes) + Padding;
        var pixels = new byte[stride * TargetHeight];
        Array.Fill(pixels, Marker);
        for (var row = 0; row < TargetHeight; row++)
        {
            Array.Fill(pixels, Full, row * stride, TargetWidth * PixelBytes);
        }

        tone.Apply(new RenderTarget(pixels, TargetWidth, TargetHeight, stride));

        paddingKept = true;
        for (var row = 0; row < TargetHeight; row++)
        {
            for (var at = TargetWidth * PixelBytes; at < stride; at++)
            {
                paddingKept &= pixels[(row * stride) + at] == Marker;
            }
        }

        return pixels;
    }
}
