// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that TrueType and OpenType fonts are read: tables, metrics, character maps and outlines.</summary>
public sealed class TrueTypeProgramTests
{
    /// <summary>A triangle glyph.</summary>
    private const string Triangle = "1 0 0 100 100 2 0 b:31 b:33 b:35 b:64 b:64";

    /// <summary>The outline of the triangle glyph.</summary>
    private const string TriangleOutline = "M 0 0|L 100 0|L 100 100|L 0 0|Z";

    /// <summary>A maxp table with one glyph.</summary>
    private const string OneGlyph = "i:65536 1";

    /// <summary>A maxp table with two glyphs.</summary>
    private const string TwoGlyphs = "i:65536 2";

    /// <summary>A CFF charstring that ends the glyph.</summary>
    private const string End = "endchar";

    /// <summary>A format 4 cmap subtable that maps the letters A to C to glyphs 1 to 3.</summary>
    private const string Segments = "4 0 0 4 0 0 0 67 65535 0 65 65535 -64 1 0 0";

    /// <summary>A format 12 cmap subtable that maps U+1F600 to glyph 4.</summary>
    private const string Groups = "12 0 i:0 i:0 i:1 i:128512 i:128512 i:4";

    /// <summary>The cmap table with both subtables.</summary>
    private const string Cmap = $"0 2 3 1 [ {Segments} ] 3 10 [ {Groups} ]";

    /// <summary>The OS/2 table with a typographic ascender of 750 and descender of -250.</summary>
    private const string Os2 = $"hex:{Os2Padding} 750 -250";

    /// <summary>The 68 zero bytes, as hexadecimal, that come before the typographic ascender of an OS/2 table.</summary>
    private const string Os2Padding = "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000";

    /// <summary>A head table that says loca holds 32 bit offsets.</summary>
    private const string LongHead = "1 0 i:0 i:0 i:1594834165 0 1000 i:0 i:0 i:0 i:0 -50 -200 1000 800 0 8 2 1 0";

    /// <summary>A head table whose units per em is below the legal range.</summary>
    private const string TinyHead = "1 0 i:0 i:0 i:1594834165 0 8 i:0 i:0 i:0 i:0 -50 -200 1000 800 0 8 2 0 0";

    /// <summary>A head table whose units per em is above the legal range.</summary>
    private const string HugeHead = "1 0 i:0 i:0 i:1594834165 0 20000 i:0 i:0 i:0 i:0 -50 -200 1000 800 0 8 2 0 0";

    /// <summary>The units per em of the test fonts.</summary>
    private const float Em = 1000F;

    /// <summary>The ascent of the test fonts.</summary>
    private const float Ascent = 800F;

    /// <summary>The descent of the test fonts.</summary>
    private const float Descent = -200F;

    /// <summary>The advance of the CFF test glyph.</summary>
    private const int CffAdvance = 300;

    /// <summary>The number of glyphs of the full test font.</summary>
    private const int FullGlyphCount = 6;

    /// <summary>The number of glyphs in the three glyph test fonts.</summary>
    private const int ThreeGlyphCount = 3;

    /// <summary>The number of glyphs in a two glyph font.</summary>
    private const int TwoGlyphCount = 2;

    /// <summary>The position of the high byte of the first table's length in a built font.</summary>
    private const int HeadLengthByte = 20;

    /// <summary>The glyph records of the full test font.</summary>
    private static readonly string[] Glyphs = [string.Empty, Triangle, Triangle, Triangle, Triangle, Triangle];

    /// <summary>Verifies the metrics and counts a font gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Metrics_AreRead()
    {
        var program = TestFonts.Open(FullFont());

        await Assert.That(program.UnitsPerEm).IsEqualTo(Em);
        await Assert.That(program.GlyphCount).IsEqualTo(FullGlyphCount);
        await Assert.That(program.Ascent).IsEqualTo(Ascent);
        await Assert.That(program.Descent).IsEqualTo(Descent);
        await Assert.That(program.HasCffOutlines).IsFalse();
    }

    /// <summary>Verifies the glyph a character maps to, and that a character with no glyph maps to the missing glyph.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="expected">The glyph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(65, 1)]
    [Arguments(66, 2)]
    [Arguments(67, 3)]
    [Arguments(68, 0)]
    [Arguments(128_512, 4)]
    [Arguments(128_513, 0)]
    public async Task GetGlyphByUnicode_UsesTheCmap(int codePoint, int expected) =>
        await Assert.That(TestFonts.Open(FullFont()).GetGlyphByUnicode(codePoint)).IsEqualTo(expected);

    /// <summary>Verifies the advance of each glyph, which repeats the last long metric for the glyphs after it.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <param name="expected">The advance.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 500F)]
    [Arguments(1, 600F)]
    [Arguments(2, 700F)]
    [Arguments(5, 700F)]
    [Arguments(6, 0F)]
    [Arguments(-1, 0F)]
    public async Task GetAdvanceWidth_UsesTheMetrics(int glyph, float expected) =>
        await Assert.That(TestFonts.Open(FullFont()).GetAdvanceWidth(glyph)).IsEqualTo(expected);

    /// <summary>Verifies that a glyph is drawn from glyf, and that a table can be read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecodeGlyph_AndTable_ReadTheFont()
    {
        var program = TestFonts.Open(FullFont());

        await Assert.That(TestFonts.Outline(program, 1)).IsEqualTo(TriangleOutline);
        await Assert.That(program.Table(SfntDirectory.Head).Length).IsGreaterThan(0);
        await Assert.That(program.Table(SfntDirectory.Post).Length).IsEqualTo(0);
    }

    /// <summary>Verifies the fallbacks for the ascent and descent: hhea, then OS/2, then the bounding box.</summary>
    /// <param name="withHhea">Whether the font has an hhea table.</param>
    /// <param name="withOs2">Whether the font has an OS/2 table.</param>
    /// <param name="ascent">The expected ascent.</param>
    /// <param name="descent">The expected descent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false, 800F, -200F)]
    [Arguments(false, true, 750F, -250F)]
    [Arguments(false, false, 800F, -200F)]
    public async Task Ascent_FallsBack(bool withHhea, bool withOs2, float ascent, float descent)
    {
        var tables = Body(TestFonts.Head, OneGlyph, Triangle);
        if (withHhea)
        {
            tables.Add(SfntTable.From("hhea", TestFonts.Hhea));
        }

        if (withOs2)
        {
            tables.Add(SfntTable.From("OS/2", Os2));
        }

        var program = TestFonts.Open(SfntBuilder.Build([.. tables]));

        await Assert.That(program.Ascent).IsEqualTo(ascent);
        await Assert.That(program.Descent).IsEqualTo(descent);
    }

    /// <summary>Verifies that a font with no horizontal metrics gives no advances.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAdvanceWidth_WithoutMetrics_IsZero() =>
        await Assert.That(TestFonts.Open(TestFonts.Minimal(Triangle)).GetAdvanceWidth(0)).IsEqualTo(0F);

    /// <summary>Verifies that units per em outside the legal range fall back to 1000.</summary>
    /// <param name="head">The head table text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TinyHead)]
    [Arguments(HugeHead)]
    public async Task UnitsPerEm_OutOfRange_FallsBack(string head) =>
        await Assert.That(TestFonts.Open(SfntBuilder.Build([.. Body(head, OneGlyph, Triangle)])).UnitsPerEm).IsEqualTo(Em);

    /// <summary>Verifies that the glyph count comes from loca when maxp is missing, and that long loca offsets are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlyphCount_WithoutMaxp_UsesLoca()
    {
        var tables = new List<SfntTable>([SfntTable.From("head", LongHead)]);
        tables.AddRange(SfntBuilder.Glyphs(true, string.Empty, Triangle, Triangle));
        var program = TestFonts.Open(SfntBuilder.Build([.. tables]));

        await Assert.That(program.GlyphCount).IsEqualTo(ThreeGlyphCount);
        await Assert.That(TestFonts.Outline(program, 1)).IsEqualTo(TriangleOutline);
    }

    /// <summary>Verifies that a font with no glyph tables has no glyphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlyphCount_WithoutOutlines_IsZero()
    {
        var program = TestFonts.Open(SfntBuilder.Build(SfntTable.From("head", TestFonts.Head)));

        await Assert.That(program.GlyphCount).IsEqualTo(0);
        await Assert.That(TestFonts.Outline(program, 0)).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that an OpenType font with CFF outlines draws and measures its glyphs from the CFF table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cff_DrawsAndMeasuresGlyphs()
    {
        var cff = CffFontBuilder.Build(CffFontSpec.Simple(CffAdvance, 0, End, "5 5 rmoveto 10 10 rlineto endchar"));
        var program = TestFonts.Open(SfntBuilder.Build(SfntBuilder.Otto, SfntTable.From("head", TestFonts.Head), new("CFF ", cff)));

        await Assert.That(program.HasCffOutlines).IsTrue();
        await Assert.That(program.GlyphCount).IsEqualTo(TwoGlyphCount);
        await Assert.That(TestFonts.Outline(program, 1)).IsEqualTo("M 5 5|L 15 15|Z");
        await Assert.That(program.GetAdvanceWidth(0)).IsEqualTo(CffAdvance);
    }

    /// <summary>Verifies that the CFF glyph count is capped by maxp.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cff_WithMaxp_CapsTheGlyphCount()
    {
        var cff = CffFontBuilder.Build(CffFontSpec.Simple(End, End, End));
        var program = TestFonts.Open(SfntBuilder.Build(SfntBuilder.Otto, SfntTable.From("maxp", TwoGlyphs), new("CFF ", cff)));

        await Assert.That(program.GlyphCount).IsEqualTo(TwoGlyphCount);
    }

    /// <summary>Verifies that glyf outlines win over a CFF table, and that an unreadable CFF table is ignored.</summary>
    /// <param name="valid">Whether the CFF table is a readable font.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Cff_Ignored_WhenGlyfOrUnreadable(bool valid)
    {
        var tables = Body(TestFonts.Head, OneGlyph, Triangle);
        tables.Add(new("CFF ", valid ? CffFontBuilder.Build(CffFontSpec.Simple(End)) : HexBytes.Parse("010004")));
        var program = TestFonts.Open(SfntBuilder.Build([.. tables]));

        await Assert.That(program.HasCffOutlines).IsFalse();
        await Assert.That(TestFonts.Outline(program, 0)).IsEqualTo(TriangleOutline);
    }

    /// <summary>Verifies that a face of a font collection is opened, and that a face that is not there is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Collection_OpensEachFace()
    {
        SfntTable[] first = [.. Body(TestFonts.Head, OneGlyph, Triangle)];
        SfntTable[] second = [.. Body(TestFonts.Head, TwoGlyphs, Triangle, Triangle)];
        var data = SfntBuilder.Collection(first, second);

        await Assert.That(SfntDirectory.FaceCount(data)).IsEqualTo(TwoGlyphCount);
        await Assert.That(TrueTypeProgram.TryParse(data, 0, out var one)).IsTrue();
        await Assert.That(TrueTypeProgram.TryParse(data, 1, out var two)).IsTrue();
        await Assert.That(TrueTypeProgram.TryParse(data, TwoGlyphCount, out _)).IsFalse();
        await Assert.That(one!.GlyphCount).IsEqualTo(1);
        await Assert.That(two!.GlyphCount).IsEqualTo(TwoGlyphCount);
    }

    /// <summary>Verifies that data that is not a font, or that points outside itself, is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryParse_BadData_IsRefused()
    {
        var badTable = TestFonts.Minimal(Triangle);
        badTable[HeadLengthByte] = 0x7F;

        await Assert.That(TrueTypeProgram.TryParse("not a font at all"u8.ToArray(), out _)).IsFalse();
        await Assert.That(TrueTypeProgram.TryParse(TestFonts.Minimal(Triangle), 1, out _)).IsFalse();
        await Assert.That(() => TrueTypeProgram.TryParse(badTable, out _)).Throws<FontFormatException>();
    }

    /// <summary>Builds the head, maxp, loca and glyf tables of a font.</summary>
    /// <param name="head">The head table text.</param>
    /// <param name="maxp">The maxp table text.</param>
    /// <param name="glyphs">The glyph records.</param>
    /// <returns>The tables.</returns>
    private static List<SfntTable> Body(string head, string maxp, params string[] glyphs)
    {
        var tables = new List<SfntTable>([SfntTable.From("head", head), SfntTable.From("maxp", maxp)]);
        tables.AddRange(SfntBuilder.Glyphs(false, glyphs));
        return tables;
    }

    /// <summary>Builds the full test font: glyphs, metrics and a character map.</summary>
    /// <returns>The font bytes.</returns>
    private static byte[] FullFont()
    {
        var tables = Body(TestFonts.Head, $"i:65536 {Glyphs.Length}", Glyphs);
        tables.Add(SfntTable.From("hhea", TestFonts.Hhea));
        tables.Add(SfntTable.From("hmtx", "500 0 600 10 700 20 1 2 3"));
        tables.Add(SfntTable.From("cmap", Cmap));
        return SfntBuilder.Build([.. tables]);
    }
}
