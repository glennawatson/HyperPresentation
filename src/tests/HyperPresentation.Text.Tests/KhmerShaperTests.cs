// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks which characters the Khmer shaper keeps in a syllable, shown by whether the syllable's vowel sign moves before its base.</summary>
public sealed class KhmerShaperTests
{
    /// <summary>Verifies the order of the characters of some Khmer text after reordering.</summary>
    /// <param name="before">The code points in hexadecimal, in typing order.</param>
    /// <param name="after">The code points in hexadecimal, in the order they are written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1780 17C1", "17C1 1780")]
    [Arguments("1780 17C6 17C1", "17C1 1780 17C6")]
    [Arguments("1780 17B4 17C1", "17C1 1780 17B4")]
    [Arguments("1780 17DD 17C1", "17C1 1780 17DD")]
    [Arguments("1780 200D 17C1", "17C1 1780 200D")]
    [Arguments("1780 200C 17C1", "17C1 1780 200C")]
    [Arguments("1780 17D4 17C1", "1780 17D4 17C1")]
    [Arguments("1780 0041 17C1", "1780 0041 17C1")]
    [Arguments("1780 17D2", "1780 17D2")]
    [Arguments("1780 17D2 17C6 17C1", "17C1 1780 17D2 17C6")]
    public async Task Reorder_KeepsTheSyllableTogether(string before, string after) =>
        await Assert.That(HexGlyphs.Apply(before, KhmerShaper.Reorder)).IsEqualTo(after);
}
