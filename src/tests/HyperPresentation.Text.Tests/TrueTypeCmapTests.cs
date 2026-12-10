// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that character map subtables of every format are read, and that the subtable a font uses is chosen from its records.</summary>
public sealed class TrueTypeCmapTests
{
    /// <summary>A format 4 subtable with a segment that maps through the glyph array, and the last segment.</summary>
    private const string Segmented = "4 0 0 4 0 0 0 67 65535 0 65 65535 0 1 4 0 5 0 9";

    /// <summary>A format 4 subtable with a segment that maps by adding a delta.</summary>
    private const string Delta = "4 0 0 4 0 0 0 67 65535 0 65 65535 -64 1 0 0";

    /// <summary>A format 4 subtable whose one segment is not followed by the closing segment at 65535.</summary>
    private const string Unterminated = "4 0 0 2 0 0 0 67 0 65 -64 0";

    /// <summary>A format 6 subtable that maps three codes from 65.</summary>
    private const string Trimmed = "6 0 0 65 3 7 8 9";

    /// <summary>A format 12 subtable with two groups.</summary>
    private const string Groups = "12 0 i:0 i:0 i:2 i:65 i:67 i:10 i:200 i:210 i:50";

    /// <summary>A format 13 subtable with two groups.</summary>
    private const string Constant = "13 0 i:0 i:0 i:2 i:65 i:67 i:10 i:200 i:210 i:50";

    /// <summary>The number of codes a format 0 subtable maps.</summary>
    private const int ByteCodes = 256;

    /// <summary>The code the format 0 subtable maps.</summary>
    private const int ByteCode = 65;

    /// <summary>The glyph the format 0 subtable maps its code to.</summary>
    private const int ByteGlyph = 7;

    /// <summary>The length of the header of a format 0 subtable.</summary>
    private const int ByteHeader = 6;

    /// <summary>Verifies the glyph a code maps to in each subtable format.</summary>
    /// <param name="table">The subtable as table text.</param>
    /// <param name="code">The code.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Segmented, 65, 5)]
    [Arguments(Segmented, 66, 0)]
    [Arguments(Segmented, 67, 9)]
    [Arguments(Segmented, 64, 0)]
    [Arguments(Segmented, 68, 0)]
    [Arguments(Segmented, 65_535, 0)]
    [Arguments(Segmented, 65_536, 0)]
    [Arguments(Delta, 65, 1)]
    [Arguments(Delta, 66, 2)]
    [Arguments(Trimmed, 65, 7)]
    [Arguments(Trimmed, 67, 9)]
    [Arguments(Trimmed, 64, 0)]
    [Arguments(Trimmed, 68, 0)]
    [Arguments(Groups, 65, 10)]
    [Arguments(Groups, 66, 11)]
    [Arguments(Groups, 205, 55)]
    [Arguments(Groups, 100, 0)]
    [Arguments(Groups, 64, 0)]
    [Arguments(Groups, 300, 0)]
    [Arguments(Constant, 66, 10)]
    [Arguments(Constant, 205, 50)]
    [Arguments(Constant, 100, 0)]
    [Arguments("2 0 0", 65, 0)]
    [Arguments("14 0 0", 65, 0)]
    [Arguments(Unterminated, 66, 2)]
    [Arguments(Unterminated, 100, 0)]
    public async Task Lookup_MapsCodes(string table, int code, int glyph)
    {
        var data = TableAssembler.Assemble(table);

        await Assert.That(TrueTypeCmap.Lookup(data, 0, code)).IsEqualTo(glyph);
    }

    /// <summary>Verifies the byte encoding format, and that a code past its 256 entries maps to nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lookup_ByteFormat_MapsLowCodes()
    {
        var data = new byte[ByteHeader + ByteCodes];
        data[ByteHeader + ByteCode] = ByteGlyph;

        await Assert.That(TrueTypeCmap.Lookup(data, 0, ByteCode)).IsEqualTo(ByteGlyph);
        await Assert.That(TrueTypeCmap.Lookup(data, 0, ByteCodes)).IsEqualTo(0);
        await Assert.That(TrueTypeCmap.IsSupported(data, 0)).IsTrue();
    }

    /// <summary>Verifies that no table or no code maps to nothing, and that tables that point outside their data throw.</summary>
    /// <param name="table">The subtable as table text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("12 0 i:0 i:0 i:9 i:65 i:67 i:10")]
    [Arguments("12 0 i:0 i:0 i:1 i:65 i:67 i:4294967295")]
    [Arguments("13 0 i:0 i:0 i:1 i:65 i:67 i:4294967295")]
    public async Task Lookup_DamagedGroups_Throw(string table)
    {
        var data = TableAssembler.Assemble(table);

        await Assert.That(() => TrueTypeCmap.Lookup(data, 0, ByteCode + 1)).Throws<FontFormatException>();
    }

    /// <summary>Verifies the guards of a lookup: no table, no code, and a table offset past the data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lookup_Guards()
    {
        var data = TableAssembler.Assemble(Trimmed);

        await Assert.That(TrueTypeCmap.Lookup(data, -1, ByteCode)).IsEqualTo(0);
        await Assert.That(TrueTypeCmap.Lookup(data, 0, -1)).IsEqualTo(0);
        await Assert.That(() => TrueTypeCmap.Lookup(data, data.Length, ByteCode)).Throws<FontFormatException>();
        await Assert.That(TrueTypeCmap.IsSupported(data, data.Length)).IsFalse();
        await Assert.That(TrueTypeCmap.IsSupported(data, -1)).IsFalse();
    }

    /// <summary>Verifies which slot of the selection a record fills, and that a second record for a filled slot is ignored.</summary>
    /// <param name="records">The records as platform and encoding pairs separated by semicolons.</param>
    /// <param name="slots">The slots that are filled: F full Unicode, B basic Unicode, S symbol, M Macintosh.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("3 10", "F")]
    [Arguments("3 1", "B")]
    [Arguments("3 0", "S")]
    [Arguments("1 0", "M")]
    [Arguments("0 4", "F")]
    [Arguments("0 3", "B")]
    [Arguments("0 0", "B")]
    [Arguments("1 1", "")]
    [Arguments("2 0", "")]
    [Arguments("3 10;3 10", "F")]
    [Arguments("3 1;3 1", "B")]
    [Arguments("3 0;3 0", "S")]
    [Arguments("1 0;1 0", "M")]
    [Arguments("0 4;0 6", "BF")]
    [Arguments("0 3;0 1", "B")]
    [Arguments("3 10;3 1;3 0;1 0", "BFMS")]
    public async Task Read_ChoosesTheSlots(string records, string slots)
    {
        var pairs = records.Split(';');
        var text = $"0 {pairs.Length} {string.Join(' ', pairs.Select(static pair => $"{pair} [ {Trimmed} ]"))}";
        var data = TableAssembler.Assemble(text);

        var selection = CmapSelection.Read(data, new(0, data.Length));
        var filled = string.Concat(Slot(selection.UnicodeFull, 'F'), Slot(selection.UnicodeBmp, 'B'), Slot(selection.Symbol, 'S'), Slot(selection.Mac, 'M'));

        await Assert.That(string.Concat(filled.Order())).IsEqualTo(string.Concat(slots.Order()));
    }

    /// <summary>Verifies that a record whose subtable is outside the table throws, and that a subtable of a format that is not read is skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_DamagedRecords()
    {
        var outside = TableAssembler.Assemble("0 1 3 1 i:4000");
        var unreadable = TableAssembler.Assemble("0 1 3 1 [ 2 0 0 ]");

        await Assert.That(() => CmapSelection.Read(outside, new(0, outside.Length))).Throws<FontFormatException>();
        await Assert.That(CmapSelection.Read(unreadable, new(0, unreadable.Length))).IsEqualTo(CmapSelection.None);
    }

    /// <summary>Names a slot of a selection when it is filled.</summary>
    /// <param name="offset">The slot's subtable offset, or -1.</param>
    /// <param name="name">The slot's letter.</param>
    /// <returns>The letter, or nothing.</returns>
    private static string Slot(int offset, char name) => offset >= 0 ? name.ToString() : string.Empty;
}
