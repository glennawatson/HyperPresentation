// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks where the Indic shaper puts a reph, and which consonant it takes as a syllable's base.</summary>
public sealed class IndicShaperTests
{
    /// <summary>Devanagari ka.</summary>
    private const int Ka = 0x0915;

    /// <summary>Devanagari ra.</summary>
    private const int Ra = 0x0930;

    /// <summary>The Devanagari virama.</summary>
    private const int Virama = 0x094D;

    /// <summary>The Devanagari anusvara, a vowel modifier.</summary>
    private const int Anusvara = 0x0902;

    /// <summary>The zero width joiner.</summary>
    private const int Joiner = 0x200D;

    /// <summary>The Devanagari sign aa, a vowel sign written after its consonant.</summary>
    private const int SignAa = 0x093E;

    /// <summary>Verifies that a reph moves behind its syllable's other glyphs but stays in front of the vowel modifiers that end it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReorderFinally_PutsTheRephInFrontOfTheModifiers()
    {
        using var buffer = Syllable(
            (Ra, GlyphFlags.Reph),
            (Ka, GlyphFlags.Consonant),
            (Anusvara, GlyphFlags.Modifier),
            (Anusvara, GlyphFlags.Modifier));

        IndicShaper.ReorderFinally(buffer);

        await Assert.That(CodePoints(buffer)).IsEquivalentTo([Ka, Ra, Anusvara, Anusvara]);
    }

    /// <summary>Verifies that a reph followed only by vowel modifiers stays in front of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReorderFinally_RephBeforeModifiersOnly_StaysPut()
    {
        using var buffer = Syllable((Ra, GlyphFlags.Reph), (Anusvara, GlyphFlags.Modifier));

        IndicShaper.ReorderFinally(buffer);

        await Assert.That(CodePoints(buffer)).IsEquivalentTo([Ra, Anusvara]);
    }

    /// <summary>Verifies that a reph that is all of its syllable stays where it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReorderFinally_RephAlone_StaysPut()
    {
        using var buffer = Syllable((Ra, GlyphFlags.Reph));

        IndicShaper.ReorderFinally(buffer);

        await Assert.That(CodePoints(buffer)).IsEquivalentTo([Ra]);
    }

    /// <summary>
    /// Verifies that a ra after a virama is not the base even with a joiner between them, while a ra after a vowel sign or straight
    /// after the first consonant is.
    /// </summary>
    /// <param name="layout">The syllable's characters: k ka, h virama, j joiner, m vowel sign, r ra.</param>
    /// <param name="expected">The index of the base.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("khjr", 0)]
    [Arguments("kmr", 2)]
    [Arguments("kjr", 2)]
    [Arguments("kr", 1)]
    public async Task FindBase_SkipsSubjoinedRa(string layout, int expected)
    {
        GlyphRecord[] items = [.. layout.Select(static letter => letter switch
        {
            'k' => Glyph(Ka, GlyphFlags.Consonant),
            'h' => Glyph(Virama, GlyphFlags.Halant),
            'j' => Glyph(Joiner, GlyphFlags.Joiner),
            'm' => Glyph(SignAa, GlyphFlags.None),
            _ => Glyph(Ra, GlyphFlags.Consonant),
        })];

        await Assert.That(IndicSyllables.FindBase(items, 0, items.Length)).IsEqualTo(expected);
    }

    /// <summary>Verifies that a syllable starting with ra is a reph candidate only when a virama follows the ra and no joiner follows the virama.</summary>
    /// <param name="layout">The syllable's characters: k ka, h virama, j joiner, r ra.</param>
    /// <param name="expected">Whether the syllable may form a reph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("rhk", true)]
    [Arguments("rkk", false)]
    [Arguments("rhjk", false)]
    [Arguments("rh", false)]
    public async Task IsRephCandidate_NeedsRaAndAVirama(string layout, bool expected)
    {
        GlyphRecord[] items = [.. layout.Select(static letter => letter switch
        {
            'k' => Glyph(Ka, GlyphFlags.Consonant),
            'h' => Glyph(Virama, GlyphFlags.Halant),
            'j' => Glyph(Joiner, GlyphFlags.Joiner),
            _ => Glyph(Ra, GlyphFlags.Consonant),
        })];

        await Assert.That(IndicSyllables.IsRephCandidate(items, 0, items.Length)).IsEqualTo(expected);
    }

    /// <summary>Makes a glyph record for a character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="flags">What the shaper knows about it.</param>
    /// <returns>The record.</returns>
    private static GlyphRecord Glyph(int codePoint, GlyphFlags flags) => new(codePoint, 0, codePoint) { Flags = flags, Syllable = 1 };

    /// <summary>Makes a buffer holding one syllable.</summary>
    /// <param name="glyphs">The syllable's characters and what the shaper knows about each.</param>
    /// <returns>The buffer.</returns>
    private static GlyphBuffer Syllable(params (int CodePoint, GlyphFlags Flags)[] glyphs)
    {
        var buffer = new GlyphBuffer(glyphs.Length);
        foreach (var (codePoint, flags) in glyphs)
        {
            buffer.Add(Glyph(codePoint, flags));
        }

        return buffer;
    }

    /// <summary>Reads the characters of a buffer's glyphs in order.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The characters.</returns>
    private static int[] CodePoints(GlyphBuffer buffer)
    {
        var codePoints = new int[buffer.Count];
        for (var i = 0; i < codePoints.Length; i++)
        {
            codePoints[i] = buffer.Items[i].CodePoint;
        }

        return codePoints;
    }
}
