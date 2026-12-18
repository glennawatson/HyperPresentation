// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives font places any three folder names.</summary>
public sealed class FontPlacesFuzzTests
{
    /// <summary>Verifies the places keep their three folders and are compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFolders_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, FuzzNumbers.Word, FuzzNumbers.Word).Sample(
            (home, system, local) =>
            {
                _ = cases.Add();
                var places = new FontPlaces(home, system, local);
                var copy = new FontPlaces(new(home.AsSpan()), system, local);
                var (deconstructedHome, deconstructedSystem, deconstructedLocal) = places;
                return places.Home == home && places.SystemFonts == system && places.LocalData == local
                    && deconstructedHome == home && deconstructedSystem == system && deconstructedLocal == local
                    && places == copy && places.GetHashCode() == copy.GetHashCode()
                    && places != places with { LocalData = $"{local}x" };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of places follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPlaces_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Word, FuzzNumbers.Word, FuzzNumbers.Word, static (home, system, local) => new FontPlaces(home, system, local)).Equality();

        await Assert.That(new FontPlaces("a", "b", "c")).IsEqualTo(new("a", "b", "c"));
    }
}
