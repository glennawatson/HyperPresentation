// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the joining types every defined value, and the joining lookup every code point.</summary>
public sealed class JoiningTypeFuzzTests
{
    /// <summary>Verifies every joining type is named and parses back, and the lookup of any code point gives a defined type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyType_IsNamedAndAnyCodePointHasOne()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Enum<JoiningType>(), EnumValues.CodePoints).Sample(
            (joining, codePoint) =>
            {
                _ = cases.Add();
                return EnumValues.IsNamedAndParses(joining) && EnumValues.IsDefined(ArabicJoining.TypeOf(codePoint));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a number that is not a code point is refused with the documented exception and nothing else.</summary>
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
                    _ = ArabicJoining.TypeOf(number);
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
