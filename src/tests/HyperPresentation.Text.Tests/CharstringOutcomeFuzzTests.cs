// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives charstring outcomes any width, accent and codes.</summary>
public sealed class CharstringOutcomeFuzzTests
{
    /// <summary>Verifies an outcome keeps its six values and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var number = FuzzNumbers.Coordinate;
        Gen.Select(number, Gen.Bool, number, number, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (width, seac, accentX, accentY, baseCode, accentCode) =>
            {
                _ = cases.Add();
                var outcome = new CharstringOutcome(width, seac, accentX, accentY, baseCode, accentCode);
                var copy = new CharstringOutcome(width, seac, accentX, accentY, baseCode, accentCode);
                return FuzzFloats.Near(outcome.Width, width) && outcome.HasSeac == seac
                    && FuzzFloats.Near(outcome.AccentX, accentX) && FuzzFloats.Near(outcome.AccentY, accentY)
                    && outcome.BaseCode == baseCode && outcome.AccentCode == accentCode
                    && outcome == copy && outcome.GetHashCode() == copy.GetHashCode()
                    && outcome != outcome with { HasSeac = !seac } && outcome != outcome with { AccentCode = accentCode + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of outcomes follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOutcomes_FollowTheRulesOfEquality()
    {
        var number = FuzzNumbers.Coordinate;
        Gen.Select(number, Gen.Bool, number, number, FuzzNumbers.Number, FuzzNumbers.Number, static (width, seac, accentX, accentY, baseCode, accentCode) =>
            new CharstringOutcome(width, seac, accentX, accentY, baseCode, accentCode)).Equality();

        await Assert.That(new CharstringOutcome(0, false, 0, 0, 0, 0)).IsEqualTo(default(CharstringOutcome));
    }
}
