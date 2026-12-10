// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the Sinhala vowel signs that are written before their consonant move to the front of the syllable.</summary>
public sealed class UniversalShaperTests
{
    /// <summary>Verifies the order of the characters of some Sinhala text after reordering.</summary>
    /// <param name="before">The code points in hexadecimal, in typing order.</param>
    /// <param name="after">The code points in hexadecimal, in the order they are written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0D9A 0DD9", "0DD9 0D9A")]
    [Arguments("0D9A 0DDB", "0DDB 0D9A")]
    [Arguments("0D9A 0DCF", "0D9A 0DCF")]
    [Arguments("0D9A 0DCA 0DAD 0DD9", "0DD9 0D9A 0DCA 0DAD")]
    [Arguments("0D9A 0DCA 200D 0DAD 0DD9", "0DD9 0D9A 0DCA 200D 0DAD")]
    [Arguments("0D9A 0DCA 200C 0DAD 0DD9", "0DD9 0D9A 0DCA 200C 0DAD")]
    [Arguments("0D9A 0DCA", "0D9A 0DCA")]
    [Arguments("0D9A 0DCA 200D", "0D9A 0DCA 200D")]
    [Arguments("0D9A 0DCA 0DD9", "0DD9 0D9A 0DCA")]
    [Arguments("0D9A 0D82 0DD9", "0DD9 0D9A 0D82")]
    [Arguments("0D9A 0DF2 0DD9", "0DD9 0D9A 0DF2")]
    [Arguments("0D9A 0DF3 0DD9", "0DD9 0D9A 0DF3")]
    [Arguments("0D9A 200D 0DD9", "0DD9 0D9A 200D")]
    [Arguments("0D9A 200C 0DD9", "0DD9 0D9A 200C")]
    [Arguments("0DD9 0D9A", "0DD9 0D9A")]
    [Arguments("0D85 0DD9", "0DD9 0D85")]
    [Arguments("0D9A 0DD9 0D9B 0DDB", "0DD9 0D9A 0DDB 0D9B")]
    [Arguments("0D9A 0041 0DD9", "0D9A 0041 0DD9")]
    [Arguments("0D9A 0D81 0D83 0DD9", "0DD9 0D9A 0D81 0D83")]
    [Arguments("0D84 0DD9", "0D84 0DD9")]
    [Arguments("0D97 0DD9", "0D97 0DD9")]
    [Arguments("0DC7 0DD9", "0DC7 0DD9")]
    [Arguments("0D9A 0DE6 0DD9", "0D9A 0DE6 0DD9")]
    [Arguments("0D9A 0DF4 0DD9", "0D9A 0DF4 0DD9")]
    [Arguments("0D9A 0D84 0DD9", "0D9A 0D84 0DD9")]
    public async Task ReorderSinhala_MovesLeftVowelSigns(string before, string after) =>
        await Assert.That(HexGlyphs.Apply(before, UniversalShaper.ReorderSinhala)).IsEqualTo(after);
}
