// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Myanmar shaper any characters and any run, and checks the categories of the special characters and that reordering only moves glyphs inside their syllables.</summary>
public sealed class MyanmarShaperFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 14;

    /// <summary>The first consonant of the block.</summary>
    private const int FirstConsonant = 0x1000;

    /// <summary>The last consonant of the block that is no ra.</summary>
    private const int LastConsonant = 0x1003;

    /// <summary>The vowel sign e, written before the consonant it follows.</summary>
    private const int VowelE = 0x1031;

    /// <summary>The first character of the block.</summary>
    private const int BlockStart = 0x1000;

    /// <summary>The last character of the block.</summary>
    private const int BlockEnd = 0x109F;

    /// <summary>The first variation selector.</summary>
    private const int FirstVariation = 0xFE00;

    /// <summary>The last variation selector.</summary>
    private const int LastVariation = 0xFE0F;

    /// <summary>The dotted circle.</summary>
    private const int DottedCircle = 0x25CC;

    /// <summary>The characters of a run: the block, with the joiners and selectors that go with it, and plain letters outside it.</summary>
    private static readonly Gen<int> Characters = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[BlockStart, BlockEnd]),
        (FuzzCounts.Common, Gen.OneOf(VowelE, 0x1039, 0x103A, 0x103C, 0x1004, 0x1000, 0x102F)),
        (FuzzCounts.Rare, Gen.OneOf('a', ' ', 0x200C, 0x200D, DottedCircle, FirstVariation)));

    /// <summary>Verifies the variation selectors, the joiners and the dotted circle have their categories, and any other character outside the block is not part of a syllable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_HasTheCategoryOfItsKind()
    {
        var cases = new CaseCount();
        Gen.Select(EnumValues.CodePoints, Gen.Int[FirstVariation, LastVariation]).Sample(
            (codePoint, selector) =>
            {
                _ = cases.Add();
                var outside = codePoint is < BlockStart or > BlockEnd && codePoint is not (DottedCircle or 0x200C or 0x200D) && codePoint is < FirstVariation or > LastVariation;
                return MyanmarShaper.CategoryOf(selector) == MyanmarCategory.Variation
                    && MyanmarShaper.CategoryOf(DottedCircle) == MyanmarCategory.GenericBase
                    && MyanmarShaper.CategoryOf(0x200C) == MyanmarCategory.Joiner
                    && MyanmarShaper.CategoryOf(0x200D) == MyanmarCategory.Joiner
                    && (!outside || MyanmarShaper.CategoryOf(codePoint) == MyanmarCategory.Other);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies reordering keeps every glyph exactly once, and glyphs outside any syllable stay where they were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_KeepsEveryGlyphAndLeavesNonSyllablesInPlace()
    {
        var cases = new CaseCount();
        Characters.Array[0, MostCharacters].Sample(
            run =>
            {
                _ = cases.Add();
                using var buffer = Buffer(run);
                MyanmarShaper.Reorder(buffer);
                var seen = new bool[run.Length];
                var ok = buffer.Count == run.Length;
                for (var i = 0; ok && i < run.Length; i++)
                {
                    var glyph = buffer.Items[i].Glyph;
                    ok = (uint)glyph < (uint)run.Length && !seen[glyph] && buffer.Items[i].CodePoint == run[glyph];
                    seen[Math.Clamp(glyph, 0, run.Length - 1)] = true;
                    ok &= MyanmarShaper.CategoryOf(run[i]) != MyanmarCategory.Other || glyph == i;
                }

                return ok;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the vowel sign e that follows a consonant is moved in front of it, whatever stands before the syllable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheVowelSignE_IsMovedBeforeItsConsonant()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[FirstConsonant, LastConsonant], Gen.OneOf('a', ' ', '1').Array[0, MostCharacters]).Sample(
            (consonant, before) =>
            {
                _ = cases.Add();
                int[] run = [.. before.Select(static letter => (int)letter), consonant, VowelE];
                using var buffer = Buffer(run);
                MyanmarShaper.Reorder(buffer);
                return buffer.Items[before.Length].CodePoint == VowelE && buffer.Items[before.Length + 1].CodePoint == consonant;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a buffer of a run, each glyph numbered by the place it started at.</summary>
    /// <param name="run">The characters.</param>
    /// <returns>The buffer.</returns>
    private static GlyphBuffer Buffer(int[] run)
    {
        var buffer = new GlyphBuffer(run.Length);
        for (var i = 0; i < run.Length; i++)
        {
            buffer.Add(new(i, i, run[i]));
        }

        return buffer;
    }
}
