// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the small steps of shaping: Hangul syllables, the Thai and Lao vowel am, and the vertical forms of glyphs.</summary>
public sealed class SmallShapingStepsTests
{
    /// <summary>The syllable Han and the syllable Ha, which only differs by the final consonant.</summary>
    private const int Han = 0xD55C;

    /// <summary>The syllable Ha.</summary>
    private const int Ha = 0xD558;

    /// <summary>A GSUB table that turns glyph 5 into glyph 6 for the vertical forms feature.</summary>
    private const string Vertical = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { 1 0 1 { 1 cov:5 1 } } }";

    /// <summary>A GSUB table that turns glyph 5 into the two glyphs 7 and 8 for the vertical forms feature.</summary>
    private const string Split = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { 2 0 1 { 1 cov:5 1 { 2 7 8 } } } }";

    /// <summary>The glyph the vertical forms table turns glyph 5 into.</summary>
    private const int Turned = 6;

    /// <summary>The glyph that has no vertical form.</summary>
    private const int Unchanged = 7;

    /// <summary>A comma, a character of no script, and so set in the default script.</summary>
    private const int Comma = 0x002C;

    /// <summary>A Latin letter.</summary>
    private const int Letter = 0x0041;

    /// <summary>A Sinhala letter, set with the Universal Shaping Engine.</summary>
    private const int SinhalaKa = 0x0D9A;

    /// <summary>The glyph with a vertical form.</summary>
    private const int Upright = 5;

    /// <summary>Verifies that jamo and syllables are composed into the syllable glyph only when the font has the syllable.</summary>
    /// <param name="codePoints">The code points in hexadecimal.</param>
    /// <param name="fontHas">Whether the font has the syllables Ha and Han.</param>
    /// <param name="expected">The result: whether it composed, the syllable in hexadecimal and how many characters were used.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1112 1161 11AB", true, "True D55C 3")]
    [Arguments("1112 1161", true, "True D558 2")]
    [Arguments("D558 11AB", true, "True D55C 2")]
    [Arguments("D558", true, "False 0 0")]
    [Arguments("D558 11A7", true, "False 0 0")]
    [Arguments("D558 11C3", true, "False 0 0")]
    [Arguments("D55C", true, "False 0 0")]
    [Arguments("1112 1161 11AB", false, "False D55C 0")]
    [Arguments("0041", true, "False 0 0")]
    [Arguments("1112", true, "False 0 0")]
    [Arguments("1112 0041", true, "False 0 0")]
    [Arguments("1200 1161", true, "False 0 0")]
    public async Task TryCompose_BuildsSyllables(string codePoints, bool fontHas, string expected)
    {
        var points = codePoints.Split(' ').Select(static hex => int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
        var program = TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(fontHas ? Ha : Letter, fontHas ? Han : Letter)));

        await Assert.That(Compose(new(program), points)).IsEqualTo(expected);
    }

    /// <summary>Verifies the splitting of the Thai and Lao vowel am into a mark and a vowel.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="split">Whether it splits.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="vowel">The vowel.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0E33, true, 0x0E4D, 0x0E32)]
    [Arguments(0x0EB3, true, 0x0ECD, 0x0EB2)]
    [Arguments(0x0E32, false, 0, 0)]
    public async Task TrySplit_SplitsAm(int codePoint, bool split, int mark, int vowel)
    {
        await Assert.That(SaraAm.TrySplit(codePoint, out var foundMark, out var foundVowel)).IsEqualTo(split);
        await Assert.That(foundMark).IsEqualTo(mark);
        await Assert.That(foundVowel).IsEqualTo(vowel);
    }

    /// <summary>Verifies that a glyph is replaced by its vertical form when the font has one, whatever the script of its character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Comma)]
    [Arguments(Letter)]
    [Arguments(SinhalaKa)]
    public async Task Substitute_UsesTheVerticalForm(int codePoint)
    {
        var forms = new VerticalForms(TableAssembler.Assemble(Vertical), ReadOnlyMemory<byte>.Empty);

        await Assert.That(forms.IsPresent).IsTrue();
        await Assert.That(forms.Substitute(Upright, codePoint)).IsEqualTo(Turned);
        await Assert.That(forms.Substitute(Unchanged, codePoint)).IsEqualTo(Unchanged);
    }

    /// <summary>Verifies that a font whose glyph definitions give its glyphs classes still has their vertical forms.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_WithGlyphClasses_UsesTheVerticalForm()
    {
        var forms = new VerticalForms(TableAssembler.Assemble(Vertical), TableAssembler.Assemble("1 0 cdr:5-5=1 ~ ~ ~"));

        await Assert.That(forms.Substitute(Upright, Letter)).IsEqualTo(Turned);
    }

    /// <summary>Verifies that a vertical form of several glyphs is not used, and that a font with no substitutions has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_ManyGlyphsOrNoTable_KeepsTheGlyph()
    {
        var split = new VerticalForms(TableAssembler.Assemble(Split), ReadOnlyMemory<byte>.Empty);
        var none = new VerticalForms(ReadOnlyMemory<byte>.Empty, ReadOnlyMemory<byte>.Empty);

        await Assert.That(split.Substitute(Upright, Letter)).IsEqualTo(Upright);
        await Assert.That(none.IsPresent).IsFalse();
        await Assert.That(none.Substitute(Upright, Letter)).IsEqualTo(Upright);
    }

    /// <summary>Composes at the start of some code points.</summary>
    /// <param name="font">The font.</param>
    /// <param name="points">The code points.</param>
    /// <returns>The result as text.</returns>
    private static string Compose(ShapingFont font, int[] points)
    {
        var composed = HangulComposition.TryCompose(font, points, 0, out var syllable, out var used);
        return $"{composed} {syllable:X} {used}";
    }
}
