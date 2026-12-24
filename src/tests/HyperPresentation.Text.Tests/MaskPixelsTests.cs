// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that a label's surface is its kept glyphs copied in the label's ink, cut to the surface.</summary>
public sealed class MaskPixelsTests
{
    /// <summary>The glyph the test font draws.</summary>
    private const int Triangle = 1;

    /// <summary>The size at which the glyph's coverage is ten pixels wide and high.</summary>
    private const float TenPixels = 100;

    /// <summary>The side of the glyph's coverage.</summary>
    private const int Side = 10;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The side of the surface the tests write.</summary>
    private const int Surface = 16;

    /// <summary>The bytes of one row of the surface.</summary>
    private const int Row = Surface * PixelBytes;

    /// <summary>Opaque orange, a colour whose channels all differ.</summary>
    private const uint Orange = 0xFFFF8000;

    /// <summary>Half-clear blue.</summary>
    private const uint HalfBlue = 0x800000FF;

    /// <summary>Half coverage.</summary>
    private const byte HalfLevel = 128;

    /// <summary>Verifies a glyph covered whole takes the ink premultiplied, and that the rest of the surface is cleared of what it held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_OneGlyph_InksItsPixelsAndClearsTheRest()
    {
        const int Extra = 8;
        const int At = 3;
        const byte Stale = 0x5A;
        const int Wide = Row + Extra;
        var (masks, mask) = Filled(byte.MaxValue);
        var pixels = new byte[Wide * Surface];
        Array.Fill(pixels, Stale);

        var written = MaskPixels.Write(new(pixels, Surface, Surface, Wide), new([new(At, At, mask)], masks, HalfBlue));

        using (Assert.Multiple())
        {
            await Assert.That(written).IsTrue();
            await Assert.That(PixelAt(pixels, Wide, At, At)).IsEqualTo(0x80000080U);
            await Assert.That(PixelAt(pixels, Wide, At + Side - 1, At + Side - 1)).IsEqualTo(0x80000080U);
            await Assert.That(PixelAt(pixels, Wide, At - 1, At)).IsEqualTo(0U);
            await Assert.That(PixelAt(pixels, Wide, At + Side, At)).IsEqualTo(0U);

            // The bytes past each row's pixels are not the surface's to write.
            await Assert.That(pixels[Surface * PixelBytes]).IsEqualTo(Stale);
        }
    }

    /// <summary>Verifies a glyph that hangs over any edge of the surface is cut to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_GlyphsOverTheEdges_AreCutToTheSurface()
    {
        const int Before = -4;
        const int After = Surface - 2;
        var (masks, mask) = Filled(byte.MaxValue);
        var pixels = new byte[Row * Surface];

        _ = MaskPixels.Write(new(pixels, Surface, Surface, Row), new([new(Before, Before, mask), new(After, After, mask)], masks, Orange));

        using (Assert.Multiple())
        {
            await Assert.That(PixelAt(pixels, Row, 0, 0)).IsEqualTo(Orange);
            await Assert.That(PixelAt(pixels, Row, Before + Side - 1, Before + Side - 1)).IsEqualTo(Orange);
            await Assert.That(PixelAt(pixels, Row, Before + Side, 0)).IsEqualTo(0U);
            await Assert.That(PixelAt(pixels, Row, Surface - 1, Surface - 1)).IsEqualTo(Orange);
            await Assert.That(PixelAt(pixels, Row, After - 1, After)).IsEqualTo(0U);
        }
    }

    /// <summary>Verifies where two glyphs meet the later goes over the earlier, and a pixel a glyph does not cover is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_TwoGlyphsOnOnePlace_PutsTheLaterOver()
    {
        var (masks, mask) = Filled(HalfLevel);
        var (none, clear) = Filled(0);
        var twice = new byte[Row * Surface];
        var missed = new byte[Row * Surface];
        var ink = MaskPixels.InkAt(Orange, HalfLevel);

        _ = MaskPixels.Write(new(twice, Surface, Surface, Row), new([new(0, 0, mask), new(0, 0, mask)], masks, Orange));
        _ = MaskPixels.Write(new(missed, Surface, Surface, Row), new([new(0, 0, clear)], none, Orange));

        using (Assert.Multiple())
        {
            await Assert.That(PixelAt(twice, Row, 1, 1)).IsEqualTo(MaskPixels.Over(ink, ink));
            await Assert.That(Array.TrueForAll(missed, static value => value == 0)).IsTrue();
        }
    }

    /// <summary>Verifies the ink at a coverage and one pixel over another are premultiplied arithmetic, rounded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InkAtAndOver_ArePremultiplied()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MaskPixels.InkAt(Orange, byte.MaxValue)).IsEqualTo(Orange);
            await Assert.That(MaskPixels.InkAt(Orange, 0)).IsEqualTo(0U);
            await Assert.That(MaskPixels.InkAt(Orange, HalfLevel)).IsEqualTo(0x80804000U);
            await Assert.That(MaskPixels.Over(Orange, 0xFF123456U)).IsEqualTo(Orange);
            await Assert.That(MaskPixels.Over(0U, 0xFF123456U)).IsEqualTo(0xFF123456U);
            await Assert.That(MaskPixels.Over(0x80800000U, 0xFF0000FFU)).IsEqualTo(0xFF80007FU);
        }
    }

    /// <summary>Verifies glyphs put anywhere, on or off a surface of any size, only ever write inside it and only where they sit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Write_GlyphsAnywhere_OnlyInkWhereTheySit()
    {
        const int Far = 40;
        var (masks, mask) = Filled(byte.MaxValue);
        var cases = new CaseCount();
        var sides = Gen.Int[1, Far];
        var places = Gen.Int[-Far, Far];
        Gen.Select(sides, sides, places, places).Sample(
            (width, height, x, y) =>
            {
                _ = cases.Add();
                var stride = width * PixelBytes;
                var pixels = new byte[stride * height];
                _ = MaskPixels.Write(new(pixels, width, height, stride), new([new(x, y, mask)], masks, Orange));
                for (var row = 0; row < height; row++)
                {
                    for (var column = 0; column < width; column++)
                    {
                        var inside = column >= x && column < x + Side && row >= y && row < y + Side;
                        if (PixelAt(pixels, stride, column, row) != (inside ? Orange : 0U))
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Keeps the test font's glyph with every pixel covered the same amount.</summary>
    /// <param name="level">The coverage.</param>
    /// <returns>The store and the glyph.</returns>
    private static (GlyphMasks Masks, GlyphMask Mask) Filled(byte level)
    {
        var masks = new GlyphMasks(new CountingFiller(true, level));
        return (masks, masks.Get(FontFace.Open(TestFonts.WithCharacter('A'), 0)!, Triangle, TenPixels, 0, 0));
    }

    /// <summary>Reads one pixel.</summary>
    /// <param name="pixels">The surface's bytes.</param>
    /// <param name="stride">The bytes of a row.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The pixel.</returns>
    private static uint PixelAt(byte[] pixels, int stride, int x, int y) => MemoryMarshal.Read<uint>(pixels.AsSpan((y * stride) + (x * PixelBytes), PixelBytes));
}
