// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes coverage tables of both formats from plain numbers and checks every glyph against the index a plain count gives.</summary>
public sealed class OtCoverageFuzzTests
{
    /// <summary>The most bytes before a table.</summary>
    private const int MostPadding = 30;

    /// <summary>The most glyphs in a glyph list.</summary>
    private const int MostGlyphs = 12;

    /// <summary>Verifies each glyph of a glyph list has the index of its place in the sorted list, and every other glyph is not covered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task GlyphList_GivesEachGlyphItsPlace()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, OtTables.MostGlyph].HashSet[0, MostGlyphs], Gen.Int[1, MostPadding], Gen.Int[0, OtTables.MostGlyph]).Sample(
            (set, padding, other) =>
            {
                _ = cases.Add();
                int[] glyphs = [.. set.Order()];
                var table = OtTables.CoverageOfGlyphs(glyphs, padding);
                var ok = true;
                for (var i = 0; i < glyphs.Length; i++)
                {
                    ok &= OtCoverage.IndexOf(table, padding, glyphs[i]) == i;
                }

                return ok && OtCoverage.IndexOf(table, padding, other) == Array.IndexOf(glyphs, other);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies each glyph of a range list has the index its range starts at plus its place in the range, and a glyph between ranges is not covered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RangeList_GivesEachGlyphItsPlace()
    {
        var cases = new CaseCount();
        Gen.Select(OtTables.Ranges, Gen.Int[1, MostPadding], Gen.Int[0, OtTables.MostGlyph]).Sample(
            (ranges, padding, other) =>
            {
                _ = cases.Add();
                var table = OtTables.CoverageOfRanges(ranges, padding);
                return OtCoverage.IndexOf(table, padding, other) == Expected(ranges, other)
                    && Array.TrueForAll(ranges, range => OtCoverage.IndexOf(table, padding, range.First) == Expected(ranges, range.First)
                        && OtCoverage.IndexOf(table, padding, range.Last) == Expected(ranges, range.Last));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an offset that is zero, negative or past the table, and a format number that is neither 1 nor 2, cover nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BadOffsetOrFormat_CoversNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, OtTables.MostGlyph].HashSet[1, MostGlyphs], Gen.Int[3, OtTables.MostGlyph], FuzzNumbers.Number, Gen.Int[0, OtTables.MostGlyph]).Sample(
            (set, format, offset, glyph) =>
            {
                _ = cases.Add();
                var table = OtTables.CoverageOfGlyphs([.. set.Order()], 1);
                byte[] wrongFormat = [.. table];
                wrongFormat[1] = (byte)(format >> 8);
                wrongFormat[2] = (byte)format;
                var outside = offset <= 0 || offset >= table.Length;
                return OtCoverage.IndexOf(wrongFormat, 1, glyph) == -1 && (!outside || OtCoverage.IndexOf(table, offset, glyph) == -1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table damaged at any bytes, or cut short, is read or refused with the format exception, and never anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DamagedTable_IsReadOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        var damaged = DamagedBytes.Of(Gen.Select(Gen.Int[0, OtTables.MostGlyph].HashSet[1, MostGlyphs], OtTables.Ranges, Gen.Bool, static (set, ranges, useRanges) =>
            useRanges ? OtTables.CoverageOfRanges(ranges, 1) : OtTables.CoverageOfGlyphs([.. set.Order()], 1)));
        Gen.Select(damaged, Gen.Int[0, OtTables.MostGlyph]).Sample(
            (table, glyph) =>
            {
                _ = cases.Add();
                try
                {
                    return OtCoverage.IndexOf(table, 1, glyph) >= -1;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Works out the index of a glyph in some ranges the plain way, by counting.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The index, or -1.</returns>
    private static int Expected(OtTables.GlyphRange[] ranges, int glyph)
    {
        var index = 0;
        foreach (var range in ranges)
        {
            if (glyph >= range.First && glyph <= range.Last)
            {
                return index + glyph - range.First;
            }

            index += range.Last - range.First + 1;
        }

        return -1;
    }
}
