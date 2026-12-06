// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that TrueType glyph records, simple and composite, are drawn as outlines.</summary>
public sealed class GlyfOutlineTests
{
    /// <summary>The number of points of the glyph that does not fit the stack buffers.</summary>
    private const int ManyPoints = 1000;

    /// <summary>The commands a contour has besides its lines: one move and one close.</summary>
    private const int MovesAndCloses = 2;

    /// <summary>The glyph records. Each is described where it is used.</summary>
    private static readonly string[] Glyphs =
    [
        string.Empty,
        "1 0 0 100 100 2 0 b:31 b:33 b:35 b:64 b:64",
        "1 0 0 100 100 3 0 b:30 b:32 b:34 b:22 b:64 b:64 b:64",
        "-1 0 0 100 100 35 1 10 20 10 1 b:05 b:07 8192",
        "-1 0 0 100 100 99 1 3 4 16384 8192 163 1 0 0 16384 0 0 16384 2091 1 10 0 8192 0 1 b:00 b:00",
        "-1 0 0 100 100 0 5 b:00 b:00",
        "-1 0 0 100 100",
        "0 0 0 0 0",
        "1 0 0 4 0 3 0 b:3B b:03 b:01 b:01 b:01 b:01",
        "1 0 0 100 100 2 0 b:30 b:32 b:35 b:64 b:64",
        "1 0 0 100 100 2 0 b:31 b:33",
        "1 0 0 100 100 2 0 b:33 b:33 b:33 b:64",
        "1 0 0 0 0 0 0 b:11 b:01",
        "1 0 0 100 100 1 0 b:01 b:01 100 200 -50 -60",
        "1 0 0 100 100 1 0 b:23 b:23 b:05 b:0A",
        "2 0 0 100 100 7 3 0 b:31 b:31 b:31 b:31",
        "3 0 0 100 100 3 1 3 0 b:31 b:31 b:31 b:31",
        "2 0 0 100 100 0 2 0 b:31 b:33 b:35 b:64 b:64",
        "1 0 0 100",
        "5 0 0 100 100",
    ];

    /// <summary>Verifies the outlines the glyph records give.</summary>
    /// <param name="glyph">The glyph number.</param>
    /// <param name="expected">The outline commands separated by bars.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, "")]
    [Arguments(1, "M 0 0|L 100 0|L 100 100|L 0 0|Z")]
    [Arguments(2, "M 0 50|Q 0 0 50 0|Q 100 0 100 50|Q 100 100 50 100|Q 0 100 0 50|Z")]
    [Arguments(3, "M 10 20|L 110 20|L 110 120|L 10 20|Z|M 5 7|L 55 7|L 55 57|L 5 7|Z")]
    [Arguments(4, "M 3 4|L 103 4|L 103 54|L 3 4|Z|M 0 0|L 100 0|L 100 100|L 0 0|Z|M 5 0|L 55 0|L 55 50|L 5 0|Z|M 0 0|L 100 0|L 100 100|L 0 0|Z")]
    [Arguments(5, "")]
    [Arguments(6, "")]
    [Arguments(7, "")]
    [Arguments(8, "M 1 0|L 2 0|L 3 0|L 4 0|L 1 0|Z")]
    [Arguments(9, "M 100 100|Q 0 0 50 0|Q 100 0 100 100|Z")]
    [Arguments(10, "")]
    [Arguments(11, "")]
    [Arguments(12, "")]
    [Arguments(13, "M 100 -50|L 300 -110|L 100 -50|Z")]
    [Arguments(14, "M -5 0|L -15 0|L -5 0|Z")]
    [Arguments(15, "")]
    [Arguments(16, "M 0 0|L 0 0|L 0 0|L 0 0|L 0 0|Z")]
    [Arguments(17, "M 100 0|L 100 100|L 100 0|Z")]
    [Arguments(18, "")]
    [Arguments(19, "")]
    public async Task Decode_DrawsTheGlyph(int glyph, string expected)
    {
        var program = TestFonts.Open(TestFonts.Minimal(Glyphs));

        await Assert.That(TestFonts.Outline(program, glyph)).IsEqualTo(expected);
    }

    /// <summary>Verifies that a glyph with more points than the stack buffers hold is still drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_ManyPoints_UsesPooledBuffers()
    {
        var flags = string.Join(' ', Enumerable.Repeat("b:31", ManyPoints));
        var program = TestFonts.Open(TestFonts.Minimal($"1 0 0 0 0 {ManyPoints - 1} 0 {flags}"));
        var outline = TestFonts.Outline(program, 0).Split('|');

        await Assert.That(outline.Length).IsEqualTo(ManyPoints + MovesAndCloses);
        await Assert.That(outline[0]).IsEqualTo("M 0 0");
    }

    /// <summary>Verifies that a glyph that does not exist draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_MissingGlyph_DrawsNothing()
    {
        var program = TestFonts.Open(TestFonts.Minimal(Glyphs));

        await Assert.That(TestFonts.Outline(program, -1)).IsEqualTo(string.Empty);
        await Assert.That(TestFonts.Outline(program, Glyphs.Length)).IsEqualTo(string.Empty);
    }
}
