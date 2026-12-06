// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that Burmese characters are classified and that the characters of a syllable are put in the order they are written in.</summary>
public sealed class MyanmarShaperTests
{
    /// <summary>Verifies the category of a character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="category">The category's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0xFE00, "Variation")]
    [Arguments(0xFE0F, "Variation")]
    [Arguments(0x200D, "Joiner")]
    [Arguments(0x200C, "Joiner")]
    [Arguments(0x25CC, "GenericBase")]
    [Arguments(0x1000, "Consonant")]
    [Arguments(0x1004, "Ra")]
    [Arguments(0x1021, "Vowel")]
    [Arguments(0x1040, "GenericBase")]
    [Arguments(0x1039, "Virama")]
    [Arguments(0x103A, "Asat")]
    [Arguments(0x103C, "MedialRa")]
    [Arguments(0x1031, "VowelPre")]
    [Arguments(0x102F, "VowelBelow")]
    [Arguments(0x1036, "Sign")]
    [Arguments(0x102C, "Dependent")]
    [Arguments(0x10A0, "Other")]
    [Arguments(0x0FFF, "Other")]
    [Arguments(0x0041, "Other")]
    public async Task CategoryOf_ClassifiesCharacters(int codePoint, string category) =>
        await Assert.That(MyanmarShaper.CategoryOf(codePoint)).IsEqualTo(Enum.Parse<MyanmarCategory>(category));

    /// <summary>Verifies the order of the characters of some syllables after they are put in writing order.</summary>
    /// <param name="before">The code points in hexadecimal, in typing order.</param>
    /// <param name="after">The code points in hexadecimal, in the order they are written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1000 1031", "1031 1000")]
    [Arguments("1031 1000", "1031 1000")]
    [Arguments("1000 103C", "103C 1000")]
    [Arguments("1000 102C", "1000 102C")]
    [Arguments("1000 102F 1036", "1000 1036 102F")]
    [Arguments("1000 102F 102C 1036", "1000 102F 102C 1036")]
    [Arguments("1000 1031 FE00", "1031 FE00 1000")]
    [Arguments("1000 1031 1084", "1084 1031 1000")]
    [Arguments("1004 103A 1039 1000 102C", "1000 1004 103A 1039 102C")]
    [Arguments("1004 103A 1039", "1004 103A 1039")]
    [Arguments("1004 103A 1039 0041", "1004 103A 1039 0041")]
    [Arguments("1000 1039 1001 102C", "1000 1039 1001 102C")]
    [Arguments("1000 1039", "1000 1039")]
    [Arguments("1000 1039 102C", "1000 1039 102C")]
    [Arguments("1000 1031 1001 103C", "1031 1000 103C 1001")]
    [Arguments("102C 1000", "102C 1000")]
    [Arguments("1000 200D 1031", "1031 1000 200D")]
    [Arguments("0041", "0041")]
    public async Task Reorder_PutsSyllablesInWritingOrder(string before, string after) =>
        await Assert.That(HexGlyphs.Apply(before, MyanmarShaper.Reorder)).IsEqualTo(after);
}
