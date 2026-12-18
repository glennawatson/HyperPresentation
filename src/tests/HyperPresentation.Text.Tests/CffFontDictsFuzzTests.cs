// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the font dictionaries of a CFF font any private dictionaries and matrix.</summary>
public sealed class CffFontDictsFuzzTests
{
    /// <summary>The most private dictionaries.</summary>
    private const int MostPrivates = 4;

    /// <summary>Verifies the set keeps the very array and matrix it was made with and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDictionaries_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var privates = Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (defaultWidth, nominalWidth) => new CffPrivate(default, defaultWidth, nominalWidth)).Array[0, MostPrivates];
        var matrix = Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (scale, shift) => new FontMatrix(scale, 0, 0, scale, shift, 0)).Nullable();
        Gen.Select(privates, matrix).Sample(
            (array, scale) =>
            {
                _ = cases.Add();
                var set = new CffFontDicts(array, scale);
                var copy = new CffFontDicts(array, scale);
                var (deconstructedArray, deconstructedMatrix) = set;
                return ReferenceEquals(set.Privates, array) && set.Matrix == scale
                    && ReferenceEquals(deconstructedArray, array) && deconstructedMatrix == scale
                    && set == copy && set.GetHashCode() == copy.GetHashCode()
                    && set != set with { Matrix = scale is null ? FontMatrix.Identity : null };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
