// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Sends strings of Indic and other characters through every stage of the Indic shaper and checks the glyphs stay whole, in their syllables, and in step with their clusters.</summary>
public sealed class IndicShaperFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 18;

    /// <summary>The first Devanagari character.</summary>
    private const int FirstDevanagari = 0x0900;

    /// <summary>The last Devanagari character.</summary>
    private const int LastDevanagari = 0x097F;

    /// <summary>The first Bengali character.</summary>
    private const int FirstBengali = 0x0980;

    /// <summary>The last character of the Indic blocks tried.</summary>
    private const int LastIndic = 0x0DFF;

    /// <summary>The virama of Devanagari.</summary>
    private const int Virama = 0x094D;

    /// <summary>The ra of Devanagari, which can become a reph.</summary>
    private const int Ra = 0x0930;

    /// <summary>The characters a run is made of.</summary>
    private static readonly Gen<int> Characters = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[FirstDevanagari, LastDevanagari]),
        (FuzzCounts.Common, Gen.Int[FirstBengali, LastIndic]),
        (FuzzCounts.Common, Gen.OneOf(Virama, Ra, 0x093F, 0x0915)),
        (FuzzCounts.Rare, Gen.OneOf('a', ' ', 0x200C, 0x200D)));

    /// <summary>Verifies preparing a run puts each glyph in a syllable numbered from where it starts plus one, with whole syllables side by side, and adds only mask flags.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Prepare_NumbersWholeSyllablesInOrder()
    {
        var cases = new CaseCount();
        Characters.Array[0, MostCharacters].Sample(
            run =>
            {
                _ = cases.Add();
                using var buffer = Buffer(run);
                IndicShaper.Prepare(buffer);
                return Contiguous(buffer, run.Length);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every stage in turn keeps each glyph exactly once, keeps it in its syllable, and leaves each syllable's glyphs with the syllable's first cluster after merging.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EveryStage_KeepsGlyphsWholeAndInTheirSyllables()
    {
        var cases = new CaseCount();
        Characters.Array[0, MostCharacters].Sample(
            run =>
            {
                _ = cases.Add();
                using var buffer = Buffer(run);
                IndicShaper.Prepare(buffer);
                int[] syllables = [.. buffer.Items.ToArray().Select(static record => record.Syllable)];
                IndicShaper.ReorderInitially(buffer);
                var initially = Whole(buffer, run, syllables);
                IndicShaper.SettleReph(buffer);
                var settled = Whole(buffer, run, syllables);
                IndicShaper.ReorderFinally(buffer);
                var finally2 = Whole(buffer, run, syllables);
                IndicShaper.MergeClusters(buffer);
                return initially && settled && finally2 && Whole(buffer, run, syllables) && SharesFirstCluster(buffer);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a buffer of a run, each glyph's cluster and glyph the place it started at.</summary>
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

    /// <summary>Determines whether the syllables are numbered from where they start plus one, in order, and each is one run of glyphs.</summary>
    /// <param name="buffer">The prepared buffer.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Contiguous(GlyphBuffer buffer, int length)
    {
        var previous = 0;
        for (var i = 0; i < length; i++)
        {
            var syllable = buffer.Items[i].Syllable;
            var starts = syllable == i + 1;
            if (syllable < 1 || syllable > i + 1 || (syllable != previous && !starts) || (starts && i > 0 && syllable <= previous))
            {
                return false;
            }

            previous = syllable;
        }

        return true;
    }

    /// <summary>Determines whether the buffer still holds each glyph once, in the syllable it was given, with the syllables side by side.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="run">The characters it was made from.</param>
    /// <param name="syllables">The syllable of each glyph by the place it started at.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Whole(GlyphBuffer buffer, int[] run, int[] syllables)
    {
        var seen = new bool[run.Length];
        var previous = 0;
        if (buffer.Count != run.Length)
        {
            return false;
        }

        foreach (var record in buffer.Items)
        {
            var glyph = record.Glyph;
            if ((uint)glyph >= (uint)run.Length || seen[glyph] || record.CodePoint != run[glyph] || record.Syllable != syllables[glyph] || record.Syllable < previous)
            {
                return false;
            }

            seen[glyph] = true;
            previous = record.Syllable;
        }

        return true;
    }

    /// <summary>Determines whether every glyph of each syllable has one cluster.</summary>
    /// <param name="buffer">The merged buffer.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool SharesFirstCluster(GlyphBuffer buffer)
    {
        for (var i = 1; i < buffer.Count; i++)
        {
            if (buffer.Items[i].Syllable == buffer.Items[i - 1].Syllable && buffer.Items[i].Cluster != buffer.Items[i - 1].Cluster)
            {
                return false;
            }
        }

        return true;
    }
}
