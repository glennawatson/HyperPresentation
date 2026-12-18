// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Runs hand-assembled GSUB and GPOS lookups over a buffer of glyph numbers.</summary>
internal static class LayoutHarness
{
    /// <summary>The number of parts a glyph token has when it names a ligature component.</summary>
    private const int Third = 2;

    /// <summary>The advance the mark zeroing test gives every glyph.</summary>
    private const int Advance = 7;

    /// <summary>The code point every test glyph claims to come from.</summary>
    private const int CodePoint = 0x41;

    /// <summary>Gets a GDEF table with no data.</summary>
    internal static OtGdef NoDefinitions { get; } = new(ReadOnlyMemory<byte>.Empty);

    /// <summary>Assembles a layout table that holds only a lookup list.</summary>
    /// <param name="lookups">Each lookup as table text: type, flags, subtable count, then the subtables as child tables.</param>
    /// <returns>The layout table.</returns>
    internal static OtLayoutTable Table(params string[] lookups)
    {
        var list = string.Join(' ', lookups.Select(static lookup => $"{{ {lookup} }}"));
        return new(TableAssembler.Assemble($"1 0 ~ ~ {{ {lookups.Length} {list} }}"));
    }

    /// <summary>Assembles a GDEF table.</summary>
    /// <param name="text">The table text.</param>
    /// <returns>The definitions.</returns>
    internal static OtGdef Gdef(string text) => new(TableAssembler.Assemble(text));

    /// <summary>Runs every lookup of a substitution table in order.</summary>
    /// <param name="table">The table.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <returns>The glyph numbers afterwards, separated by spaces.</returns>
    internal static string Substitute(OtLayoutTable table, string glyphs) => Substitute(table, NoDefinitions, glyphs);

    /// <summary>Runs every lookup of a substitution table in order.</summary>
    /// <param name="table">The table.</param>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <returns>The glyph numbers afterwards, separated by spaces.</returns>
    internal static string Substitute(OtLayoutTable table, OtGdef gdef, string glyphs)
    {
        LookupEntry[] entries = [.. Enumerable.Range(0, table.LookupCount).Select(static lookup => new LookupEntry(lookup, ShapeMasks.Global, 1))];
        return Substitute(table, gdef, glyphs, entries);
    }

    /// <summary>Runs one lookup of a substitution table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <param name="lookup">The lookup number.</param>
    /// <param name="value">The feature value, which picks an alternate.</param>
    /// <returns>The glyph numbers afterwards, separated by spaces.</returns>
    internal static string SubstituteOne(OtLayoutTable table, string glyphs, int lookup, int value) =>
        SubstituteOne(table, glyphs, lookup, value, ShapeMasks.Global);

    /// <summary>Runs one lookup of a substitution table, with glyph definitions.</summary>
    /// <param name="table">The table.</param>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <param name="lookup">The lookup number.</param>
    /// <returns>The glyph numbers afterwards, separated by spaces.</returns>
    internal static string SubstituteOne(OtLayoutTable table, OtGdef gdef, string glyphs, int lookup) =>
        Substitute(table, gdef, glyphs, [new(lookup, ShapeMasks.Global, 1)]);

    /// <summary>Applies one lookup of a GSUB table as part of a feature, to glyphs that are all in the global feature.</summary>
    /// <param name="table">The table.</param>
    /// <param name="glyphs">The glyphs, separated by spaces.</param>
    /// <param name="lookup">The lookup.</param>
    /// <param name="value">The feature value.</param>
    /// <param name="mask">The mask of the feature the lookup belongs to.</param>
    /// <returns>The glyphs afterwards.</returns>
    internal static string SubstituteOne(OtLayoutTable table, string glyphs, int lookup, int value, uint mask) =>
        Substitute(table, NoDefinitions, glyphs, [new(lookup, mask, value)]);

    /// <summary>Runs every lookup of a positioning table in order.</summary>
    /// <param name="table">The table.</param>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <returns>Each glyph's advance, x offset and y offset separated by commas, the glyphs separated by bars.</returns>
    internal static string Position(OtLayoutTable table, OtGdef gdef, string glyphs, bool rightToLeft) =>
        Position(table, gdef, glyphs, rightToLeft, -1);

    /// <summary>Runs one lookup of a positioning table, or every lookup.</summary>
    /// <param name="table">The table.</param>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces; a number may be followed by a ligature number and a component, separated by colons.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <param name="lookup">The lookup to run, or a negative number for every lookup.</param>
    /// <returns>Each glyph's advance, x offset and y offset separated by commas, the glyphs separated by bars.</returns>
    internal static string Position(OtLayoutTable table, OtGdef gdef, string glyphs, bool rightToLeft, int lookup)
    {
        var buffer = Fill(gdef, glyphs);
        buffer.BeginPositions();
        var engine = new LayoutEngine(table, gdef, buffer, true, rightToLeft);
        engine.RunStage(lookup < 0
            ? [.. Enumerable.Range(0, table.LookupCount).Select(static index => new LookupEntry(index, ShapeMasks.Global, 1))]
            : [new(lookup, ShapeMasks.Global, 1)]);
        PositionResolver.Resolve(buffer, rightToLeft);
        var text = string.Join('|', buffer.Positions.ToArray().Select(static position => $"{position.XAdvance},{position.XOffset},{position.YOffset}"));
        buffer.Dispose();
        return text;
    }

    /// <summary>Gives every glyph an advance, then zeroes the advances of the marks.</summary>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <returns>The advances separated by spaces.</returns>
    internal static string ZeroMarkAdvances(OtGdef gdef, string glyphs)
    {
        var buffer = Fill(gdef, glyphs);
        buffer.BeginPositions();
        foreach (ref var position in buffer.Positions)
        {
            position.XAdvance = Advance;
        }

        PositionResolver.ZeroMarkAdvances(buffer);
        var text = string.Join(' ', buffer.Positions.ToArray().Select(static position => position.XAdvance));
        buffer.Dispose();
        return text;
    }

    /// <summary>Runs a stage of a substitution table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="gdef">The glyph definitions.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <param name="entries">The lookups to run.</param>
    /// <returns>The glyph numbers afterwards, separated by spaces.</returns>
    private static string Substitute(OtLayoutTable table, OtGdef gdef, string glyphs, LookupEntry[] entries)
    {
        var buffer = Fill(gdef, glyphs);
        var engine = new LayoutEngine(table, gdef, buffer, false, false);
        engine.RunStage(entries);
        var text = string.Join(' ', buffer.Items.ToArray().Select(static record => record.Glyph));
        buffer.Dispose();
        return text;
    }

    /// <summary>Fills a buffer with glyphs.</summary>
    /// <param name="gdef">The glyph definitions, which give each glyph its class.</param>
    /// <param name="glyphs">The glyph numbers separated by spaces.</param>
    /// <returns>The buffer.</returns>
    private static GlyphBuffer Fill(OtGdef gdef, string glyphs)
    {
        var buffer = new GlyphBuffer(1);
        var cluster = 0;
        foreach (var word in glyphs.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = word.Split(':');
            var glyph = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            buffer.Add(new(glyph, cluster, CodePoint)
            {
                GlyphClass = gdef.HasGlyphClasses ? gdef.GlyphClass(glyph) : 0,
                LigatureId = parts.Length > 1 ? int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) : 0,
                LigatureComponent = parts.Length > Third ? int.Parse(parts[Third], System.Globalization.CultureInfo.InvariantCulture) : 0,
            });
            cluster++;
        }

        return buffer;
    }
}
