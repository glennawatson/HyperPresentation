// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias generator;

using Patterns = generator::HyperPresentation.Core.Patterns;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the build tools' own copy of the matcher where it differs from the library's: passing over a run.</summary>
public sealed class BuildToolMatcherTests
{
    /// <summary>A length past the point where a run is passed over at once.</summary>
    private const int Length = 200;

    /// <summary>Verifies a long run is judged the same on a first use and by the table of a later one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongRuns_AreJudgedTheSameEveryUse()
    {
        var compiled = Patterns.PatternCompiler.Compile("[ab]+c?", CancellationToken.None);
        var run = string.Concat(Enumerable.Repeat("ab", Length));
        var value = $"{run}c";

        for (var use = 0; use < 1 + 1 + 1; use++)
        {
            await Assert.That(Patterns.PatternMatcher.Match(compiled, value, CancellationToken.None).Outcome).IsEqualTo(Patterns.PatternOutcome.Matched);
            await Assert.That(Patterns.PatternMatcher.Match(compiled, run, CancellationToken.None).Outcome).IsEqualTo(Patterns.PatternOutcome.Matched);
            await Assert.That(Patterns.PatternMatcher.Match(compiled, $"{value}c", CancellationToken.None).Outcome).IsEqualTo(Patterns.PatternOutcome.NotMatched);
        }
    }
}
