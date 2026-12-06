// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that outline edges are summed into pixel coverage, and that curves drawn by a CFF font reach the buffer.</summary>
public sealed class CoverageBufferTests
{
    /// <summary>The side of the buffer.</summary>
    private const int Side = 8;

    /// <summary>The smaller side a buffer is reused at.</summary>
    private const int SmallSide = 2;

    /// <summary>The x of the left edge of the square.</summary>
    private const float Left = 2F;

    /// <summary>The x of the right edge of the square.</summary>
    private const float Right = 6F;

    /// <summary>The y of the top edge, above the buffer.</summary>
    private const float Above = -4F;

    /// <summary>The y of the bottom edge.</summary>
    private const float Below = 6F;

    /// <summary>A column inside the square.</summary>
    private const int Inside = 3;

    /// <summary>The fully covered value of a pixel.</summary>
    private const byte Covered = 255;

    /// <summary>The size a glyph is drawn at.</summary>
    private const float GlyphSize = 8F;

    /// <summary>Verifies that a square is covered fully inside and not at all outside, and that an edge above the buffer is cut off at the top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Line_FillsAClosedShape()
    {
        var buffer = new CoverageBuffer();
        buffer.Reset(Side, Side);
        buffer.Line(Left, Above, Right, Above);
        buffer.Line(Right, Above, Right, Below);
        buffer.Line(Right, Below, Left, Below);
        buffer.Line(Left, Below, Left, Above);
        var row = new byte[Side];

        buffer.ReadRow(0, row);

        await Assert.That(row[0]).IsEqualTo((byte)0);
        await Assert.That(row[Inside]).IsEqualTo(Covered);
        await Assert.That(row[Side - 1]).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that a buffer that is reused at a smaller size starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reset_ToASmallerSize_ClearsTheCells()
    {
        var buffer = new CoverageBuffer();
        buffer.Reset(Side, Side);
        buffer.Line(0, 0, 0, Side);
        buffer.Line(Side, Side, Side, 0);
        buffer.Reset(SmallSide, SmallSide);
        var row = new byte[SmallSide];

        buffer.ReadRow(0, row);

        await Assert.That(row.Sum(static value => value)).IsEqualTo(0);
        await Assert.That(buffer.Width).IsEqualTo(SmallSide);
    }

    /// <summary>Verifies that a font whose glyph is a cubic curve draws coverage for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_CubicCurve_CoversPixels()
    {
        var face = FontFace.Open(TestFonts.CurvedCff(), 0)!;
        var buffer = new CoverageBuffer();
        buffer.Reset(Side, Side);

        face.Draw("A", GlyphSize, new(0, Side), buffer);
        var row = new byte[Side];
        var total = 0;
        for (var y = 0; y < Side; y++)
        {
            buffer.ReadRow(y, row);
            total += row.Sum(static value => value);
        }

        await Assert.That(total).IsGreaterThan(0);
    }
}
