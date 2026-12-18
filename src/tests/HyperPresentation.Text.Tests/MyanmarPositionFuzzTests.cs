// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Myanmar positions every defined value, which rise in the order a syllable is written in.</summary>
public sealed class MyanmarPositionFuzzTests
{
    /// <summary>Verifies every position is named and parses back, and any two differ in order exactly when their numbers do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPositions_AreNamedAndOrderedByNumber()
    {
        var cases = new CaseCount();
        var positions = Gen.Enum<MyanmarPosition>();
        Gen.Select(positions, positions).Sample(
            (first, second) =>
            {
                _ = cases.Add();
                return EnumValues.IsNamedAndParses(first) && EnumValues.IsNamedAndParses(second)
                    && (first == second) == ((int)first == (int)second)
                    && (first < second) == ((int)first < (int)second)
                    && (int)MyanmarPosition.PreMatra == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
