// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the coverage matcher of sequence context format 3.</summary>
public sealed class CoverageMatcherTests
{
    /// <summary>The offset the coverage offsets are measured from.</summary>
    private const int Base = 1;

    /// <summary>The first array the matcher points at.</summary>
    private const int FirstArray = 2;

    /// <summary>The array the matcher is moved to.</summary>
    private const int OtherArray = 5;

    /// <summary>Verifies that a coverage matcher pointed at another array keeps its base.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task At_MovesOnlyTheArray() =>
        await Assert.That(new CoverageMatcher(Base, FirstArray).At(OtherArray)).IsEqualTo(new(Base, OtherArray));
}
