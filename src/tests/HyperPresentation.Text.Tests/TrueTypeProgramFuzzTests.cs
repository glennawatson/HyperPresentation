// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds fonts with a chosen set of characters and gives the TrueType program any glyph, any tag and any bytes.</summary>
public sealed class TrueTypeProgramFuzzTests
{
    /// <summary>The most characters a font maps.</summary>
    private const int MostCharacters = 8;

    /// <summary>The units per em of the test fonts, which is also the right edge of their bounds.</summary>
    private const float Units = 1000;

    /// <summary>The glyphs of the test fonts.</summary>
    private const int GlyphTotal = 2;

    /// <summary>The left edge of the bounds of the test fonts.</summary>
    private const float Left = -50;

    /// <summary>The bottom edge of the bounds of the test fonts.</summary>
    private const float Bottom = -200;

    /// <summary>The top edge of the bounds of the test fonts.</summary>
    private const float Top = 800;

    /// <summary>Verifies exactly the characters a font was built with reach its drawn glyph, and any other number, a negative one too, reaches the missing glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCharacters_ReachTheDrawnGlyphOnlyIfTheFontMapsThem()
    {
        var cases = new CaseCount();
        Gen.Select(EnumValues.CodePoints.Array[1, MostCharacters], EnumValues.CodePoints, FuzzNumbers.Number).Sample(
            (mapped, other, number) =>
            {
                _ = cases.Add();
                var program = TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(mapped)));
                var inFont = Array.IndexOf(mapped, other) >= 0;
                var outside = Array.IndexOf(mapped, number) >= 0;
                return Array.TrueForAll(mapped, code => program.GetGlyphByUnicode(code) == 1)
                    && program.GetGlyphByUnicode(other) == (inFont ? 1 : 0)
                    && program.GetGlyphByUnicode(number) == (outside ? 1 : 0)
                    && program.GetGlyphByUnicode(-1) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the numbers of the head and maxp tables are the ones the font was built with, whatever characters it maps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFont_ReportsItsHeaderNumbers()
    {
        var cases = new CaseCount();
        EnumValues.CodePoints.Array[1, MostCharacters].Sample(
            mapped =>
            {
                _ = cases.Add();
                var program = TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(mapped)));
                return program.GlyphCount == GlyphTotal && FuzzFloats.Near(program.UnitsPerEm, Units) && !program.HasCffOutlines
                    && program.BoundingBox == new FontBounds(Left, Bottom, Units, Top);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the table of any tag is empty unless the font has it, and the tables it has are not empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTag_FindsATableOnlyIfTheFontHasIt()
    {
        var cases = new CaseCount();
        var program = TestFonts.Open(TestFonts.WithCharacter('A'));
        uint[] present = [SfntDirectory.Head, SfntDirectory.Maxp, SfntDirectory.Cmap, SfntDirectory.Loca, SfntDirectory.Glyf];
        Gen.Select(FuzzNumbers.Mask, Gen.Int[0, present.Length - 1]).Sample(
            (tag, pick) =>
            {
                _ = cases.Add();
                return program.Table(tag).IsEmpty == (Array.IndexOf(present, tag) < 0) && !program.Table(present[pick]).IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any glyph number draws nothing outside the font, a closed contour inside it, and has a finite advance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_DrawsOnlyInsideTheFont()
    {
        var cases = new CaseCount();
        var program = TestFonts.Open(TestFonts.WithCharacter('A'));
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, 1]), (FuzzCounts.Common, FuzzNumbers.Number)).Sample(
            glyph =>
            {
                _ = cases.Add();
                var outline = TestFonts.Outline(program, glyph);
                var inside = glyph is 0 or 1;
                var drawn = glyph == 1;
                return (outline.Length > 0) == drawn && (!drawn || (outline.StartsWith('M') && outline.EndsWith('Z')))
                    && (inside || outline.Length == 0) && float.IsFinite(program.GetAdvanceWidth(glyph));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any face but the first of a plain font is refused, and a refused read gives no program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFaceButTheFirst_OfAPlainFontIsRefused()
    {
        var cases = new CaseCount();
        var data = TestFonts.WithCharacter('A');
        Gen.Select(FuzzNumbers.Number, Gen.Int[1, FuzzValues.IndexLimit]).Sample(
            (face, later) =>
            {
                _ = cases.Add();
                var refused = !TrueTypeProgram.TryParse(data, later, out var program);
                var first = TrueTypeProgram.TryParse(data, 0, out var firstProgram) && TrueTypeProgram.TryParse(data, out _);
                return refused && program is null && first && firstProgram is not null && (face == 0 || !TrueTypeProgram.TryParse(data, face, out _));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a font damaged at any bytes, or cut short, is read or refused with the format exception, and a program that opens can be drawn, measured and searched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedFont_IsReadOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        var damaged = DamagedBytes.Of(Gen.Const(static () => TestFonts.WithCharacter('A')));
        damaged.Sample(
            data =>
            {
                _ = cases.Add();
                return Survives(data);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Opens, draws and measures a font, which may be refused only with the format exception.</summary>
    /// <param name="data">The font bytes.</param>
    /// <returns><see langword="true"/> when it ended as documented.</returns>
    private static bool Survives(byte[] data)
    {
        try
        {
            if (!TrueTypeProgram.TryParse(data, out var program))
            {
                return program is null;
            }

            var sink = default(NullOutlineSink);
            program.DecodeGlyph(1, ref sink);
            return program.GetGlyphByUnicode('A') >= 0 && float.IsFinite(program.GetAdvanceWidth(1)) && program.Table(SfntDirectory.Head).Length >= 0;
        }
        catch (FontFormatException)
        {
            return true;
        }
    }
}
