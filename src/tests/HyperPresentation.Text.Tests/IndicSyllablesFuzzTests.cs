// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Splits any categories and glyphs into syllables and finds reph candidates and base consonants, and checks the answers against plain rules.</summary>
public sealed class IndicSyllablesFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 14;

    /// <summary>The code point of a Devanagari ra, which can start a reph.</summary>
    private const int DevanagariRa = 0x0930;

    /// <summary>The code point of a Devanagari ka, which is no ra.</summary>
    private const int DevanagariKa = 0x0915;

    /// <summary>The number of glyphs a ra and a virama take before the joiner is looked at.</summary>
    private const int RaAndVirama = 2;

    /// <summary>The value with every glyph flag set.</summary>
    private const int AllFlags = (1 << 13) - 1;

    /// <summary>The generator of categories, with the ones that make syllables weighted up.</summary>
    private static readonly Gen<IndicCategory> Categories = Gen.Frequency(
        (FuzzCounts.Common, Gen.Const(IndicCategory.Consonant)),
        (FuzzCounts.Common, Gen.Const(IndicCategory.Halant)),
        (FuzzCounts.Common, Gen.Enum<IndicCategory>()));

    /// <summary>The generator of the flags of a glyph.</summary>
    private static readonly Gen<GlyphFlags> Flags = Gen.Int[0, AllFlags].Select(static bits => (GlyphFlags)bits);

    /// <summary>Verifies the syllables of any run cover it exactly, and inside one only a consonant after a virama starts a new base.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_IsCutIntoSyllablesThatCoverIt()
    {
        var cases = new CaseCount();
        Categories.Array[1, MostCharacters].Sample(
            categories =>
            {
                _ = cases.Add();
                var start = 0;
                var ok = true;
                while (ok && start < categories.Length)
                {
                    var end = IndicSyllables.End(categories, start);
                    ok = end > start && end <= categories.Length && Inside(categories, start, end);
                    start = end;
                }

                return ok && start == categories.Length;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a start that is not a character's index is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AStartOutsideTheRun_IsRefused()
    {
        var cases = new CaseCount();
        Gen.Select(Categories.Array[0, MostCharacters], FuzzNumbers.Number).Sample(
            (categories, start) =>
            {
                _ = cases.Add();
                var outside = (uint)start < (uint)categories.Length ? categories.Length + Math.Abs(start % MostCharacters) : start;
                return RefusesEnd(categories, outside);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the run of glyphs of one syllable ends where the syllable number changes, and a start outside the glyphs, or no buffer, is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ARunOfGlyphs_EndsWhereTheSyllableChanges()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, 3].Array[1, MostCharacters], Gen.Int[0, MostCharacters - 1]).Sample(
            (syllables, place) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(syllables.Length);
                for (var i = 0; i < syllables.Length; i++)
                {
                    buffer.Add(new(i, i, 'a') { Syllable = syllables[i] });
                }

                var start = place % syllables.Length;
                var expected = start + 1;
                while (expected < syllables.Length && syllables[expected] == syllables[start])
                {
                    expected++;
                }

                return IndicSyllables.RunEnd(buffer, start) == expected && RefusesRunEnd(buffer, syllables.Length + place) && RefusesRunEnd(buffer, -1 - place);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
        await Assert.That(static () => IndicSyllables.RunEnd(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a syllable is a reph candidate exactly when a ra and a virama start it, with no joiner after them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ASyllable_IsARephCandidateOnlyByTheRaViramaRule()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Bool.Array[1, MostCharacters], Flags.Array[MostCharacters], Gen.Int[0, MostCharacters], Gen.Int[0, MostCharacters]).Sample(
            (isRa, flags, first, last) =>
            {
                _ = cases.Add();
                var items = Records(isRa, flags);
                var start = Math.Min(first, last) % isRa.Length;
                var end = Math.Max(start, Math.Max(first, last) % (isRa.Length + 1));
                var expected = end - start > RaAndVirama && isRa[start] && Has(flags[start], GlyphFlags.Consonant)
                    && Has(flags[start + 1], GlyphFlags.Halant) && !Has(flags[start + RaAndVirama], GlyphFlags.Joiner | GlyphFlags.NonJoiner);
                return IndicSyllables.IsRephCandidate(items, start, end) == expected;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the base found is a consonant inside the range, or none when the range has no consonant.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheBase_IsAConsonantInsideTheSyllableOrNone()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Bool.Array[1, MostCharacters], Flags.Array[MostCharacters], Gen.Int[0, MostCharacters], Gen.Int[0, MostCharacters]).Sample(
            (isRa, flags, first, last) =>
            {
                _ = cases.Add();
                var items = Records(isRa, flags);
                var chain = Math.Min(first, last) % isRa.Length;
                var end = Math.Max(chain, Math.Max(first, last) % (isRa.Length + 1));
                var found = IndicSyllables.FindBase(items, chain, end);
                var hasConsonant = Enumerable.Range(chain, end - chain).Any(index => Has(flags[index], GlyphFlags.Consonant));
                return hasConsonant ? found >= chain && found < end && Has(flags[found], GlyphFlags.Consonant) : found == -1;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a reph test or base search over a range outside the glyphs is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ARangeOutsideTheGlyphs_IsRefused()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostCharacters], Gen.Int[1, MostCharacters]).Sample(
            (length, past) =>
            {
                _ = cases.Add();
                var items = new GlyphRecord[length];
                return RefusesRange(items, 0, length + past) && RefusesRange(items, -past, length) && RefusesRange(items, past + length, length + past - 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
        await Assert.That(IndicSyllables.RephLength).IsEqualTo(RaAndVirama);
    }

    /// <summary>Determines whether flags include any of some flags.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="wanted">The flags looked for.</param>
    /// <returns><see langword="true"/> when any is set.</returns>
    private static bool Has(GlyphFlags flags, GlyphFlags wanted) => (flags & wanted) != 0;

    /// <summary>Makes glyph records of a run, each a ra or another consonant letter with the flags given.</summary>
    /// <param name="isRa">Whether each is a ra.</param>
    /// <param name="flags">The flags of each.</param>
    /// <returns>The records, as many as there are in <paramref name="isRa"/>.</returns>
    private static GlyphRecord[] Records(bool[] isRa, GlyphFlags[] flags)
    {
        var items = new GlyphRecord[isRa.Length];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = new(i, i, isRa[i] ? DevanagariRa : DevanagariKa) { Flags = flags[i] };
        }

        return items;
    }

    /// <summary>Determines whether the characters inside a syllable follow the rules: no later vowel, and a later consonant only after a virama.</summary>
    /// <param name="categories">The categories of the run.</param>
    /// <param name="start">The first character of the syllable.</param>
    /// <param name="end">The index after the syllable.</param>
    /// <returns><see langword="true"/> when the rules hold.</returns>
    private static bool Inside(IndicCategory[] categories, int start, int end)
    {
        if (categories[start] is not (IndicCategory.Consonant or IndicCategory.Vowel))
        {
            return end == start + 1;
        }

        for (var i = start + 1; i < end; i++)
        {
            if (categories[i] == IndicCategory.Vowel || (categories[i] == IndicCategory.Consonant && !AfterHalant(categories, i)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a character comes right after a virama, with at most a joiner between.</summary>
    /// <param name="categories">The categories of the run.</param>
    /// <param name="at">The place of the character.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool AfterHalant(IndicCategory[] categories, int at) =>
        categories[at - 1] == IndicCategory.Halant || (at > 1 && (categories[at - 1] is IndicCategory.Joiner or IndicCategory.NonJoiner) && categories[at - RaAndVirama] == IndicCategory.Halant);

    /// <summary>Finds a syllable end at a start and reports whether it was refused with the documented exception.</summary>
    /// <param name="categories">The categories.</param>
    /// <param name="start">The start.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool RefusesEnd(IndicCategory[] categories, int start)
    {
        try
        {
            _ = IndicSyllables.End(categories, start);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }

    /// <summary>Finds a run end at a start and reports whether it was refused with the documented exception.</summary>
    /// <param name="buffer">The glyphs.</param>
    /// <param name="start">The start.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool RefusesRunEnd(GlyphBuffer buffer, int start)
    {
        try
        {
            _ = IndicSyllables.RunEnd(buffer, start);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }

    /// <summary>Asks for a reph candidate and a base over a range, and reports whether both were refused with the documented exception.</summary>
    /// <param name="items">The glyphs.</param>
    /// <param name="start">The start, also the chain.</param>
    /// <param name="end">The end.</param>
    /// <returns><see langword="true"/> when both were refused.</returns>
    private static bool RefusesRange(GlyphRecord[] items, int start, int end)
    {
        var candidate = false;
        var found = false;
        try
        {
            _ = IndicSyllables.IsRephCandidate(items, start, end);
        }
        catch (ArgumentOutOfRangeException)
        {
            candidate = true;
        }

        try
        {
            _ = IndicSyllables.FindBase(items, start, end);
        }
        catch (ArgumentOutOfRangeException)
        {
            found = true;
        }

        return candidate && (found || (start >= 0 && end <= items.Length));
    }
}
