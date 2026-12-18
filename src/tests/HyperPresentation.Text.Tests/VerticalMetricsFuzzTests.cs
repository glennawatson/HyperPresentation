// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives vertical metrics any ascent and descent.</summary>
public sealed class VerticalMetricsFuzzTests
{
    /// <summary>Verifies metrics keep their ascent and descent and are compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate).Sample(
            (ascent, descent) =>
            {
                _ = cases.Add();
                var metrics = new VerticalMetrics(ascent, descent);
                var copy = new VerticalMetrics(ascent, descent);
                var (deconstructedAscent, deconstructedDescent) = metrics;
                return FuzzFloats.Near(metrics.Ascent, ascent) && FuzzFloats.Near(metrics.Descent, descent)
                    && FuzzFloats.Near(deconstructedAscent, ascent) && FuzzFloats.Near(deconstructedDescent, descent)
                    && metrics == copy && metrics.GetHashCode() == copy.GetHashCode()
                    && metrics != metrics with { Ascent = ascent + 1 } && metrics != metrics with { Descent = descent + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of metrics follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMetrics_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (ascent, descent) => new VerticalMetrics(ascent, descent)).Equality();

        await Assert.That(new VerticalMetrics(0, 0)).IsEqualTo(default(VerticalMetrics));
    }
}
