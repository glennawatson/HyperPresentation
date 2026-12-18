// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the text directions every defined value and checks the shaper takes each of them, with any text.</summary>
public sealed class TextDirectionFuzzTests
{
    /// <summary>The most characters in a text.</summary>
    private const int MostCharacters = 10;

    /// <summary>Verifies every direction is named and parses back, and the first strong direction of a text is one of the two real directions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirection_IsNamedAndAnyTextHasARealOne()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Enum<TextDirection>(), EnumValues.CodePoints.Array[0, MostCharacters]).Sample(
            (direction, text) =>
            {
                _ = cases.Add();
                var level = Bidi.FirstStrongLevel(text);
                return EnumValues.IsNamedAndParses(direction) && (level == Bidi.LeftToRight || level == Bidi.RightToLeft);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
