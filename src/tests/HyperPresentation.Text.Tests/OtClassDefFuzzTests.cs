// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes class tables of both formats from plain numbers and checks every glyph against the class a plain lookup gives.</summary>
public sealed class OtClassDefFuzzTests
{
    /// <summary>The most bytes before a table.</summary>
    private const int MostPadding = 30;

    /// <summary>The most glyphs in a class array.</summary>
    private const int MostGlyphs = 12;

    /// <summary>The most classes an array names.</summary>
    private const int MostClass = 20;

    /// <summary>Verifies each glyph of a class array has its class, and every glyph outside the array is in class zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ClassArray_GivesEachGlyphItsClass()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, OtTables.MostGlyph], Gen.Int[0, MostClass].Array[0, MostGlyphs], Gen.Int[1, MostPadding], Gen.Int[0, OtTables.MostGlyph]).Sample(
            (first, classes, padding, other) =>
            {
                _ = cases.Add();
                var table = OtTables.ClassesOfArray(first, classes, padding);
                var ok = true;
                for (var i = 0; i < classes.Length; i++)
                {
                    ok &= OtClassDef.ClassOf(table, padding, first + i) == classes[i];
                }

                var inside = other >= first && other - first < classes.Length;
                return ok && OtClassDef.ClassOf(table, padding, other) == (inside ? classes[other - first] : 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies each glyph of a range list has the class of its range, and every glyph between ranges is in class zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ClassRanges_GiveEachGlyphItsClass()
    {
        var cases = new CaseCount();
        Gen.Select(OtTables.Ranges, Gen.Int[1, MostPadding], Gen.Int[0, OtTables.MostGlyph]).Sample(
            (ranges, padding, other) =>
            {
                _ = cases.Add();
                var table = OtTables.ClassesOfRanges(ranges, padding);
                var expected = Array.Find(ranges, range => other >= range.First && other <= range.Last)?.Group ?? 0;
                return OtClassDef.ClassOf(table, padding, other) == expected
                    && Array.TrueForAll(ranges, range => OtClassDef.ClassOf(table, padding, range.First) == range.Group && OtClassDef.ClassOf(table, padding, range.Last) == range.Group);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an offset that is zero, negative or past the table, gives class zero, and so does a format that is neither 1 nor 2.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BadOffsetOrFormat_GivesClassZero()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostClass].Array[1, MostGlyphs], Gen.Int[3, OtTables.MostGlyph], FuzzNumbers.Number, Gen.Int[0, OtTables.MostGlyph]).Sample(
            (classes, format, offset, glyph) =>
            {
                _ = cases.Add();
                var table = OtTables.ClassesOfArray(0, classes, 1);
                byte[] wrongFormat = [.. table];
                wrongFormat[1] = (byte)(format >> 8);
                wrongFormat[2] = (byte)format;
                var outside = offset <= 0 || offset >= table.Length;
                return OtClassDef.ClassOf(wrongFormat, 1, glyph) == 0 && (!outside || OtClassDef.ClassOf(table, offset, glyph) == 0);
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
        var tables = Gen.Select(Gen.Int[0, OtTables.MostGlyph], Gen.Int[0, MostClass].Array[0, MostGlyphs], OtTables.Ranges, Gen.Bool, static (first, classes, ranges, useRanges) =>
            useRanges ? OtTables.ClassesOfRanges(ranges, 1) : OtTables.ClassesOfArray(first, classes, 1));
        Gen.Select(DamagedBytes.Of(tables), Gen.Int[0, OtTables.MostGlyph]).Sample(
            (table, glyph) =>
            {
                _ = cases.Add();
                try
                {
                    return OtClassDef.ClassOf(table, 1, glyph) >= 0;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
