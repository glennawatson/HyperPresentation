// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes arrays of glyph numbers and checks the matcher finds a glyph exactly where the array holds it.</summary>
public sealed class GlyphIdMatcherFuzzTests
{
    /// <summary>The most glyphs in the array.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The most bytes before the array.</summary>
    private const int MostPadding = 12;

    /// <summary>Verifies a glyph matches a position exactly when the array holds it there, and the matcher moved to another array reads that array.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_MatchesOnlyWhereTheArrayHoldsIt()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, OtTables.MostGlyph].Array[1, MostGlyphs], Gen.Int[0, MostPadding], Gen.Int[0, OtTables.MostGlyph], Gen.Int[0, MostGlyphs]).Sample(
            (glyphs, padding, other, pick) =>
            {
                _ = cases.Add();
                var table = OtTables.Pad(padding, OtTables.Words(glyphs));
                var matcher = new GlyphIdMatcher(0).At(padding);
                var position = pick % glyphs.Length;
                return matcher.ArrayOffset == padding && matcher.Matches(table, glyphs[position], position)
                    && matcher.Matches(table, other, position) == (glyphs[position] == other);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
