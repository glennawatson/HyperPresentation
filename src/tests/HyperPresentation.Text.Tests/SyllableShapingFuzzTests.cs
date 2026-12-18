// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Shapes syllables put together from the letters, joining signs, vowel signs and marks of the scripts that reorder them, with
/// fonts whose features substitute any of those characters.
/// </summary>
public sealed class SyllableShapingFuzzTests
{
    /// <summary>The most characters in one text.</summary>
    private const int MostCharacters = 16;

    /// <summary>The kinds of character, the last of them any character of the block.</summary>
    private const int Kinds = 13;

    /// <summary>The number of blocks laid out as the Indic scripts are, which come first.</summary>
    private const int IndicBlocks = 9;

    /// <summary>The most lookups in one font.</summary>
    private const int MostLookups = 6;

    /// <summary>The most glyphs one lookup covers.</summary>
    private const int MostCovered = 40;

    /// <summary>The glyphs a font has: one for no character and one for each character of a block and the shared ones.</summary>
    private const int Glyphs = 180;

    /// <summary>The scripts, each as its block and the offsets of the characters that shape syllables.</summary>
    private static readonly Block[] Blocks =
    [
        Indic(0x0900), Indic(0x0980), Indic(0x0A00), Indic(0x0A80), Indic(0x0B00), Indic(0x0B80), Indic(0x0C00), Indic(0x0C80), Indic(0x0D00),
        new(0x0D80, 0x80, [0x1A, 0x2D, 0x3A, 0x4A, 0x3B, 0x47], [0x4A], [0x4F, 0x54, 0x59, 0x5A, 0x5C, 0x5E, 0x72], [0x02, 0x03, 0x5F], "ර්‍"),
        new(0x1000, 0xA0, [0x00, 0x04, 0x1B, 0x10, 0x21, 0x3F], [0x39, 0x3A], [0x2D, 0x2F, 0x31, 0x31, 0x3B, 0x3C, 0x3D, 0x3E], [0x36, 0x37, 0x38, 0x40, 0x4A, 0x63, 0x8D], "င်္"),
        new(0x1780, 0x80, [0x00, 0x01, 0x1A, 0x22, 0x23, 0x2D], [0x52], [0x36, 0x3E, 0x3F, 0x41, 0x43, 0x44, 0x49], [0x06, 0x07, 0x09, 0x4C, 0x5D, 0x54], "្រ"),
        new(0x0F00, 0x100, [0x40, 0x41, 0x62, 0x90, 0x91, 0xB2], [0x84], [0x71, 0x72, 0x74, 0x7A, 0x80], [0x35, 0x37, 0x39, 0x7E, 0x86], "རྐ"),
        new(0xA980, 0x60, [0x0F, 0x12, 0x2B, 0x04], [0x40], [0x34, 0x36, 0x38, 0x3A, 0x3C, 0x3E, 0x3F], [0x00, 0x01, 0x02, 0x33], "ꦫ꧀"),
        new(0x1B00, 0x80, [0x13, 0x17, 0x2D, 0x05], [0x44], [0x35, 0x36, 0x38, 0x3A, 0x3E, 0x40, 0x42], [0x00, 0x02, 0x04, 0x34, 0x6B], "ᬭ᭄"),
        new(0x1A20, 0x90, [0x00, 0x05, 0x1D, 0x23], [0x40], [0x41, 0x43, 0x45, 0x4E, 0x55, 0x57], [0x34, 0x35, 0x74, 0x75], "ᨿ᩠"),
    ];

    /// <summary>The characters any text mixes in: the dotted circle, spaces, a variation selector and other scripts.</summary>
    private static readonly int[] Shared = [0x25CC, 0x20, 0x41, 0x31, 0x2D, 0x0964, 0x00A0, 0x034F, 0xFE00];

    /// <summary>The zero width non-joiner and joiner.</summary>
    private static readonly int[] Joiners = [0x200C, 0x200D, 0xFE00];

    /// <summary>The features the shapers ask fonts for.</summary>
    private static readonly string[] Features =
    [
        "locl", "ccmp", "nukt", "akhn", "rphf", "rkrf", "pref", "blwf", "abvf", "half", "pstf", "vatu", "cjct", "cfar", "init", "pres",
        "abvs", "blws", "psts", "haln", "liga", "calt", "clig", "mark", "mkmk", "kern", "dist", "vert", "vrt2",
    ];

    /// <summary>Gets a part of a text: which kind, and which of that kind.</summary>
    private static Gen<Pick> Characters { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, int.MaxValue], static (kind, index) => new Pick(kind, index));

    /// <summary>Gets a lookup: whether it joins two glyphs or changes one, the glyphs it covers and where it takes them.</summary>
    private static Gen<Lookup> Lookups { get; } = Gen.Select(
        Gen.Int[0, 1 + 1],
        Gen.Int[1, Glyphs - 1].Array[1, MostCovered],
        Gen.Int[1, Glyphs - 1],
        static (kind, covered, other) => new Lookup(kind, [.. covered.Distinct().Order()], other));

    /// <summary>Verifies that any syllables shape into glyphs with any features.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySyllables_Shape()
    {
        var checkedCases = 0;
        Gen.Select(
            Gen.Int[0, Blocks.Length - 1],
            Characters.Array[1, MostCharacters],
            Lookups.Array[1, MostLookups],
            Gen.Int[0, int.MaxValue].Array[Features.Length],
            Gen.Enum<WritingMode>())
            .Sample(
                (script, picks, lookups, chosen, mode) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var block = Blocks[script];
                    var text = string.Concat(picks.Select(block.Part));
                    var program = TestFonts.Open(Font(block, lookups, chosen));
                    var shaped = new List<ShapedGlyph>();
                    _ = new OpenTypeShaper(new ShapingFont(program)).Shape(text, new(mode), shaped);
                    return shaped.TrueForAll(glyph => glyph.Cluster >= 0 && glyph.Cluster < text.Length);
                },
                iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the base of any glyphs, in any order, is one of their consonants, or none when there are none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphs_HaveABaseAmongTheirConsonants()
    {
        var checkedCases = 0;
        var flags = Gen.OneOf(GlyphFlags.Consonant, GlyphFlags.Halant, GlyphFlags.Joiner, GlyphFlags.NonJoiner, GlyphFlags.Modifier, default(GlyphFlags));
        var glyph = Gen.Select(Gen.Int[0, IndicBlocks - 1], Characters, flags, static (script, pick, flag) =>
            new GlyphRecord(1, 0, char.ConvertToUtf32(Blocks[script].Part(pick), 0)) { Flags = flag });
        glyph.Array[0, MostCharacters]
            .Sample(
                items =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var found = IndicSyllables.FindBase(items, 0, items.Length);
                    return found < 0
                        ? Array.TrueForAll(items, static item => (item.Flags & GlyphFlags.Consonant) == 0)
                        : (items[found].Flags & GlyphFlags.Consonant) != 0;
                },
                iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies every character of the Indic blocks has a category, and every ra is a consonant.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndicCharacter_HasACategory()
    {
        var checkedCases = 0;
        Gen.Int[0x0900, 0x0D7F].Sample(
            codePoint =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var category = IndicData.CategoryOf(codePoint);
                return Enum.IsDefined(category) && (!IndicData.IsRa(codePoint) || category == IndicCategory.Consonant);
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Describes a block laid out as the Indic scripts are.</summary>
    /// <param name="first">The block's first code point.</param>
    /// <returns>The block.</returns>
    private static Block Indic(int first) =>
        new(
            first,
            0x80,
            [0x15, 0x17, 0x2F, 0x30, 0x35, 0x70, 0x05],
            [0x4D],
            [0x3E, 0x3F, 0x40, 0x41, 0x47, 0x4B, 0x4C, 0x57],
            [0x01, 0x02, 0x03, 0x3C, 0x3D, 0x4E, 0x51, 0x71, 0x55],
            string.Concat(char.ConvertFromUtf32(first + 0x30), char.ConvertFromUtf32(first + 0x4D)));

    /// <summary>Builds a font that maps a block and the shared characters and substitutes among them.</summary>
    /// <param name="block">The script.</param>
    /// <param name="lookups">The lookups.</param>
    /// <param name="chosen">The lookup each feature runs.</param>
    /// <returns>The font.</returns>
    private static byte[] Font(Block block, Lookup[] lookups, int[] chosen)
    {
        List<int> codes = [.. Enumerable.Range(block.First, block.Length).Concat(Shared).Concat(Joiners).Distinct().Order()];
        var groups = string.Join(' ', codes.Select(static (code, index) => $"i:{code} i:{code} i:{Glyph(index)}"));

        // Beside the generated lookups there is one that joins the script's own pair, as a real font's reph or subscript does.
        var pair = $"4 0 1 {{ 1 cov:{Glyph(codes.IndexOf(block.Sequence[0]))} 1 {{ 1 {{ {Glyphs - 1} 2 {Glyph(codes.IndexOf(block.Sequence[1]))} }} }} }}";
        var count = lookups.Length + 1;
        var indices = string.Join(' ', Enumerable.Range(0, Features.Length));
        var features = string.Join(' ', Features.Select((tag, index) => $"hex:{Convert.ToHexString(Encoding.ASCII.GetBytes(tag))} {{ 0 1 {chosen[index] % count} }}"));
        var list = string.Join(' ', lookups.Select(Text).Append(pair).Select(static lookup => $"{{ {lookup} }}"));
        var substitutions =
            $"i:65536 {{ 1 hex:44464C54 {{ {{ 0 65535 {Features.Length} {indices} }} 0 }} }} {{ {Features.Length} {features} }} {{ {count} {list} }}";
        var tables = new List<SfntTable>(
        [
            SfntTable.From("head", TestFonts.Head),
            SfntTable.From("maxp", $"i:65536 {Glyphs}"),
            SfntTable.From("cmap", $"0 1 3 10 [ 12 0 i:0 i:0 i:{codes.Count} {groups} ]"),
            SfntTable.From("GSUB", substitutions),
        ]);
        tables.AddRange(SfntBuilder.Glyphs(false, [.. Enumerable.Repeat(string.Empty, Glyphs)]));
        return SfntBuilder.Build([.. tables]);
    }

    /// <summary>Gets the glyph of a mapped character.</summary>
    /// <param name="index">The character's place among those mapped.</param>
    /// <returns>The glyph.</returns>
    private static int Glyph(int index) => (index % (Glyphs - 1)) + 1;

    /// <summary>Writes a lookup as table text.</summary>
    /// <param name="lookup">The lookup.</param>
    /// <returns>The text.</returns>
    private static string Text(Lookup lookup)
    {
        var covered = string.Join(',', lookup.Covered.Select(static glyph => glyph.ToString(CultureInfo.InvariantCulture)));
        if (lookup.Kind == 0)
        {
            return $"1 0 1 {{ 1 cov:{covered} {lookup.Other} }}";
        }

        if (lookup.Kind == 1)
        {
            var pairs = string.Join(' ', lookup.Covered.Select(_ => $"{{ 2 {lookup.Other} {lookup.Covered[0]} }}"));
            return $"2 0 1 {{ 1 cov:{covered} {lookup.Covered.Length} {pairs} }}";
        }

        var sets = string.Join(' ', lookup.Covered.Select(_ => $"{{ 1 {{ {lookup.Other} 2 {lookup.Covered[0]} }} }}"));
        return $"4 0 1 {{ 1 cov:{covered} {lookup.Covered.Length} {sets} }}";
    }

    /// <summary>One part of a text.</summary>
    /// <param name="Kind">Which kind of character.</param>
    /// <param name="Index">Which of that kind.</param>
    private sealed record Pick(int Kind, int Index);

    /// <summary>One lookup of a font.</summary>
    /// <param name="Kind">Whether it changes a glyph, splits it in two or joins two.</param>
    /// <param name="Covered">The glyphs it applies to.</param>
    /// <param name="Other">The glyph or change it makes.</param>
    private sealed record Lookup(int Kind, int[] Covered, int Other);

    /// <summary>A script's block and the characters that shape its syllables.</summary>
    /// <param name="First">The first code point.</param>
    /// <param name="Length">The number of code points.</param>
    /// <param name="Letters">The offsets of consonants and vowels.</param>
    /// <param name="Signs">The offsets of the signs that join consonants.</param>
    /// <param name="Vowels">The offsets of vowel signs and medials.</param>
    /// <param name="Marks">The offsets of other marks.</param>
    /// <param name="Sequence">Characters the script treats as one unit, such as the ones that make a reph.</param>
    private sealed record Block(int First, int Length, int[] Letters, int[] Signs, int[] Vowels, int[] Marks, string Sequence)
    {
        /// <summary>Picks a part of a text, mostly one that shapes syllables.</summary>
        /// <param name="pick">The choice.</param>
        /// <returns>The characters.</returns>
        internal string Part(Pick pick)
        {
            // Letters come up most often, so there are syllables for the joins, vowels and marks to attach to.
            int[][] pools = [Letters, Letters, Letters, Signs, Signs, Vowels, Vowels, Marks, Marks];
            if (pick.Kind < pools.Length)
            {
                return char.ConvertFromUtf32(First + pools[pick.Kind][pick.Index % pools[pick.Kind].Length]);
            }

            return (pick.Kind - pools.Length) switch
            {
                0 => Sequence,
                1 => char.ConvertFromUtf32(Joiners[pick.Index % Joiners.Length]),
                _ => char.ConvertFromUtf32(pick.Kind == Kinds - 1 ? First + (pick.Index % Length) : Shared[pick.Index % Shared.Length]),
            };
        }
    }
}
