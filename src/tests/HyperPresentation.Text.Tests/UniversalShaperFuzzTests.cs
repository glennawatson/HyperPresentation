// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Sinhala reordering any run of Sinhala and other characters, and checks it only moves glyphs inside their syllables and puts the pre-base vowel signs first.</summary>
public sealed class UniversalShaperFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 16;

    /// <summary>The first Sinhala consonant.</summary>
    private const int FirstConsonant = 0x0D9A;

    /// <summary>The last Sinhala consonant.</summary>
    private const int LastConsonant = 0x0DC6;

    /// <summary>The first independent vowel.</summary>
    private const int FirstVowel = 0x0D85;

    /// <summary>The last independent vowel.</summary>
    private const int LastVowel = 0x0D96;

    /// <summary>The virama.</summary>
    private const int Virama = 0x0DCA;

    /// <summary>The first vowel sign.</summary>
    private const int FirstVowelSign = 0x0DCF;

    /// <summary>The last vowel sign.</summary>
    private const int LastVowelSign = 0x0DDF;

    /// <summary>The first sign after the base.</summary>
    private const int FirstSign = 0x0D81;

    /// <summary>The last sign after the base.</summary>
    private const int LastSign = 0x0D83;

    /// <summary>The vowel sign kombuva, written before the consonant.</summary>
    private const int Kombuva = 0x0DD9;

    /// <summary>The vowel sign kombu deka, written before the consonant.</summary>
    private const int KombuDeka = 0x0DDB;

    /// <summary>The zero width joiner.</summary>
    private const int ZeroWidthJoiner = 0x200D;

    /// <summary>The zero width non-joiner.</summary>
    private const int ZeroWidthNonJoiner = 0x200C;

    /// <summary>The first of the two extra signs.</summary>
    private const int FirstExtra = 0x0DF2;

    /// <summary>The second of the two extra signs.</summary>
    private const int SecondExtra = 0x0DF3;

    /// <summary>The characters a run is made of, weighted toward the ones that start, stack and reorder syllables.</summary>
    private static readonly Gen<int> Characters = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[FirstConsonant, LastConsonant]),
        (FuzzCounts.Common, Gen.Int[FirstVowel, LastVowel]),
        (FuzzCounts.Common, Gen.Int[FirstVowelSign, LastVowelSign]),
        (FuzzCounts.Common, Gen.OneOf(Virama, ZeroWidthJoiner, ZeroWidthNonJoiner, Kombuva, KombuDeka, FirstSign, LastSign)),
        (FuzzCounts.Rare, Gen.Int['a', 'z']));

    /// <summary>Verifies reordering keeps every glyph once, keeps each in its syllable, and starts each syllable that holds a pre-base vowel sign with one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_PutsPreBaseVowelsFirstInsideEachSyllable()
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

                UniversalShaper.ReorderSinhala(buffer);
                return buffer.Count == run.Length && EverySyllableIsInOrder(run, buffer);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Checks each syllable of the run: its glyphs are the ones it started with, and it starts with a pre-base vowel sign when it holds one after its first character.</summary>
    /// <param name="run">The characters before reordering.</param>
    /// <param name="buffer">The buffer after reordering.</param>
    /// <returns><see langword="true"/> when every syllable is right.</returns>
    private static bool EverySyllableIsInOrder(int[] run, GlyphBuffer buffer)
    {
        var start = 0;
        while (start < run.Length)
        {
            var end = SyllableEnd(run, start);
            if (!KeepsItsGlyphs(run, buffer, start, end) || (HoldsPreBase(run, start, end) && buffer.Items[start].CodePoint is not (Kombuva or KombuDeka)))
            {
                return false;
            }

            start = end;
        }

        return true;
    }

    /// <summary>Determines whether the places of a syllable hold exactly the glyphs the syllable started with.</summary>
    /// <param name="run">The characters before reordering.</param>
    /// <param name="buffer">The buffer after reordering.</param>
    /// <param name="start">The first place of the syllable.</param>
    /// <param name="end">The place after its last.</param>
    /// <returns><see langword="true"/> when no glyph came from or went to another syllable.</returns>
    private static bool KeepsItsGlyphs(int[] run, GlyphBuffer buffer, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            var cluster = buffer.Items[i].Cluster;
            if (cluster < start || cluster >= end || buffer.Items[i].CodePoint != run[cluster])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a syllable holds a pre-base vowel sign after its first character.</summary>
    /// <param name="run">The characters before reordering.</param>
    /// <param name="start">The first place of the syllable.</param>
    /// <param name="end">The place after its last.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool HoldsPreBase(int[] run, int start, int end)
    {
        for (var i = start + 1; i < end; i++)
        {
            if (run[i] is Kombuva or KombuDeka)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the end of the syllable that starts at a place, by a plain scan.</summary>
    /// <param name="run">The characters.</param>
    /// <param name="start">The start of the syllable.</param>
    /// <returns>The index after its last character.</returns>
    private static int SyllableEnd(int[] run, int start)
    {
        var end = start + 1;
        if (!IsBase(run[start]))
        {
            return end;
        }

        while (end < run.Length && (run[end] == Virama || IsFollower(run[end])))
        {
            end = run[end] == Virama ? AfterVirama(run, end) : end + 1;
        }

        return end;
    }

    /// <summary>Determines whether a character can start a syllable.</summary>
    /// <param name="codePoint">The character.</param>
    /// <returns><see langword="true"/> for a consonant or an independent vowel.</returns>
    private static bool IsBase(int codePoint) => codePoint is >= FirstConsonant and <= LastConsonant or >= FirstVowel and <= LastVowel;

    /// <summary>Determines whether a character follows the base inside a syllable.</summary>
    /// <param name="codePoint">The character.</param>
    /// <returns><see langword="true"/> for a vowel sign, a sign, an extra sign or a joiner.</returns>
    private static bool IsFollower(int codePoint) =>
        codePoint is >= FirstVowelSign and <= LastVowelSign or >= FirstSign and <= LastSign or FirstExtra or SecondExtra or ZeroWidthJoiner or ZeroWidthNonJoiner;

    /// <summary>Finds the end of a virama's stack: the virama, a joiner if any, and a consonant if any.</summary>
    /// <param name="run">The characters.</param>
    /// <param name="virama">The place of the virama.</param>
    /// <returns>The index after the stack.</returns>
    private static int AfterVirama(int[] run, int virama)
    {
        var end = virama + 1;
        if (end < run.Length && run[end] is ZeroWidthJoiner or ZeroWidthNonJoiner)
        {
            end++;
        }

        return end < run.Length && run[end] is >= FirstConsonant and <= LastConsonant ? end + 1 : end;
    }
}
