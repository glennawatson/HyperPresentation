// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives shape plans any stages of lookups.</summary>
public sealed class ShapePlanFuzzTests
{
    /// <summary>The most stages in a plan.</summary>
    private const int MostStages = 3;

    /// <summary>Verifies a plan keeps the very arrays of stages it was made with, and is compared by them and its kerning flag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStages_AreKeptAndComparedByReference()
    {
        var cases = new CaseCount();
        var entry = Gen.Select(FuzzNumbers.Number, FuzzNumbers.Mask, FuzzNumbers.Number, static (lookup, mask, value) => new LookupEntry(lookup, mask, value));
        var stages = entry.Array[0, FuzzValues.ListLength].Array[0, MostStages];
        Gen.Select(stages, stages, Gen.Bool).Sample(
            (substitution, positioning, kerning) =>
            {
                _ = cases.Add();
                var plan = new ShapePlan(substitution, positioning, kerning);
                var (deconstructedSubstitution, deconstructedPositioning, deconstructedKerning) = plan;
                return ReferenceEquals(plan.Substitution, substitution) && ReferenceEquals(plan.Positioning, positioning) && plan.UsesLegacyKerning == kerning
                    && ReferenceEquals(deconstructedSubstitution, substitution) && ReferenceEquals(deconstructedPositioning, positioning) && deconstructedKerning == kerning
                    && plan == new ShapePlan(substitution, positioning, kerning) && plan != plan with { UsesLegacyKerning = !kerning };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
