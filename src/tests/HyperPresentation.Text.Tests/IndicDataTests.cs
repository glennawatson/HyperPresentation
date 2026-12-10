// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the character data of the Indic scripts that shaping reads: categories, ra, subjoining consonants and split vowel signs.</summary>
public sealed class IndicDataTests
{
    /// <summary>Verifies the category of a character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="category">The category's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x200D, "Joiner")]
    [Arguments(0x200C, "NonJoiner")]
    [Arguments(0x0041, "Other")]
    [Arguments(0x1000, "Other")]
    [Arguments(0x0915, "Consonant")]
    [Arguments(0x093F, "MatraBefore")]
    [Arguments(0x0905, "Vowel")]
    [Arguments(0x0901, "Modifier")]
    [Arguments(0x093C, "Nukta")]
    [Arguments(0x094D, "Halant")]
    [Arguments(0x093E, "Matra")]
    [Arguments(0x094E, "MatraBefore")]
    [Arguments(0x0972, "Vowel")]
    [Arguments(0x0979, "Consonant")]
    [Arguments(0x0970, "Other")]
    [Arguments(0x093D, "Other")]
    [Arguments(0x09BF, "MatraBefore")]
    [Arguments(0x09C7, "MatraBefore")]
    [Arguments(0x09C8, "MatraBefore")]
    [Arguments(0x09C6, "Matra")]
    [Arguments(0x09BD, "Other")]
    [Arguments(0x0978, "Other")]
    [Arguments(0x0A3F, "MatraBefore")]
    [Arguments(0x0A40, "Matra")]
    [Arguments(0x0BC6, "MatraBefore")]
    [Arguments(0x0D48, "MatraBefore")]
    [Arguments(0x0BC0, "Matra")]
    [Arguments(0x0AC1, "Matra")]
    [Arguments(0x09C1, "Matra")]
    [Arguments(0x0BC1, "Matra")]
    [Arguments(0x0D41, "Matra")]
    [Arguments(0x0BCC, "Matra")]
    [Arguments(0x0B41, "Matra")]
    [Arguments(0x0C41, "Matra")]
    [Arguments(0x0CC1, "Matra")]
    [Arguments(0x0A3F, "MatraBefore")]
    [Arguments(0x0A47, "Matra")]
    [Arguments(0x0ABF, "Matra")]
    [Arguments(0x0BC6, "MatraBefore")]
    [Arguments(0x0BC8, "MatraBefore")]
    [Arguments(0x0BC9, "Matra")]
    [Arguments(0x0D46, "MatraBefore")]
    public async Task CategoryOf_ClassifiesCharacters(int codePoint, string category) =>
        await Assert.That(IndicData.CategoryOf(codePoint)).IsEqualTo(Enum.Parse<IndicCategory>(category));

    /// <summary>Verifies which characters are ra, which is the letter that forms a reph.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="expected">Whether it is ra.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0930, true)]
    [Arguments(0x0D30, true)]
    [Arguments(0x0915, false)]
    [Arguments(0x0041, false)]
    [Arguments(0x0D80, false)]
    [Arguments(0x08FF, false)]
    public async Task IsRa_FindsRa(int codePoint, bool expected) => await Assert.That(IndicData.IsRa(codePoint)).IsEqualTo(expected);

    /// <summary>Verifies the scripts whose base is the first consonant, and the consonants that are subjoined after a virama.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="firstConsonant">Whether its script takes the first consonant as the base.</param>
    /// <param name="subjoining">Whether it is a consonant that never is the base.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0C15, true, false)]
    [Arguments(0x0C95, true, false)]
    [Arguments(0x0B95, false, false)]
    [Arguments(0x0915, false, false)]
    [Arguments(0x0930, false, true)]
    [Arguments(0x09AF, false, true)]
    [Arguments(0x092F, false, false)]
    public async Task BaseRules_FollowTheScript(int codePoint, bool firstConsonant, bool subjoining)
    {
        await Assert.That(IndicData.BaseIsFirstConsonant(codePoint)).IsEqualTo(firstConsonant);
        await Assert.That(IndicData.IsSubjoiningConsonant(codePoint)).IsEqualTo(subjoining);
    }

    /// <summary>Verifies the parts of the two-part vowel signs.</summary>
    /// <param name="sign">The vowel sign.</param>
    /// <param name="split">Whether it splits.</param>
    /// <param name="first">The part written first.</param>
    /// <param name="second">The part written second.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0BCC, true, 0x0BC6, 0x0BD7)]
    [Arguments(0x0DDE, true, 0x0DD9, 0x0DDF)]
    [Arguments(0x0915, false, 0, 0)]
    public async Task TrySplitVowelSign_SplitsTheSign(int sign, bool split, int first, int second)
    {
        await Assert.That(IndicData.TrySplitVowelSign(sign, out var foundFirst, out var foundSecond)).IsEqualTo(split);
        await Assert.That(foundFirst).IsEqualTo(first);
        await Assert.That(foundSecond).IsEqualTo(second);
    }
}
