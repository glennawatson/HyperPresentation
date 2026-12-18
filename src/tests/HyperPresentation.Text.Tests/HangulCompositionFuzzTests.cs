// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes jamo sequences and fonts that hold chosen syllables, and checks the composition against the arithmetic of the standard.</summary>
public sealed class HangulCompositionFuzzTests
{
    /// <summary>The first lead jamo.</summary>
    private const int LeadBase = 0x1100;

    /// <summary>The first vowel jamo.</summary>
    private const int VowelBase = 0x1161;

    /// <summary>The code point before the first trail jamo.</summary>
    private const int TrailBase = 0x11A7;

    /// <summary>The first precomposed syllable.</summary>
    private const int SyllableBase = 0xAC00;

    /// <summary>The number of lead jamo.</summary>
    private const int LeadCount = 19;

    /// <summary>The number of vowel jamo.</summary>
    private const int VowelCount = 21;

    /// <summary>The number of trail jamo, with none.</summary>
    private const int TrailCount = 28;

    /// <summary>The characters a lead and a vowel make.</summary>
    private const int JamoPair = 2;

    /// <summary>The most characters before the jamo.</summary>
    private const int MostBefore = 3;

    /// <summary>Verifies a lead and a vowel, with or without a trail, compose into the syllable the arithmetic of the standard gives when the font holds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyJamoSequence_ComposesIntoTheStandardsSyllable()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, LeadCount - 1], Gen.Int[0, VowelCount - 1], Gen.Int[0, TrailCount - 1], Gen.Int['a', 'z'].Array[0, MostBefore]).Sample(
            (lead, vowel, trail, before) =>
            {
                _ = cases.Add();
                var syllable = SyllableBase + (((lead * VowelCount) + vowel) * TrailCount) + trail;
                int[] jamo = trail == 0 ? [LeadBase + lead, VowelBase + vowel] : [LeadBase + lead, VowelBase + vowel, TrailBase + trail];
                int[] text = [.. before, .. jamo, 'z'];
                var font = new ShapingFont(TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(syllable))));
                var composed = HangulComposition.TryCompose(font, text, before.Length, out var result, out var used);
                return composed && result == syllable && used == jamo.Length;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies nothing is composed, and no characters are used, when the font does not hold the syllable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AFontWithoutTheSyllable_ComposesNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, LeadCount - 1], Gen.Int[0, VowelCount - 1], Gen.Int[0, TrailCount - 1]).Sample(
            (lead, vowel, trail) =>
            {
                _ = cases.Add();
                int[] text = [LeadBase + lead, VowelBase + vowel, TrailBase + trail];
                var font = new ShapingFont(TestFonts.Open(TestFonts.WithCharacter('A')));
                var composed = HangulComposition.TryCompose(font, text, 0, out var result, out var used);
                return !composed && used == 0 && result >= 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a precomposed syllable of no trail takes one following trail jamo, and that characters that are not jamo compose nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task APrecomposedSyllable_TakesAFollowingTrail_AndOtherCharactersComposeNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, (LeadCount * VowelCount) - 1], Gen.Int[1, TrailCount - 1], EnumValues.CodePoints).Sample(
            (leadVowel, trail, other) =>
            {
                _ = cases.Add();
                var open = SyllableBase + (leadVowel * TrailCount);
                var closed = open + trail;
                var font = new ShapingFont(TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(closed))));
                var joined = HangulComposition.TryCompose(font, [open, TrailBase + trail], 0, out var syllable, out var used);
                var composedOther = HangulComposition.TryCompose(font, [other, 'a'], 0, out _, out var usedOther);
                return joined && syllable == closed && used == JamoPair && (IsJamoOrSyllable(other) || (!composedOther && usedOther == 0));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Determines whether a code point is a jamo or a precomposed syllable, which a composition may use.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsJamoOrSyllable(int codePoint) => codePoint is >= LeadBase and < LeadBase + 0x100 or >= SyllableBase and < SyllableBase + (LeadCount * VowelCount * TrailCount);
}
