// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a drag place in logical units becomes a drop position in device pixels.</summary>
public sealed class WaylandDropPositionTests
{
    /// <summary>The left place the example uses.</summary>
    private const double ExampleX = 10.4;

    /// <summary>The top place the example uses.</summary>
    private const double ExampleY = 20.6;

    /// <summary>The scale the example uses.</summary>
    private const double ExampleScale = 1.5;

    /// <summary>The position the example should give for the left place.</summary>
    private const int ExpectedX = 16;

    /// <summary>The position the example should give for the top place.</summary>
    private const int ExpectedY = 31;

    /// <summary>The largest place the fuzz test uses, in logical units.</summary>
    private const int LargestPlace = 10_000;

    /// <summary>Verifies a place is scaled and rounded to whole pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_ScalesAndRounds()
    {
        var position = WaylandDropPositions.Of(ExampleX, ExampleY, ExampleScale);

        await Assert.That(position).IsEqualTo(new(ExpectedX, ExpectedY));
    }

    /// <summary>Verifies a scale of one keeps the place, rounded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_ScaleOfOne_RoundsThePlace()
    {
        var checkedCases = 0;
        Gen.Double[0, LargestPlace].Select(Gen.Double[0, LargestPlace]).Sample(
            place =>
            {
                checkedCases++;
                var position = WaylandDropPositions.Of(place.Item1, place.Item2, 1);
                return position.X == (int)Math.Round(place.Item1) && position.Y == (int)Math.Round(place.Item2);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
