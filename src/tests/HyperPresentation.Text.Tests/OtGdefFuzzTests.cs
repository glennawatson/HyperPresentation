// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes definition tables byte by byte, in versions 1.0 and 1.2, and checks every glyph against what was written.</summary>
public sealed class OtGdefFuzzTests
{
    /// <summary>The most mark sets.</summary>
    private const int MostSets = 4;

    /// <summary>The most glyphs in a mark set.</summary>
    private const int MostSetGlyphs = 6;

    /// <summary>The largest glyph a mark set holds.</summary>
    private const int LargestGlyph = 40;

    /// <summary>The size of the header of version 1.0.</summary>
    private const int Version10Size = 12;

    /// <summary>The size of the header of version 1.2.</summary>
    private const int Version12Size = 14;

    /// <summary>The minor version that has mark sets.</summary>
    private const int MarkSetsMinor = 2;

    /// <summary>The size of the format and count that start a mark glyph sets table.</summary>
    private const int SetsHeader = 4;

    /// <summary>Verifies the glyph class and the mark attachment class of any glyph are the classes written, and the table says whether it has glyph classes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_HasTheClassesWritten()
    {
        var cases = new CaseCount();
        Gen.Select(OtTables.Ranges, OtTables.Ranges, Gen.Bool, Gen.Int[0, OtTables.MostGlyph]).Sample(
            (glyphRanges, attachRanges, withSets, glyph) =>
            {
                _ = cases.Add();
                var gdef = new OtGdef(Build(glyphRanges, attachRanges, [], withSets));
                return gdef.GlyphClass(glyph) == GroupOf(glyphRanges, glyph) && gdef.MarkAttachClass(glyph) == GroupOf(attachRanges, glyph)
                    && gdef.HasGlyphClasses == (glyphRanges.Length > 0) && Array.TrueForAll(glyphRanges, range => gdef.GlyphClass(range.First) == range.Group);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a glyph is in a mark set exactly when that set's coverage holds it, and a set number outside the sets, or any set in a version 1.0 table, holds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_IsInAMarkSetOnlyIfTheSetHoldsIt()
    {
        var cases = new CaseCount();
        var sets = Gen.Int[0, LargestGlyph].HashSet[0, MostSetGlyphs].Select(static set => set.Order().ToArray()).Array[0, MostSets];
        Gen.Select(sets, Gen.Int[0, MostSets + 1], Gen.Int[0, LargestGlyph], Gen.Int[int.MinValue, 0]).Sample(
            (markSets, index, glyph, negative) =>
            {
                _ = cases.Add();
                var withSets = new OtGdef(Build([], [], markSets, true));
                var without = new OtGdef(Build([], [], markSets, false));
                var expected = index < markSets.Length && Array.IndexOf(markSets[index], glyph) >= 0;
                return withSets.IsInMarkSet(index, glyph) == expected && !without.IsInMarkSet(index, glyph) && !withSets.IsInMarkSet(negative - 1, glyph);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies data too short to be a table, and the empty table, have no classes and no mark sets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShortData_HasNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, Version10Size - 1], Gen.Int[0, OtTables.MostGlyph], FuzzNumbers.Number).Sample(
            (data, glyph, index) =>
            {
                _ = cases.Add();
                var gdef = new OtGdef(data);
                return !gdef.HasGlyphClasses && gdef.GlyphClass(glyph) == 0 && gdef.MarkAttachClass(glyph) == 0 && !gdef.IsInMarkSet(index, glyph);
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
        var sets = Gen.Int[0, LargestGlyph].HashSet[0, MostSetGlyphs];
        var tables = Gen.Select(OtTables.Ranges, OtTables.Ranges, sets, static (glyphs, attach, set) => Build(glyphs, attach, [set.Order().ToArray()], true));
        Gen.Select(DamagedBytes.Of(tables), Gen.Int[0, OtTables.MostGlyph], Gen.Int[0, MostSets]).Sample(
            (data, glyph, index) =>
            {
                _ = cases.Add();
                try
                {
                    var gdef = new OtGdef(data);
                    return gdef.GlyphClass(glyph) >= 0 && gdef.MarkAttachClass(glyph) >= 0 && (gdef.IsInMarkSet(index, glyph) || !gdef.IsInMarkSet(index, glyph));
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Finds the group of the range a glyph is in, or zero.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The group.</returns>
    private static int GroupOf(OtTables.GlyphRange[] ranges, int glyph) => Array.Find(ranges, range => glyph >= range.First && glyph <= range.Last)?.Group ?? 0;

    /// <summary>Writes a definition table.</summary>
    /// <param name="glyphRanges">The glyph class ranges; none leaves the glyph classes out.</param>
    /// <param name="attachRanges">The mark attachment class ranges; none leaves them out.</param>
    /// <param name="markSets">The glyphs of each mark set.</param>
    /// <param name="version12">Whether the table is version 1.2, which holds mark sets, instead of 1.0.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Build(OtTables.GlyphRange[] glyphRanges, OtTables.GlyphRange[] attachRanges, int[][] markSets, bool version12)
    {
        var header = version12 ? Version12Size : Version10Size;
        var glyphClasses = glyphRanges.Length == 0 ? [] : OtTables.ClassesOfRanges(glyphRanges, 0);
        var attachClasses = attachRanges.Length == 0 ? [] : OtTables.ClassesOfRanges(attachRanges, 0);
        var glyphOffset = glyphClasses.Length == 0 ? 0 : header;
        var attachOffset = attachClasses.Length == 0 ? 0 : header + glyphClasses.Length;
        var setsOffset = header + glyphClasses.Length + attachClasses.Length;
        var setsTable = MarkSetsTable(markSets);
        var words = new List<int> { 1, version12 ? MarkSetsMinor : 0, glyphOffset, 0, 0, attachOffset };
        if (version12)
        {
            words.Add(markSets.Length == 0 ? 0 : setsOffset);
        }

        return [.. OtTables.Words([.. words]), .. glyphClasses, .. attachClasses, .. setsTable];
    }

    /// <summary>Writes a mark glyph sets table: a format, a count, an offset for each set, then each set's coverage.</summary>
    /// <param name="markSets">The glyphs of each set.</param>
    /// <returns>The bytes; empty when there are no sets.</returns>
    private static byte[] MarkSetsTable(int[][] markSets)
    {
        if (markSets.Length == 0)
        {
            return [];
        }

        var headerSize = SetsHeader + (markSets.Length * sizeof(uint));
        var table = new List<byte>(OtTables.Words([1, markSets.Length]));
        var coverages = new List<byte>();
        foreach (var set in markSets)
        {
            var offset = new byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32BigEndian(offset, (uint)(headerSize + coverages.Count));
            table.AddRange(offset);
            coverages.AddRange(OtTables.CoverageOfGlyphs(set, 0));
        }

        table.AddRange(coverages);
        return [.. table];
    }
}
