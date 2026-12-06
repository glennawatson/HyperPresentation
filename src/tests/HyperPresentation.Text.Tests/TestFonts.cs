// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds small TrueType fonts from glyph records written as table text, and reads their outlines.</summary>
internal static class TestFonts
{
    /// <summary>A head table with 1000 units per em and short loca offsets.</summary>
    internal const string Head = "1 0 i:0 i:0 i:1594834165 0 1000 i:0 i:0 i:0 i:0 -50 -200 1000 800 0 8 2 0 0";

    /// <summary>An hhea table with an ascender of 800, a descender of -200 and three long horizontal metrics.</summary>
    internal const string Hhea = "i:65536 800 -200 0 0 0 0 0 0 0 0 0 0 0 0 0 3";

    /// <summary>A triangle glyph record.</summary>
    private const string Triangle = "1 0 0 100 100 2 0 b:31 b:33 b:35 b:64 b:64";

    /// <summary>Builds the character map table that sends characters, which may be far apart, to glyph 1.</summary>
    /// <param name="codePoints">The characters.</param>
    /// <returns>The table text.</returns>
    internal static string CharacterMap(params int[] codePoints)
    {
        var sorted = codePoints.Distinct().Order().ToArray();
        var groups = string.Join(' ', sorted.Select(static code => $"i:{code} i:{code} i:1"));
        return $"0 1 3 10 [ 12 0 i:0 i:0 i:{sorted.Length} {groups} ]";
    }

    /// <summary>Builds the font of a set of glyphs: head, maxp, loca and glyf.</summary>
    /// <param name="glyphs">The glyph records as table text.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] Minimal(params string[] glyphs)
    {
        var tables = new List<SfntTable>([SfntTable.From("head", Head), SfntTable.From("maxp", $"i:65536 {glyphs.Length}")]);
        tables.AddRange(SfntBuilder.Glyphs(false, glyphs));
        return SfntBuilder.Build([.. tables]);
    }

    /// <summary>Builds a font with one drawn glyph, reached by one character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] WithCharacter(int codePoint) => SfntBuilder.Build(CharacterTables(codePoint));

    /// <summary>Builds the tables of a font with one drawn glyph, reached by some characters.</summary>
    /// <param name="codePoints">The characters.</param>
    /// <returns>The tables.</returns>
    internal static SfntTable[] CharacterTables(params int[] codePoints)
    {
        var tables = new List<SfntTable>([SfntTable.From("head", Head), SfntTable.From("maxp", "i:65536 2"), SfntTable.From("cmap", CharacterMap(codePoints))]);
        tables.AddRange(SfntBuilder.Glyphs(false, string.Empty, Triangle));
        return [.. tables];
    }

    /// <summary>Builds an OpenType font with CFF outlines whose one drawn glyph is a curve, reached by the letter A.</summary>
    /// <returns>The font bytes.</returns>
    internal static byte[] CurvedCff()
    {
        var cff = CffFontBuilder.Build(CffFontSpec.Simple("endchar", "0 0 rmoveto 100 0 100 100 0 100 rrcurveto endchar"));
        return SfntBuilder.Build(SfntBuilder.Otto, SfntTable.From("head", Head), SfntTable.From("cmap", CharacterMap('A')), new("CFF ", cff));
    }

    /// <summary>Opens a font.</summary>
    /// <param name="data">The font bytes.</param>
    /// <returns>The program.</returns>
    internal static TrueTypeProgram Open(byte[] data)
    {
        _ = TrueTypeProgram.TryParse(data, out var program);
        return program!;
    }

    /// <summary>Draws a glyph.</summary>
    /// <param name="program">The program.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The commands separated by bars.</returns>
    internal static string Outline(TrueTypeProgram program, int glyph)
    {
        var sink = new RecordingOutlineSink();
        program.DecodeGlyph(glyph, ref sink);
        return string.Join('|', sink.Events);
    }
}
