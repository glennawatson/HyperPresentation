// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the bundled faces are read and measured as fonts.</summary>
public sealed class FontFaceTests
{
    /// <summary>The size the tests measure at, in pixels per em.</summary>
    private const float Size = 20;

    /// <summary>The position of the high byte of the first table's length in a built font.</summary>
    private const int HeadLengthByte = 20;

    /// <summary>The position of the character map among the tables <see cref="TestFonts.CharacterTables"/> makes.</summary>
    private const int DamagedMapTable = 2;

    /// <summary>The width and height of the canvas glyphs are drawn on.</summary>
    private const int Canvas = 32;

    /// <summary>The glyph whose charstring is damaged.</summary>
    private const int DamagedGlyph = 1;

    /// <summary>Where the middle offset is in <see cref="CharstringIndex"/>.</summary>
    private const int MiddleOffset = 4;

    /// <summary>An offset past the end of the charstrings.</summary>
    private const byte PastTheEnd = 9;

    /// <summary>The start of the CharStrings INDEX of two one-byte charstrings: the count, the offset size and the three offsets.</summary>
    private static readonly byte[] CharstringIndex = [0, 2, 1, 1, 2, 3];

    /// <summary>Verifies that every bundled family and style opens.</summary>
    /// <param name="family">The family.</param>
    /// <param name="bold">Whether bold.</param>
    /// <param name="italic">Whether italic.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFamily.Sans, false, false)]
    [Arguments(TextFamily.Sans, true, true)]
    [Arguments(TextFamily.Serif, false, true)]
    [Arguments(TextFamily.Mono, true, false)]
    public async Task Bundled_Opens(TextFamily family, bool bold, bool italic)
    {
        var face = new BundledFaces().Get(family, bold, italic);

        await Assert.That(face).IsNotNull();
        await Assert.That(face!.Has(new('A'))).IsTrue();
        await Assert.That(face.Ascent(Size)).IsGreaterThan(0);
        await Assert.That(face.Descent(Size)).IsGreaterThan(0);
    }

    /// <summary>Verifies that a longer text measures wider, and that a fixed-pitch face gives every letter the same width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_GrowsWithTheText()
    {
        var sans = new BundledFaces().Get(TextFamily.Sans, false, false)!;
        var mono = new BundledFaces().Get(TextFamily.Mono, false, false)!;

        await Assert.That(sans.Measure("Hello world", Size)).IsGreaterThan(sans.Measure("Hello", Size));
        await Assert.That(sans.Measure("iii", Size)).IsLessThan(sans.Measure("WWW", Size));
        await Assert.That(mono.Measure("iii", Size)).IsEqualTo(mono.Measure("WWW", Size));
    }

    /// <summary>Verifies that bytes that are not a font open as nothing rather than throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NotAFont_IsNull()
    {
        var face = FontFace.Open("not a font file at all"u8.ToArray(), 0);

        await Assert.That(face).IsNull();
        await Assert.That(FontFace.FaceCount("ttcf"u8)).IsEqualTo(1);
    }

    /// <summary>Verifies that a font whose tables point outside the file opens as nothing rather than throwing, and that a null file is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_DamagedFont_IsNull()
    {
        var damaged = TestFonts.Minimal("1 0 0 100 100 2 0 b:31 b:33 b:35 b:64 b:64");
        damaged[HeadLengthByte] = 0x7F;

        await Assert.That(FontFace.Open(damaged, 0)).IsNull();
        await Assert.That(static () => FontFace.Open(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a font made for a test opens, has the character it was given and measures it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_BuiltFont_HasItsCharacter()
    {
        var face = FontFace.Open(TestFonts.WithCharacter('Q'), 0)!;

        await Assert.That(face.Has(new('Q'))).IsTrue();
        await Assert.That(face.Has(new('R'))).IsFalse();
        await Assert.That(face.HasAll("QQ")).IsTrue();
        await Assert.That(face.HasAll("QR")).IsFalse();
    }

    /// <summary>
    /// Verifies that a face whose character map points past its groups opens, then has no characters, and lays text out one empty
    /// glyph per character without the layout tables, the first time and every time after.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_DamagedCharacterMap_LaysTheTextOutPlainly()
    {
        var tables = TestFonts.CharacterTables('Q');
        tables[DamagedMapTable] = SfntTable.From("cmap", "0 1 3 10 [ 12 0 i:0 i:0 i:9 i:81 i:81 i:1 ]");
        var face = FontFace.Open(SfntBuilder.Build(tables), 0)!;
        var first = new List<ShapedGlyph>();
        var again = new List<ShapedGlyph>();

        face.Shape("Q\U0001F600", first);
        face.Shape("QQ", again);

        using (Assert.Multiple())
        {
            await Assert.That(face.Has(new('Q'))).IsFalse();
            await Assert.That(first.Select(static glyph => (glyph.Glyph, glyph.Cluster))).IsEquivalentTo([(0, 0), (0, 1)]);
            await Assert.That(again.Count).IsEqualTo("QQ".Length);
        }
    }

    /// <summary>
    /// Verifies that a CFF glyph whose charstring offsets are damaged, which the face finds only when it reads that glyph, has no
    /// advance and draws nothing rather than throwing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawGlyph_DamagedCharstring_DrawsNothing()
    {
        var face = FontFace.Open(DamagedCharstrings(), 0)!;
        var buffer = new CoverageBuffer();
        buffer.Reset(Canvas, Canvas);

        face.DrawGlyph(DamagedGlyph, Size, new(0, Size), buffer);

        await Assert.That(face.Advance(DamagedGlyph, Size)).IsEqualTo(0);
    }

    /// <summary>
    /// Builds an OpenType font with two one-byte CFF charstrings whose middle INDEX offset points past the end, so the second glyph
    /// starts after it ends. Only the last offset is checked when the face opens.
    /// </summary>
    /// <returns>The font bytes.</returns>
    private static byte[] DamagedCharstrings()
    {
        var cff = CffFontBuilder.Build(CffFontSpec.Simple("endchar", "endchar"));
        var index = cff.AsSpan().IndexOf(CharstringIndex);
        cff[index + MiddleOffset] = PastTheEnd;
        return SfntBuilder.Build(SfntBuilder.Otto, SfntTable.From("head", TestFonts.Head), SfntTable.From("cmap", TestFonts.CharacterMap('A')), new("CFF ", cff));
    }
}
