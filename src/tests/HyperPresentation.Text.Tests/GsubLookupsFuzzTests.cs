// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes substitution lookups from plain numbers, runs them over any run of glyphs, and checks the result against a plain dictionary.</summary>
public sealed class GsubLookupsFuzzTests
{
    /// <summary>The largest glyph in a run or a coverage.</summary>
    private const int LargestGlyph = 12;

    /// <summary>The most glyphs in a coverage.</summary>
    private const int MostCovered = 5;

    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The most glyphs a multiple substitution makes from one.</summary>
    private const int MostMade = 3;

    /// <summary>The largest delta.</summary>
    private const int LargestDelta = 40;

    /// <summary>The first glyph of the glyphs substitutions make, kept apart from the glyphs of a run so a result is never run again.</summary>
    private const int FirstMade = 100;

    /// <summary>The generator of the sorted glyphs of a coverage.</summary>
    private static readonly Gen<int[]> Covered = Gen.Int[1, LargestGlyph].HashSet[1, MostCovered].Select(static set => set.Order().ToArray());

    /// <summary>The generator of a run.</summary>
    private static readonly Gen<int[]> Runs = Gen.Int[0, LargestGlyph].Array[0, MostGlyphs];

    /// <summary>Verifies a single substitution by a delta moves each covered glyph by the delta, wrapping at 16 bits, and leaves every other glyph alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SingleSubstitutionByDelta_MovesOnlyCoveredGlyphs()
    {
        var cases = new CaseCount();
        Gen.Select(Covered, Gen.Int[-LargestDelta, LargestDelta], Runs).Sample(
            (covered, delta, run) =>
            {
                _ = cases.Add();
                var table = LayoutHarness.Table($"1 0 1 {{ 1 cov:{string.Join(',', covered)} {delta} }}");
                var expected = run.Select(glyph => Array.IndexOf(covered, glyph) >= 0 ? (glyph + delta) & ushort.MaxValue : glyph);
                return LayoutHarness.SubstituteOne(table, string.Join(' ', run), 0, 1) == string.Join(' ', expected);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a single substitution by an array gives each covered glyph the glyph at its place in the coverage.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SingleSubstitutionByArray_GivesEachCoveredGlyphItsEntry()
    {
        var cases = new CaseCount();
        Gen.Select(Covered, Gen.Int[FirstMade, FirstMade + LargestGlyph].Array[MostCovered], Runs).Sample(
            (covered, made, run) =>
            {
                _ = cases.Add();
                var table = LayoutHarness.Table($"1 0 1 {{ 2 cov:{string.Join(',', covered)} {covered.Length} {string.Join(' ', made.Take(covered.Length))} }}");
                var expected = run.Select(glyph => Array.IndexOf(covered, glyph) is var place and >= 0 ? made[place] : glyph);
                return LayoutHarness.SubstituteOne(table, string.Join(' ', run), 0, 1) == string.Join(' ', expected);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a multiple substitution replaces each covered glyph by its sequence, which may be empty, and leaves every other glyph alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MultipleSubstitution_ReplacesEachCoveredGlyphByItsSequence()
    {
        var cases = new CaseCount();
        var sequence = Gen.Int[FirstMade, FirstMade + LargestGlyph].Array[0, MostMade];
        Gen.Select(Covered, sequence.Array[MostCovered], Runs).Sample(
            (covered, sequences, run) =>
            {
                _ = cases.Add();
                var rows = string.Join(' ', sequences.Take(covered.Length).Select(static row => $"{{ {row.Length} {string.Join(' ', row)} }}"));
                var table = LayoutHarness.Table($"2 0 1 {{ 1 cov:{string.Join(',', covered)} {covered.Length} {rows} }}");
                var expected = run.SelectMany(glyph => Array.IndexOf(covered, glyph) is var place and >= 0 ? sequences[place] : [glyph]);
                return LayoutHarness.SubstituteOne(table, string.Join(' ', run), 0, 1) == string.Join(' ', expected);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the ligature identifiers count up from the state they are given, one at a time, and the last one an int holds is refused with the format exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LigatureIds_CountUpAndRefuseTheLast()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, int.MaxValue], Gen.Int[1, MostGlyphs]).Sample(
            (start, steps) =>
            {
                _ = cases.Add();
                var state = start;
                try
                {
                    for (var i = 0; i < steps; i++)
                    {
                        _ = GsubLookups.NextLigatureId(ref state);
                    }

                    return state == start + steps;
                }
                catch (FontFormatException)
                {
                    return start + (long)steps > int.MaxValue;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
