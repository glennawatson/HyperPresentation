// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives text origins any position and baseline.</summary>
public sealed class TextOriginFuzzTests
{
    /// <summary>Verifies an origin keeps its position and baseline and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPosition_IsKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate).Sample(
            (x, baseline) =>
            {
                _ = cases.Add();
                var origin = new TextOrigin(x, baseline);
                var copy = new TextOrigin(x, baseline);
                var (deconstructedX, deconstructedBaseline) = origin;
                return FuzzFloats.Near(origin.X, x) && FuzzFloats.Near(origin.Baseline, baseline)
                    && FuzzFloats.Near(deconstructedX, x) && FuzzFloats.Near(deconstructedBaseline, baseline)
                    && origin == copy && origin.GetHashCode() == copy.GetHashCode()
                    && origin != origin with { X = x + 1 } && origin != origin with { Baseline = baseline + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of origins follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrigins_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (x, baseline) => new TextOrigin(x, baseline)).Equality();

        await Assert.That(new TextOrigin(0, 0)).IsEqualTo(default(TextOrigin));
    }
}
