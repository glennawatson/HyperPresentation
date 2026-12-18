// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Khmer reordering any run of Khmer and other characters, and checks it only moves glyphs inside their syllables.</summary>
public sealed class KhmerShaperFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 16;

    /// <summary>The pre-base vowel signs.</summary>
    private const int FirstPreVowel = 0x17C1;

    /// <summary>The coeng.</summary>
    private const int Coeng = 0x17D2;

    /// <summary>The first consonant.</summary>
    private const int FirstConsonant = 0x1780;

    /// <summary>The last base character.</summary>
    private const int LastBase = 0x17B3;

    /// <summary>The last dependent sign.</summary>
    private const int LastSign = 0x17D3;

    /// <summary>The characters a coeng and the consonant it takes make.</summary>
    private const int CoengPair = 2;

    /// <summary>The sign that is part of a syllable though it lies outside the signs block.</summary>
    private const int Atthacan = 0x17DD;

    /// <summary>The zero width joiner.</summary>
    private const int ZeroWidthJoiner = 0x200D;

    /// <summary>The zero width non-joiner.</summary>
    private const int ZeroWidthNonJoiner = 0x200C;

    /// <summary>The characters a run is made of, weighted toward the ones that start, stack and reorder syllables.</summary>
    private static readonly Gen<int> Characters = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[FirstConsonant, LastBase]),
        (FuzzCounts.Common, Gen.Const(Coeng)),
        (FuzzCounts.Common, Gen.Int[FirstPreVowel, FirstPreVowel + 2]),
        (FuzzCounts.Common, Gen.Int[LastBase + 1, LastSign]),
        (FuzzCounts.Rare, Gen.Int['a', 'z']));

    /// <summary>Verifies the vowels that split in two give the pre-base vowel first and themselves second, and every other number gives the same shape and a refusal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_SplitsOnlyIfItIsATwoPartVowel()
    {
        var cases = new CaseCount();
        int[] splitting = [0x17BE, 0x17BF, 0x17C0, 0x17C4, 0x17C5];
        var splitters = Gen.Int[0, splitting.Length - 1].Select(pick => splitting[pick]);
        Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Common, splitters), (FuzzCounts.Rare, EnumValues.NotCodePoints)).Sample(
            number =>
            {
                _ = cases.Add();
                var split = KhmerShaper.TrySplitVowel(number, out var first, out var second);
                return split == (Array.IndexOf(splitting, number) >= 0) && first == FirstPreVowel && second == number;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies reordering keeps every glyph exactly once, moves none out of its syllable, only adds mask bits, and leaves characters outside syllables where they were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_IsReorderedOnlyInsideItsSyllables()
    {
        var cases = new CaseCount();
        Characters.Array[0, MostCharacters].Sample(
            run =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(run.Length);
                for (var i = 0; i < run.Length; i++)
                {
                    buffer.Add(new(run[i], i, run[i]));
                }

                KhmerShaper.Reorder(buffer);
                var seen = new bool[run.Length];
                var ok = buffer.Count == run.Length;
                foreach (var record in buffer.Items)
                {
                    ok &= (uint)record.Cluster < (uint)run.Length && !seen[record.Cluster] && record.CodePoint == run[record.Cluster] && (record.Mask & ShapeMasks.Global) == ShapeMasks.Global;
                    seen[Math.Clamp(record.Cluster, 0, run.Length - 1)] = true;
                }

                return ok && StayInTheirSyllable(run, buffer);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Finds the end of the syllable that starts at a place: a base consonant, then signs, with a coeng taking the consonant after it.</summary>
    /// <param name="run">The characters.</param>
    /// <param name="start">The start of the syllable.</param>
    /// <returns>The index after its last character.</returns>
    private static int SyllableEnd(int[] run, int start)
    {
        var end = start + 1;
        if (run[start] is < FirstConsonant or > LastBase)
        {
            return end;
        }

        while (end < run.Length && run[end] is > LastBase and <= LastSign or Atthacan or ZeroWidthJoiner or ZeroWidthNonJoiner)
        {
            end += CoengLength(run, end);
        }

        return end;
    }

    /// <summary>Gets how many characters a sign takes: a coeng takes the consonant after it, and anything else takes itself.</summary>
    /// <param name="run">The characters.</param>
    /// <param name="at">The place of the sign.</param>
    /// <returns>The number of characters.</returns>
    private static int CoengLength(int[] run, int at)
    {
        var takesNext = run[at] == Coeng && at + 1 < run.Length && run[at + 1] is >= FirstConsonant and <= LastBase;
        return takesNext ? CoengPair : 1;
    }

    /// <summary>Determines whether every glyph is still in the syllable it started in, found by a plain scan.</summary>
    /// <param name="run">The characters before reordering.</param>
    /// <param name="buffer">The buffer after reordering.</param>
    /// <returns><see langword="true"/> when no glyph left its syllable.</returns>
    private static bool StayInTheirSyllable(int[] run, GlyphBuffer buffer)
    {
        var start = 0;
        while (start < run.Length)
        {
            var end = SyllableEnd(run, start);
            for (var i = start; i < end; i++)
            {
                if (buffer.Items[i].Cluster < start || buffer.Items[i].Cluster >= end)
                {
                    return false;
                }
            }

            start = end;
        }

        return true;
    }
}
