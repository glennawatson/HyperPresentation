// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Indic character data any number, and every letter of every Indic block.</summary>
public sealed class IndicDataFuzzTests
{
    /// <summary>The first code point of the Indic blocks.</summary>
    private const int FirstIndic = 0x0900;

    /// <summary>The last code point of the Indic blocks.</summary>
    private const int LastIndic = 0x0D7F;

    /// <summary>The size of one Indic block.</summary>
    private const int BlockSize = 0x80;

    /// <summary>The first consonant of a block.</summary>
    private const int FirstConsonant = 0x15;

    /// <summary>The last consonant of a block.</summary>
    private const int LastConsonant = 0x39;

    /// <summary>The virama of a block.</summary>
    private const int Virama = 0x4D;

    /// <summary>The ra of a block.</summary>
    private const int Ra = 0x30;

    /// <summary>The vowel signs the standard splits in two: the sign, then its parts.</summary>
    private static readonly int[][] Splits =
    [
        [0x09CB, 0x09C7, 0x09BE], [0x09CC, 0x09C7, 0x09D7], [0x0B4B, 0x0B47, 0x0B3E], [0x0B4C, 0x0B47, 0x0B57], [0x0BCA, 0x0BC6, 0x0BBE],
        [0x0BCB, 0x0BC7, 0x0BBE], [0x0BCC, 0x0BC6, 0x0BD7], [0x0D4A, 0x0D46, 0x0D3E], [0x0D4B, 0x0D47, 0x0D3E], [0x0D4C, 0x0D46, 0x0D57],
        [0x0DDA, 0x0DD9, 0x0DCA], [0x0DDC, 0x0DD9, 0x0DCF], [0x0DDD, 0x0DDC, 0x0DCA], [0x0DDE, 0x0DD9, 0x0DDF],
    ];

    /// <summary>Verifies the consonants and viramas sit at the same place in every block, the joiners are found anywhere, and code points outside the blocks are other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_HasTheCategoryOfItsPlaceInItsBlock()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, ((LastIndic - FirstIndic + 1) / BlockSize) - 1], Gen.Int[FirstConsonant, LastConsonant], EnumValues.CodePoints).Sample(
            (block, consonant, number) =>
            {
                _ = cases.Add();
                var start = FirstIndic + (block * BlockSize);
                var outside = number is < FirstIndic or > LastIndic && number is not (0x200C or 0x200D);
                return IndicData.CategoryOf(start + consonant) == IndicCategory.Consonant
                    && IndicData.CategoryOf(start + Virama) == IndicCategory.Halant
                    && IndicData.CategoryOf(0x200D) == IndicCategory.Joiner && IndicData.CategoryOf(0x200C) == IndicCategory.NonJoiner
                    && (!outside || IndicData.CategoryOf(number) == IndicCategory.Other);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the ra, first-consonant and subjoining checks agree with the places the standard gives them, for any number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_IsRaOrSubjoiningOnlyAtItsPlace()
    {
        var cases = new CaseCount();
        Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Common, Gen.Int[FirstIndic, LastIndic]), (FuzzCounts.Rare, EnumValues.NotCodePoints)).Sample(
            number =>
            {
                _ = cases.Add();
                var offset = number & (BlockSize - 1);
                var block = number & ~(BlockSize - 1);
                return IndicData.IsRa(number) == (number is >= FirstIndic and <= LastIndic && offset == Ra)
                    && IndicData.BaseIsFirstConsonant(number) == (block is 0x0C00 or 0x0C80)
                    && IndicData.IsSubjoiningConsonant(number) == (offset == Ra || (block == 0x0980 && offset == 0x2F));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a two-part vowel sign splits into the parts the standard names, and any other number does not split.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_SplitsOnlyIfItIsATwoPartVowelSign()
    {
        var cases = new CaseCount();
        var signs = Gen.Int[0, Splits.Length - 1].Select(static pick => Splits[pick][0]);
        Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Common, signs), (FuzzCounts.Rare, EnumValues.NotCodePoints)).Sample(
            number =>
            {
                _ = cases.Add();
                var split = IndicData.TrySplitVowelSign(number, out var first, out var second);
                var known = Array.Find(Splits, sign => sign[0] == number);
                return known is null ? !split && first == 0 && second == 0 : split && first == known[1] && second == known[2];
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
