// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes an array of offsets to coverage tables and checks the matcher finds a glyph exactly where that position's coverage holds it.</summary>
public sealed class CoverageMatcherFuzzTests
{
    /// <summary>The most positions in the array.</summary>
    private const int MostPositions = 5;

    /// <summary>The most glyphs in one coverage table.</summary>
    private const int MostGlyphs = 6;

    /// <summary>The largest glyph a coverage table holds.</summary>
    private const int LargestGlyph = 30;

    /// <summary>Verifies a glyph matches a position exactly when the coverage table of that position holds it, whatever base the offsets count from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_MatchesOnlyWhenThePositionsCoverageHoldsIt()
    {
        var cases = new CaseCount();
        var coverage = Gen.Int[0, LargestGlyph].HashSet[0, MostGlyphs].Select(static set => set.Order().ToArray());
        Gen.Select(coverage.Array[1, MostPositions], Gen.Int[1, LargestGlyph], Gen.Int[0, MostPositions], Gen.Int[0, MostPositions]).Sample(
            (sets, glyph, pick, padding) =>
            {
                _ = cases.Add();
                var arrayBytes = sets.Length * sizeof(ushort);
                var offsets = new int[sets.Length];
                var tables = new List<byte>();
                for (var i = 0; i < sets.Length; i++)
                {
                    offsets[i] = arrayBytes + tables.Count + 1;
                    tables.AddRange(OtTables.CoverageOfGlyphs(sets[i], 0));
                }

                byte[] table = [.. OtTables.Words([.. offsets.Select(static offset => offset - 1)]), 0, .. tables];
                var matcher = new CoverageMatcher(1, 0);
                var position = pick % sets.Length;
                return matcher.Matches(table, glyph, position) == (Array.IndexOf(sets[position], glyph) >= 0)
                    && matcher.At(padding).Base == 1 && matcher.At(padding).ArrayOffset == padding;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
