// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the CFF font dictionary selection reader lists, ranges, damaged data and any glyph count.</summary>
public sealed class CffFdSelectFuzzTests
{
    /// <summary>The most glyphs in a generated font.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The most ranges in a generated range selection.</summary>
    private const int MostRanges = 5;

    /// <summary>The most font dictionaries.</summary>
    private const int MostDictionaries = 4;

    /// <summary>The format byte of a list selection.</summary>
    private const byte ListFormat = 0;

    /// <summary>The format byte of a range selection.</summary>
    private const byte RangeFormat = 3;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Verifies a list selection gives each glyph its dictionary, and a dictionary that does not exist gives the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyList_GivesEachGlyphItsDictionaryOrTheFirst()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte[0, MostDictionaries + 1].Array[0, MostGlyphs], Gen.Int[0, MostDictionaries]).Sample(
            (list, dictionaries) =>
            {
                _ = cases.Add();
                byte[] data = [0, ListFormat, .. list];
                var selected = CffFdSelect.Read(data, 1, list.Length, dictionaries);
                var same = selected.Length == list.Length;
                for (var i = 0; i < list.Length && same; i++)
                {
                    same = selected[i] == (list[i] < dictionaries ? list[i] : 0);
                }

                return same;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a range selection gives every glyph the dictionary of the range it falls in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRanges_GiveEachGlyphTheDictionaryOfItsRange()
    {
        var cases = new CaseCount();
        var starts = Gen.Int[0, MostGlyphs].HashSet[0, MostRanges];
        var dictionary = Gen.Byte[0, MostDictionaries];
        Gen.Select(starts, dictionary.Array[MostGlyphs + 1], Gen.Int[0, MostGlyphs], Gen.Int[0, MostDictionaries]).Sample(
            (firsts, owners, glyphCount, dictionaries) =>
            {
                _ = cases.Add();
                int[] ordered = [.. firsts.Order()];
                var bytes = new List<byte> { 0, RangeFormat, (byte)(ordered.Length >> ByteBits), (byte)ordered.Length };
                for (var i = 0; i < ordered.Length; i++)
                {
                    bytes.AddRange([(byte)(ordered[i] >> ByteBits), (byte)ordered[i], owners[i]]);
                }

                bytes.AddRange([(byte)(glyphCount >> ByteBits), (byte)glyphCount]);
                var selected = CffFdSelect.Read(bytes.ToArray(), 1, glyphCount, dictionaries);
                var same = selected.Length == glyphCount;
                for (var glyph = 0; glyph < glyphCount && same; glyph++)
                {
                    var owner = OwnerOf(ordered, owners, glyph, glyphCount);
                    same = selected[glyph] == (owner < dictionaries ? owner : 0);
                }

                return same;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies no offset, damaged data or glyph count gives anything but the right-sized selection, a bad font or an argument refusal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedData_IsReadOrRefused()
    {
        var cases = new CaseCount();
        var valid = Gen.Byte[0, MostDictionaries].Array[0, MostGlyphs].Select(static list => (byte[])[0, ListFormat, .. list]);
        var glyphCounts = Gen.Frequency((FuzzCounts.Common, Gen.Int[0, MostGlyphs]), (FuzzCounts.Rare, Gen.OneOf(-1, int.MinValue, ushort.MaxValue + 1, int.MaxValue)));
        Gen.Select(DamagedBytes.Of(valid), FuzzValues.Int, glyphCounts, Gen.Int[0, MostDictionaries]).Sample(
            (data, offset, glyphCount, dictionaries) =>
            {
                _ = cases.Add();
                try
                {
                    return CffFdSelect.Read(data, offset, glyphCount, dictionaries).Length == glyphCount;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return glyphCount is < 0 or > ushort.MaxValue;
                }
                catch (FontFormatException)
                {
                    return glyphCount is >= 0 and <= ushort.MaxValue;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1));

        await cases.AssertRanAsync();
    }

    /// <summary>Finds the dictionary a glyph belongs to by looking at each range in turn, the plain way.</summary>
    /// <param name="firsts">The first glyph of each range, in order.</param>
    /// <param name="owners">The dictionary of each range.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="glyphCount">The number of glyphs, which ends the last range.</param>
    /// <returns>The dictionary, or zero when no range holds the glyph.</returns>
    private static int OwnerOf(int[] firsts, byte[] owners, int glyph, int glyphCount)
    {
        var owner = 0;
        for (var range = 0; range < firsts.Length; range++)
        {
            var end = range + 1 < firsts.Length ? firsts[range + 1] : glyphCount;
            if (firsts[range] <= glyph && glyph < end)
            {
                owner = owners[range];
            }
        }

        return owner;
    }
}
