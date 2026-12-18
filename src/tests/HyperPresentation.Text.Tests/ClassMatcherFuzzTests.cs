// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes an array of classes and a class table, and checks the matcher finds a glyph exactly where its class is the array's class.</summary>
public sealed class ClassMatcherFuzzTests
{
    /// <summary>The most positions in the array.</summary>
    private const int MostPositions = 8;

    /// <summary>The most classes.</summary>
    private const int MostClass = 6;

    /// <summary>The most glyphs the class array holds.</summary>
    private const int MostGlyphs = 12;

    /// <summary>The largest glyph asked about, which is past the end of the class array.</summary>
    private const int LargestGlyph = 14;

    /// <summary>The array offset a matcher is moved to.</summary>
    private const int Moved = 6;

    /// <summary>Verifies a glyph matches a position exactly when the glyph's class is the class the array holds there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_MatchesOnlyWhenItsClassIsTheArraysClass()
    {
        var cases = new CaseCount();
        var wanted = Gen.Int[0, MostClass].Array[1, MostPositions];
        Gen.Select(wanted, Gen.Int[0, MostClass].Array[1, MostGlyphs], Gen.Int[0, LargestGlyph], Gen.Int[0, MostPositions]).Sample(
            (positions, classes, glyph, pick) =>
            {
                _ = cases.Add();
                var arrayBytes = OtTables.Words(positions);
                byte[] table = [.. arrayBytes, .. OtTables.ClassesOfArray(0, classes, 0)];
                var matcher = new ClassMatcher(arrayBytes.Length, 0);
                var position = pick % positions.Length;
                var glyphClass = glyph < classes.Length ? classes[glyph] : 0;
                return matcher.Matches(table, glyph, position) == (glyphClass == positions[position])
                    && matcher.At(0) == matcher && matcher.At(Moved).ClassDef == arrayBytes.Length && matcher.At(Moved).ArrayOffset == Moved;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
