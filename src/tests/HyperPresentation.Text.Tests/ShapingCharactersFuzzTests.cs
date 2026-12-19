// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the shaping character checks any number, and the characters the standard names.</summary>
public sealed class ShapingCharactersFuzzTests
{
    /// <summary>Verifies mirroring any number twice gives it back, and a bracket mirrors to its partner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_MirrorsBackToItself()
    {
        var cases = new CaseCount();
        const string brackets = "()<>[]{}«»‹›⁅⁆≤≥";
        Gen.Select(Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Rare, EnumValues.NotCodePoints)), Gen.Int[0, brackets.Length - 1]).Sample(
            (number, pick) =>
            {
                _ = cases.Add();
                var bracket = brackets[pick];
                var partner = ShapingCharacters.Mirror(bracket);
                return ShapingCharacters.Mirror(ShapingCharacters.Mirror(number)) == number
                    && partner != bracket && ShapingCharacters.Mirror(partner) == bracket
                    && ShapingCharacters.Mirror(number) is var mirrored && (mirrored == number || brackets.Contains((char)number));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the invisible characters the standard marks as default ignorable are found, and letters and digits are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_IsIgnorableOnlyIfItIsInvisible()
    {
        var cases = new CaseCount();
        int[] invisible = [0x00AD, 0x200B, 0x200C, 0x200D, 0x200E, 0x200F, 0x2060, 0xFE00, 0xFE0F, 0xFEFF];
        Gen.Select(Gen.Int[0, invisible.Length - 1], Gen.Int['a', 'z'], Gen.Int['0', '9'], EnumValues.CodePoints).Sample(
            (pick, letter, digit, number) =>
            {
                _ = cases.Add();
                return ShapingCharacters.IsDefaultIgnorable(invisible[pick])
                    && !ShapingCharacters.IsDefaultIgnorable(letter) && !ShapingCharacters.IsDefaultIgnorable(digit)
                    && (number is not (>= 0xFE00 and <= 0xFE0F) || ShapingCharacters.IsDefaultIgnorable(number))
                    && (number is not (>= 0x0041 and <= 0x005A) || !ShapingCharacters.IsDefaultIgnorable(number));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
