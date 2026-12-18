// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Wraps fonts built from chosen characters and checks the shaping view of them agrees with the program underneath.</summary>
public sealed class ShapingFontFuzzTests
{
    /// <summary>The most characters a font maps.</summary>
    private const int MostCharacters = 8;

    /// <summary>The units per em of the test fonts.</summary>
    private const int Units = 1000;

    /// <summary>Verifies the font has the glyph of every character it maps, and the missing glyph for every other number and for negative numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCharacter_HasTheGlyphTheFontMapsItTo()
    {
        var cases = new CaseCount();
        Gen.Select(EnumValues.CodePoints.Array[1, MostCharacters], FuzzNumbers.Number).Sample(
            (mapped, number) =>
            {
                _ = cases.Add();
                var font = new ShapingFont(TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(mapped))));
                return Array.TrueForAll(mapped, code => font.GetGlyph(code) == 1) && font.GetGlyph(number) == (Array.IndexOf(mapped, number) >= 0 ? 1 : 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the design numbers of the font agree with its program: the units per em, a vertical advance of one em, the advance of any glyph, and the bytes of any table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphOrTag_AgreesWithTheProgram()
    {
        var cases = new CaseCount();
        var program = TestFonts.Open(TestFonts.WithCharacter('A'));
        var font = new ShapingFont(program);
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Mask).Sample(
            (glyph, tag) =>
            {
                _ = cases.Add();
                return font.UnitsPerEm == Units && font.DesignVerticalAdvance == Units && font.GetDesignAdvance(glyph) == (int)program.GetAdvanceWidth(glyph)
                    && font.TableMemory(tag).Span.SequenceEqual(program.Table(tag).Span) && !font.TableMemory(SfntDirectory.Head).IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
