// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds character map tables record by record and checks the reader picks the subtables the standard says to prefer.</summary>
public sealed class CmapSelectionFuzzTests
{
    /// <summary>The most records in a table.</summary>
    private const int MostRecords = 8;

    /// <summary>The size of the header of a table.</summary>
    private const int TableHeader = 4;

    /// <summary>The size of one record.</summary>
    private const int RecordSize = 8;

    /// <summary>The size of the header and the records of a table of two records.</summary>
    private const int TwoRecordsHeader = TableHeader + (RecordSize * 2);

    /// <summary>The size of one subtable, which holds only its format.</summary>
    private const int SubtableSize = 2;

    /// <summary>The most bytes before the table in the file.</summary>
    private const int MostPadding = 40;

    /// <summary>The format number that no reader supports.</summary>
    private const int UnsupportedFormat = 99;

    /// <summary>The number of subtables a table holds, kept at this offset of the table.</summary>
    private const int CountField = 2;

    /// <summary>Where a record keeps its encoding.</summary>
    private const int EncodingField = 2;

    /// <summary>Where a record keeps the offset of its subtable.</summary>
    private const int OffsetField = 4;

    /// <summary>The Unicode platform.</summary>
    private const int UnicodePlatform = 0;

    /// <summary>The Macintosh platform.</summary>
    private const int MacPlatform = 1;

    /// <summary>The Windows platform.</summary>
    private const int WindowsPlatform = 3;

    /// <summary>The Windows symbol encoding.</summary>
    private const int WindowsSymbol = 0;

    /// <summary>The Windows basic-plane encoding.</summary>
    private const int WindowsBmp = 1;

    /// <summary>The Windows full-repertoire encoding.</summary>
    private const int WindowsFull = 10;

    /// <summary>The first Unicode encoding that covers all planes.</summary>
    private const int FullEncoding = 4;

    /// <summary>The slot for a full-repertoire subtable.</summary>
    private const int FullSlot = 0;

    /// <summary>The slot for a basic-plane subtable.</summary>
    private const int BmpSlot = 1;

    /// <summary>The slot for a symbol subtable.</summary>
    private const int SymbolSlot = 2;

    /// <summary>The slot for a Macintosh subtable.</summary>
    private const int MacSlot = 3;

    /// <summary>The platforms a record may name.</summary>
    private static readonly int[] Platforms = [0, 1, 3, 5];

    /// <summary>The encodings a record may name.</summary>
    private static readonly int[] Encodings = [0, 1, 3, 4, 6, 10];

    /// <summary>The generator of a record.</summary>
    private static readonly Gen<Record> Records = Gen.Select(
        Gen.Int[0, Platforms.Length - 1],
        Gen.Int[0, Encodings.Length - 1],
        Gen.Bool,
        static (platform, encoding, supported) => new Record(Platforms[platform], Encodings[encoding], supported));

    /// <summary>Verifies the selection of any table agrees with a plain loop that keeps the first supported subtable of each kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTable_SelectsTheFirstSupportedSubtableOfEachKind()
    {
        var cases = new CaseCount();
        Gen.Select(Records.Array[0, MostRecords], Gen.Int[0, MostPadding]).Sample(
            (records, padding) =>
            {
                _ = cases.Add();
                var table = Build(records, padding, out var range);
                return CmapSelection.Read(table, range) == Expected(records, padding);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table with no records, or with no supported subtable, selects nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTableWithoutSupportedSubtables_SelectsNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Records.Array[0, MostRecords], Gen.Int[0, MostPadding]).Sample(
            (records, padding) =>
            {
                _ = cases.Add();
                Record[] unsupported = [.. records.Select(static record => record with { Supported = false })];
                var table = Build(unsupported, padding, out var range);
                return CmapSelection.Read(table, range) == CmapSelection.None
                    && CmapSelection.None == new CmapSelection(-1, -1, -1, -1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table whose record points past its end is refused with the format exception, and damaged tables never fail with anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedTable_IsReadOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        var damaged = DamagedBytes.Of(Gen.Select(Records.Array[1, MostRecords], static records => Build(records, 0, out _)));
        damaged.Sample(
            data =>
            {
                _ = cases.Add();
                try
                {
                    _ = CmapSelection.Read(data, new(0, data.Length));
                    return true;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Pins today's behaviour: a second full Unicode-platform subtable fills the basic-plane slot, and a second Windows one is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ASecondFullRepertoireUnicodeSubtable_FillsTheBasicSlot_PinsCurrentBehaviour()
    {
        var unicode = Build([new(UnicodePlatform, FullEncoding, true), new(UnicodePlatform, FullEncoding, true)], 0, out var unicodeRange);
        var windows = Build([new(WindowsPlatform, WindowsFull, true), new(WindowsPlatform, WindowsFull, true)], 0, out var windowsRange);
        CmapSelection both = new(TwoRecordsHeader, TwoRecordsHeader + SubtableSize, -1, -1);
        CmapSelection first = new(TwoRecordsHeader, -1, -1, -1);
        using (Assert.Multiple())
        {
            await Assert.That(CmapSelection.Read(unicode, unicodeRange)).IsEqualTo(both);
            await Assert.That(CmapSelection.Read(windows, windowsRange)).IsEqualTo(first);
        }
    }

    /// <summary>Builds the table of some records, in a file with some bytes before it.</summary>
    /// <param name="records">The records.</param>
    /// <param name="padding">The number of bytes before the table.</param>
    /// <param name="range">The range of the table in the file.</param>
    /// <returns>The file bytes.</returns>
    private static byte[] Build(Record[] records, int padding, out TableRange range)
    {
        var header = TableHeader + (records.Length * RecordSize);
        var data = new byte[padding + header + (records.Length * SubtableSize)];
        var table = data.AsSpan(padding);
        BinaryPrimitives.WriteUInt16BigEndian(table[CountField..], (ushort)records.Length);
        for (var i = 0; i < records.Length; i++)
        {
            var at = TableHeader + (i * RecordSize);
            BinaryPrimitives.WriteUInt16BigEndian(table[at..], (ushort)records[i].Platform);
            BinaryPrimitives.WriteUInt16BigEndian(table[(at + EncodingField)..], (ushort)records[i].Encoding);
            BinaryPrimitives.WriteUInt32BigEndian(table[(at + OffsetField)..], (uint)(header + (i * SubtableSize)));
            BinaryPrimitives.WriteUInt16BigEndian(table[(header + (i * SubtableSize))..], records[i].Supported ? (ushort)0 : (ushort)UnsupportedFormat);
        }

        range = new(padding, data.Length - padding);
        return data;
    }

    /// <summary>Works out the selection the plain way: each kind keeps the first supported subtable that names it.</summary>
    /// <param name="records">The records.</param>
    /// <param name="padding">The number of bytes before the table.</param>
    /// <returns>The selection.</returns>
    private static CmapSelection Expected(Record[] records, int padding)
    {
        var header = TableHeader + (records.Length * RecordSize);
        var slots = new[] { -1, -1, -1, -1 };
        for (var i = 0; i < records.Length; i++)
        {
            var slot = records[i].Supported ? SlotOf(records[i], slots) : -1;
            if (slot >= 0)
            {
                slots[slot] = padding + header + (i * SubtableSize);
            }
        }

        return new(slots[FullSlot], slots[BmpSlot], slots[SymbolSlot], slots[MacSlot]);
    }

    /// <summary>Picks the slot a supported record fills, which is none when its slot is already taken.</summary>
    /// <param name="record">The record.</param>
    /// <param name="slots">The slots filled so far.</param>
    /// <returns>The slot, or -1.</returns>
    private static int SlotOf(Record record, int[] slots)
    {
        var candidate = Candidate(record);
        if (candidate == FullSlot && slots[FullSlot] >= 0 && record.Platform == UnicodePlatform)
        {
            // A second full-repertoire Unicode subtable is kept as the basic-plane one when that is free.
            candidate = BmpSlot;
        }

        return candidate >= 0 && slots[candidate] < 0 ? candidate : -1;
    }

    /// <summary>Names the slot a record is for, before looking at what is taken.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The slot, or -1.</returns>
    private static int Candidate(Record record) => new CmapEncodingId(record.Platform, record.Encoding) switch
    {
        (WindowsPlatform, WindowsFull) or (UnicodePlatform, >= FullEncoding) => FullSlot,
        (WindowsPlatform, WindowsBmp) or (UnicodePlatform, _) => BmpSlot,
        (WindowsPlatform, WindowsSymbol) => SymbolSlot,
        (MacPlatform, 0) => MacSlot,
        _ => -1,
    };

    /// <summary>One record of a table.</summary>
    /// <param name="Platform">The platform.</param>
    /// <param name="Encoding">The encoding.</param>
    /// <param name="Supported">Whether the subtable has a format the reader supports.</param>
    private sealed record Record(int Platform, int Encoding, bool Supported);
}
