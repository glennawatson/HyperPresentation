// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that a CFF font program is parsed and its glyphs are drawn and measured.</summary>
public sealed class CffProgramTests
{
    /// <summary>The default width the name-keyed test font gives.</summary>
    private const int DefaultWidth = 500;

    /// <summary>The nominal width the name-keyed test font gives.</summary>
    private const int NominalWidth = 600;

    /// <summary>The default width of the second font dictionary of the CID-keyed test font.</summary>
    private const int AlternateWidth = 700;

    /// <summary>How far below the nominal width the explicit width operand of the second test glyph is.</summary>
    private const int WidthOffset = 50;

    /// <summary>A glyph that draws nothing.</summary>
    private const string EmptyGlyph = "endchar";

    /// <summary>The glyph count of the name-keyed test font.</summary>
    private const int TwoGlyphs = 2;

    /// <summary>The units per em of a font whose matrix is the default.</summary>
    private const float DefaultUnitsPerEm = 1000;

    /// <summary>A glyph number past the end of every test font.</summary>
    private const int MissingGlyph = 99;

    /// <summary>Verifies that a name-keyed font is read, drawn and measured.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameKeyed_DrawsAndMeasuresGlyphs()
    {
        var program = Open(CffFontSpec.Simple(DefaultWidth, NominalWidth, EmptyGlyph, "-50 100 200 rmoveto 10 10 rlineto endchar"));

        await Assert.That(program.GlyphCount).IsEqualTo(TwoGlyphs);
        await Assert.That(program.IsCidKeyed).IsFalse();
        await Assert.That(program.UnitsPerEm).IsEqualTo(DefaultUnitsPerEm);
        await Assert.That(Decode(program, 1)).IsEqualTo("M 100 200|L 110 210|Z");
        await Assert.That(program.GetAdvanceWidth(0)).IsEqualTo(DefaultWidth);
        await Assert.That(program.GetAdvanceWidth(1)).IsEqualTo(NominalWidth - WidthOffset);
    }

    /// <summary>Verifies that a glyph that does not exist has no outline and no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingGlyph_HasNoOutlineAndNoWidth()
    {
        var program = Open(CffFontSpec.Simple(EmptyGlyph));

        await Assert.That(Decode(program, MissingGlyph)).IsEqualTo(string.Empty);
        await Assert.That(program.GetAdvanceWidth(MissingGlyph)).IsEqualTo(0F);
    }

    /// <summary>Verifies the units per em the font matrix gives.</summary>
    /// <param name="matrix">The FontMatrix operands, as dictionary text.</param>
    /// <param name="expected">The units per em.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0.0005 0 0 0.0005 0 0 matrix", 2000F)]
    [Arguments("0 0 0 0.001 0 0 matrix", 1000F)]
    [Arguments("3 0 0 3 0 0 matrix", 1000F)]
    [Arguments("1e-7 0 0 1e-7 0 0 matrix", 1000F)]
    [Arguments("-0.001 0 0 0.001 0 0 matrix", 1000F)]
    [Arguments("", 1000F)]
    public async Task UnitsPerEm_FollowsTheFontMatrix(string matrix, float expected)
    {
        var program = Open(CffFontSpec.Simple(EmptyGlyph) with { TopExtras = CffFontBuilder.Dict(matrix) });

        await Assert.That(program.UnitsPerEm).IsEqualTo(expected);
    }

    /// <summary>Verifies that the font bounding box is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BoundingBox_IsRead()
    {
        var program = Open(CffFontSpec.Simple(EmptyGlyph) with { TopExtras = CffFontBuilder.Dict("-10 -20 30 40 bbox") });

        await Assert.That(program.BoundingBox.ToString()).IsEqualTo("FontBounds { Left = -10, Bottom = -20, Right = 30, Top = 40 }");
    }

    /// <summary>Verifies that each glyph of a CID-keyed font uses the widths of its own font dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CidKeyed_UsesTheSelectedFontDictionary()
    {
        var program = Open(Cid(EmptyGlyph, EmptyGlyph, EmptyGlyph) with
        {
            FdSelect = HexBytes.Parse("03 0002 0000 00 0001 01 0003"),
        });

        await Assert.That(program.IsCidKeyed).IsTrue();
        await Assert.That(program.GetAdvanceWidth(0)).IsEqualTo(DefaultWidth);
        await Assert.That(program.GetAdvanceWidth(1)).IsEqualTo(AlternateWidth);
        await Assert.That(program.GetAdvanceWidth(TwoGlyphs)).IsEqualTo(AlternateWidth);
    }

    /// <summary>Verifies how the font dictionary matrix and the top dictionary matrix combine.</summary>
    /// <param name="fontDictMatrix">The font dictionary matrix, as dictionary text.</param>
    /// <param name="topMatrix">The top dictionary matrix, as dictionary text.</param>
    /// <param name="expected">The units per em.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0.0005 0 0 0.0005 0 0 matrix", "", 2000F)]
    [Arguments("", "0.002 0 0 0.002 0 0 matrix", 500F)]
    [Arguments("1 0 0 1 0 0 matrix", "0.0005 0 0 0.0005 0 0 matrix", 2000F)]
    [Arguments("", "", 1000F)]
    public async Task CidKeyed_CombinesTheMatrices(string fontDictMatrix, string topMatrix, float expected)
    {
        var spec = Cid(EmptyGlyph) with
        {
            FontDictExtras = CffFontBuilder.Dict(fontDictMatrix),
            TopExtras = CffFontBuilder.Dict(topMatrix),
        };

        await Assert.That(Open(spec).UnitsPerEm).IsEqualTo(expected);
    }

    /// <summary>Verifies that a CID-keyed font with no font dictionary array or selection still opens with empty widths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CidKeyed_WithoutFontDictionaries_UsesEmptyWidths()
    {
        var program = Open(CffFontSpec.Simple(EmptyGlyph) with { TopExtras = CffFontBuilder.Dict("0 0 0 ros") });

        await Assert.That(program.IsCidKeyed).IsTrue();
        await Assert.That(program.GetAdvanceWidth(0)).IsEqualTo(0F);
    }

    /// <summary>Verifies that data that is not a usable CFF font is refused.</summary>
    /// <param name="hex">The data as hexadecimal text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("010004")]
    [Arguments("02000401")]
    public async Task TryParse_NotAFont_ReturnsFalse(string hex) =>
        await Assert.That(CffProgram.TryParse(HexBytes.Parse(hex), out _)).IsFalse();

    /// <summary>Verifies that a font with no charstrings, or an empty charstring index, is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryParse_NoCharstrings_ReturnsFalse()
    {
        byte[] emptyDict = [];
        byte[] noOperator =
        [
            .. HexBytes.Parse("01000401"),
            .. CffFontBuilder.Index("T"u8.ToArray()),
            .. CffFontBuilder.Index(emptyDict),
            .. CffFontBuilder.Index(),
            .. CffFontBuilder.Index(),
        ];
        var emptyIndex = CffFontBuilder.Build(CffFontSpec.Simple());

        await Assert.That(CffProgram.TryParse(noOperator, out _)).IsFalse();
        await Assert.That(CffProgram.TryParse(emptyIndex, out _)).IsFalse();
    }

    /// <summary>Verifies that a font whose indexes run past its data is refused with a format error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryParse_TruncatedFont_Throws()
    {
        var truncated = HexBytes.Parse("01000401");

        await Assert.That(() => CffProgram.TryParse(truncated, out _)).Throws<FontFormatException>();
    }

    /// <summary>Builds a CID-keyed spec with two font dictionaries and the given charstrings.</summary>
    /// <param name="charStrings">The charstrings, as text programs.</param>
    /// <returns>The spec.</returns>
    private static CffFontSpec Cid(params string[] charStrings) => new(
        [.. charStrings.Select(CharstringEncoder.Parse)],
        [],
        [new(DefaultWidth, 0, []), new(AlternateWidth, 0, [])],
        true,
        [],
        [],
        []);

    /// <summary>Parses a built font.</summary>
    /// <param name="spec">The font.</param>
    /// <returns>The program.</returns>
    private static CffProgram Open(CffFontSpec spec)
    {
        _ = CffProgram.TryParse(CffFontBuilder.Build(spec), out var program);
        return program!;
    }

    /// <summary>Draws a glyph.</summary>
    /// <param name="program">The program.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The commands separated by bars.</returns>
    private static string Decode(CffProgram program, int glyph)
    {
        var sink = new RecordingOutlineSink();
        program.DecodeGlyph(glyph, ref sink);
        return string.Join('|', sink.Events);
    }
}
