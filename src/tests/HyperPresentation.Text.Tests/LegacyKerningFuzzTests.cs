// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes kern tables pair by pair and checks the kerning of any run of glyphs against a plain sum.</summary>
public sealed class LegacyKerningFuzzTests
{
    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The largest glyph number, kept small so pairs are hit.</summary>
    private const int LargestGlyph = 5;

    /// <summary>The most pairs in a subtable.</summary>
    private const int MostPairs = 12;

    /// <summary>The most subtables in a table.</summary>
    private const int MostSubtables = 3;

    /// <summary>The size of the header of the table.</summary>
    private const int TableHeader = 4;

    /// <summary>The size of the header of a subtable.</summary>
    private const int SubtableHeader = 14;

    /// <summary>The size of one pair.</summary>
    private const int PairSize = 6;

    /// <summary>The largest kerning value.</summary>
    private const int LargestValue = 200;

    /// <summary>The coverage of a horizontal subtable of the first format.</summary>
    private const int HorizontalCoverage = 1;

    /// <summary>The coverage bits that make a subtable not apply, besides the format: vertical, minimum and cross stream.</summary>
    private static readonly int[] OtherCoverages = [0, 3, 5, 0x0101];

    /// <summary>The generator of the pairs of a subtable, with no pair twice.</summary>
    private static readonly Gen<Pair[]> Pairs = Gen
        .Select(Gen.Int[0, LargestGlyph], Gen.Int[0, LargestGlyph], Gen.Int[-LargestValue, LargestValue], static (left, right, value) => new Pair(left, right, value))
        .Array[0, MostPairs]
        .Select(Distinct);

    /// <summary>Verifies each advance gains the sum, over the horizontal subtables, of the value of the pair it starts, and the last glyph gains nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_GainsTheSumOfItsPairValues()
    {
        var cases = new CaseCount();
        var other = Gen.Int[0, OtherCoverages.Length - 1];
        var subtable = Gen.Select(Pairs, Gen.Bool, other, static (pairs, horizontal, pick) => new Subtable(pairs, horizontal ? HorizontalCoverage : OtherCoverages[pick]));
        Gen.Select(subtable.Array[0, MostSubtables], Gen.Int[0, LargestGlyph].Array[0, MostGlyphs]).Sample(
            (subtables, glyphs) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(glyphs.Length);
                foreach (var glyph in glyphs)
                {
                    buffer.Add(new(glyph, 0, glyph));
                }

                buffer.BeginPositions();
                LegacyKerning.Apply(Build(subtables), buffer);
                for (var i = 0; i < glyphs.Length; i++)
                {
                    if (buffer.Positions[i].XAdvance != Expected(subtables, glyphs, i))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table damaged at any bytes, or cut short, is applied or refused with the format exception, and never anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedTable_IsAppliedOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        var subtable = Gen.Select(Pairs, static pairs => new Subtable(pairs, HorizontalCoverage));
        var tables = subtable.Array[0, MostSubtables].Select(Build);
        Gen.Select(DamagedBytes.Of(tables), Gen.Int[0, LargestGlyph].Array[0, MostGlyphs]).Sample(
            (kern, glyphs) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(glyphs.Length);
                foreach (var glyph in glyphs)
                {
                    buffer.Add(new(glyph, 0, glyph));
                }

                buffer.BeginPositions();
                try
                {
                    LegacyKerning.Apply(kern, buffer);
                    return true;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Keeps the first of the pairs that share glyphs, and puts the pairs in the order kern tables need: by left glyph, then by right.</summary>
    /// <param name="pairs">The pairs.</param>
    /// <returns>The distinct pairs in order.</returns>
    private static Pair[] Distinct(Pair[] pairs) =>
        [.. pairs.GroupBy(static pair => pair with { Value = 0 }).Select(static group => group.First()).OrderBy(static pair => pair.Left).ThenBy(static pair => pair.Right)];

    /// <summary>Works out the advance a glyph of a run gains the plain way.</summary>
    /// <param name="subtables">The subtables.</param>
    /// <param name="glyphs">The run.</param>
    /// <param name="at">The place of the glyph.</param>
    /// <returns>The kerning.</returns>
    private static int Expected(Subtable[] subtables, int[] glyphs, int at)
    {
        if (at + 1 >= glyphs.Length)
        {
            return 0;
        }

        var sum = 0;
        foreach (var subtable in subtables.Where(static subtable => subtable.Coverage == HorizontalCoverage))
        {
            sum += Array.Find(subtable.Pairs, pair => pair.Left == glyphs[at] && pair.Right == glyphs[at + 1])?.Value ?? 0;
        }

        return sum;
    }

    /// <summary>Writes a kern table of subtables.</summary>
    /// <param name="subtables">The subtables.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Build(Subtable[] subtables)
    {
        var bytes = new List<byte>(OtTables.Words([0, subtables.Length]));
        foreach (var subtable in subtables)
        {
            var length = SubtableHeader + (subtable.Pairs.Length * PairSize);
            bytes.AddRange(OtTables.Words([0, length, subtable.Coverage, subtable.Pairs.Length, 0, 0, 0]));
            foreach (var pair in subtable.Pairs)
            {
                var record = new byte[PairSize];
                BinaryPrimitives.WriteUInt16BigEndian(record, (ushort)pair.Left);
                BinaryPrimitives.WriteUInt16BigEndian(record.AsSpan(sizeof(ushort)), (ushort)pair.Right);
                BinaryPrimitives.WriteInt16BigEndian(record.AsSpan(sizeof(uint)), (short)pair.Value);
                bytes.AddRange(record);
            }
        }

        return TableHeader > bytes.Count ? [] : [.. bytes];
    }

    /// <summary>One kerning pair.</summary>
    /// <param name="Left">The left glyph.</param>
    /// <param name="Right">The right glyph.</param>
    /// <param name="Value">The value added to the advance of the left glyph.</param>
    private sealed record Pair(int Left, int Right, int Value);

    /// <summary>One subtable of a kern table.</summary>
    /// <param name="Pairs">The pairs, in order.</param>
    /// <param name="Coverage">The coverage word.</param>
    private sealed record Subtable(Pair[] Pairs, int Coverage);
}
