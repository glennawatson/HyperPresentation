// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Looks up the bidirectional class of any code point and checks the letters, digits and special characters have the classes the standard gives them.</summary>
public sealed class BidiClassesFuzzTests
{
    /// <summary>The first Hebrew letter.</summary>
    private const int FirstHebrewLetter = 0x05D0;

    /// <summary>The last Hebrew letter.</summary>
    private const int LastHebrewLetter = 0x05EA;

    /// <summary>The first Arabic letter.</summary>
    private const int FirstArabicLetter = 0x0627;

    /// <summary>The last Arabic letter.</summary>
    private const int LastArabicLetter = 0x064A;

    /// <summary>The first Arabic-Indic digit.</summary>
    private const int FirstArabicDigit = 0x0660;

    /// <summary>The last Arabic-Indic digit.</summary>
    private const int LastArabicDigit = 0x0669;

    /// <summary>Verifies the letters, digits and marks of the common scripts have their classes, whatever character of the group is asked about.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LettersAndDigits_HaveTheClassesOfTheirScripts()
    {
        var cases = new CaseCount();
        Gen.Select(
            Gen.Char['a', 'z'],
            Gen.Char['0', '9'],
            Gen.Int[FirstHebrewLetter, LastHebrewLetter],
            Gen.Int[FirstArabicLetter, LastArabicLetter],
            Gen.Int[FirstArabicDigit, LastArabicDigit]).Sample(
            (latin, digit, hebrew, arabic, arabicDigit) =>
            {
                _ = cases.Add();
                return BidiClasses.Of(latin) == BidiClass.L && BidiClasses.Of(char.ToUpperInvariant(latin)) == BidiClass.L && BidiClasses.Of(digit) == BidiClass.EN
                    && BidiClasses.Of(hebrew) == BidiClass.R && BidiClasses.Of(arabic) == BidiClass.AL && BidiClasses.Of(arabicDigit) == BidiClass.AN;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every code point has a defined class, and the same class each time it is asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_HasOneDefinedClass()
    {
        var cases = new CaseCount();
        EnumValues.CodePoints.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var first = BidiClasses.Of(codePoint);
                return EnumValues.IsDefined(first) && first == BidiClasses.Of(codePoint);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a number that is not a code point is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberThatIsNotACodePoint_IsRefusedAsOutOfRange()
    {
        var cases = new CaseCount();
        EnumValues.NotCodePoints.Sample(
            number =>
            {
                _ = cases.Add();
                try
                {
                    _ = BidiClasses.Of(number);
                    return false;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
