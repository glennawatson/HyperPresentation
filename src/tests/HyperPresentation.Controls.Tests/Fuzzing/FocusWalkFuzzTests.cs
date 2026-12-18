// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that starting a focus walk forgets whatever an earlier walk found.</summary>
public sealed class FocusWalkFuzzTests
{
    /// <summary>Verifies that starting a walk returns the same walk, keeps the element it starts from, and clears every result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Start_AfterAnyFindings_ClearsThem()
    {
        using var one = new Button();
        using var two = new Button();
        IElement?[] choices = [null, one, two];
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, 2], Gen.Int[0, 2], Gen.Int[0, 2], Gen.Int[0, 2], Gen.Int[0, 2], Gen.Bool).Sample(
            (current, first, last, before, after, passed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var walk = new FocusWalk { First = choices[first], Last = choices[last], Before = choices[before], After = choices[after], Passed = passed };
                var started = walk.Start(choices[current]);
                return ReferenceEquals(started, walk)
                    && ReferenceEquals(walk.Current, choices[current])
                    && !walk.Passed
                    && walk.First is null
                    && walk.Last is null
                    && walk.Before is null
                    && walk.After is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
