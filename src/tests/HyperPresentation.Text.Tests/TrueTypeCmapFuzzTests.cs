// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the cmap reader subtables of every format built by an independent writer, damaged subtables and any code.</summary>
public sealed class TrueTypeCmapFuzzTests
{
    /// <summary>The number of codes a format 0 subtable maps.</summary>
    private const int ByteCodes = 256;

    /// <summary>The most codes in a generated subtable.</summary>
    private const int MostCodes = 12;

    /// <summary>The largest code looked up.</summary>
    private const int LargestCode = 70_000;

    /// <summary>The largest code a format 4 subtable can map.</summary>
    private const int LargestBmpCode = 0xFFFF;

    /// <summary>The bytes of the header of a format 6 subtable.</summary>
    private const int TrimmedHeader = 10;

    /// <summary>The bytes of the header of a format 12 or 13 subtable.</summary>
    private const int GroupHeader = 16;

    /// <summary>The bytes of the header of a format 4 subtable before the segments.</summary>
    private const int SegmentHeader = 14;

    /// <summary>The most segments or groups.</summary>
    private const int MostGroups = 4;

    /// <summary>The raw numbers each segment or group is made from.</summary>
    private const int RawPerGroup = 2;

    /// <summary>The 16 bit arrays a format 4 segment has an entry in: ends, starts, deltas and range offsets.</summary>
    private const int ShortsPerSegment = 4;

    /// <summary>The 32 bit numbers a format 12 or 13 group is made of.</summary>
    private const int WordsPerGroup = 3;

    /// <summary>The offset of the end codes in a format 4 subtable.</summary>
    private const int EndCodesOffset = 14;

    /// <summary>The format numbers the reader supports.</summary>
    private static readonly int[] SupportedFormats = [0, 4, 6, 12, 13];

    /// <summary>Verifies a format 0 subtable gives the glyph byte of each code below 256, and nothing above.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyByteTable_MapsItsCodes()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[ByteCodes], Gen.Int[0, LargestCode], Gen.Int[0, 1]).Sample(
            (glyphs, code, lead) =>
            {
                _ = cases.Add();
                byte[] table = [.. new byte[lead], 0, 0, 1, 0, 0, 0, .. glyphs];
                var data = table.AsSpan();
                return TrueTypeCmap.IsSupported(data, lead) == (code >= 0)
                    && TrueTypeCmap.Lookup(data, lead, code) == (code < ByteCodes ? glyphs[code] : 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a format 6 subtable gives the glyph listed for a code in its range, and zero outside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTrimmedTable_MapsItsRange()
    {
        var cases = new CaseCount();
        var glyphs = Gen.UShort.Array[0, MostCodes];
        Gen.Select(glyphs, Gen.Int[0, LargestBmpCode], Gen.Int[0, LargestBmpCode]).Sample(
            (listed, first, code) =>
            {
                _ = cases.Add();
                var table = new byte[TrimmedHeader + (listed.Length * sizeof(ushort))];
                BinaryPrimitives.WriteUInt16BigEndian(table, (ushort)CmapFormat.Trimmed);
                BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(sizeof(uint) + sizeof(ushort)), (ushort)first);
                BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(sizeof(uint) + sizeof(ushort) + sizeof(ushort)), (ushort)listed.Length);
                for (var i = 0; i < listed.Length; i++)
                {
                    BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(TrimmedHeader + (i * sizeof(ushort))), listed[i]);
                }

                var probe = (code % (listed.Length + 1)) + first;
                var index = probe - first;
                return TrueTypeCmap.Lookup(table, 0, probe) == (index >= 0 && index < listed.Length ? listed[index] : 0)
                    && TrueTypeCmap.Lookup(table, 0, first - 1) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a format 4 subtable of ranges with a delta maps each code in a range to the code plus the delta, and any other code to zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySegmentTable_MapsItsRanges()
    {
        var cases = new CaseCount();
        var spans = Gen.UShort.Array[RawPerGroup * MostGroups].Select(MakeSegments);
        Gen.Select(spans, Gen.Int[0, LargestBmpCode + 1], Gen.Bool).Sample(
            (segments, code, nearEdge) =>
            {
                _ = cases.Add();
                var table = SegmentTable(segments);
                var probe = nearEdge && segments.Length > 0 ? segments[code % segments.Length].Start + (code & 1) - 1 : code;
                return TrueTypeCmap.Lookup(table, 0, probe) == SegmentGlyph(segments, probe) && TrueTypeCmap.Lookup(table, 0, LargestBmpCode + 1) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a format 12 subtable counts glyphs up across a group and a format 13 subtable gives the whole group one glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGroupTable_MapsItsGroups()
    {
        var cases = new CaseCount();
        var groups = Gen.UInt[0, LargestCode].Array[RawPerGroup * MostGroups].Select(MakeGroups);
        Gen.Select(groups, Gen.Int[0, LargestCode + 1], Gen.Bool, Gen.Bool).Sample(
            (made, code, constant, nearEdge) =>
            {
                _ = cases.Add();
                var table = GroupTable(made, constant);
                var probe = nearEdge && made.Length > 0 ? (int)made[code % made.Length].Start + (code & 1) - 1 : code;
                return TrueTypeCmap.IsSupported(table, 0) && TrueTypeCmap.Lookup(table, 0, probe) == GroupGlyph(made, probe, constant);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a subtable is supported exactly for the five formats the reader knows, and a table offset outside the data is not supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFormatNumber_IsSupportedOnlyIfKnown()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, ushort.MaxValue], FuzzValues.Int).Sample(
            (format, offset) =>
            {
                _ = cases.Add();
                byte[] data = [(byte)(format >> 8), (byte)format, 0, 0];
                var known = Array.IndexOf(SupportedFormats, format) >= 0;
                return TrueTypeCmap.IsSupported(data, 0) == known && ((uint)offset < (uint)data.Length || !TrueTypeCmap.IsSupported(data, offset));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies damaged subtables and any offset and code are looked up or fail as a bad font, and nothing else is thrown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedTable_IsLookedUpOrFailsAsABadFont()
    {
        var cases = new CaseCount();
        var valid = Gen.UInt[0, LargestCode].Array[RawPerGroup * MostGroups].Select(static raw => GroupTable(MakeGroups(raw), false));
        Gen.Select(DamagedBytes.Of(valid), FuzzValues.Int, Gen.Int[-1, LargestCode]).Sample(
            (data, offset, code) =>
            {
                _ = cases.Add();
                try
                {
                    return TrueTypeCmap.Lookup(data, offset, code) >= 0;
                }
                catch (FontFormatException)
                {
                    return offset >= 0 && code >= 0;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1));

        await cases.AssertRanAsync();
    }

    /// <summary>Makes ordered, separate segments from raw numbers.</summary>
    /// <param name="raw">Twice as many numbers as segments; each pair gives a start and a length, and one more gives a delta.</param>
    /// <returns>The segments, in order of their codes.</returns>
    private static Segment[] MakeSegments(ushort[] raw)
    {
        var segments = new List<Segment>();
        var next = 0;
        for (var i = 0; i + 1 < raw.Length && next < LargestBmpCode; i += RawPerGroup)
        {
            var start = Math.Min(next + (raw[i] % MostCodes), LargestBmpCode - 1);
            var end = Math.Min(start + (raw[i + 1] % MostCodes), LargestBmpCode - 1);
            segments.Add(new(start, end, raw[i] ^ raw[i + 1]));
            next = end + 1;
        }

        return [.. segments];
    }

    /// <summary>Writes a format 4 subtable of segments that all use a delta.</summary>
    /// <param name="segments">The segments, in order.</param>
    /// <returns>The subtable bytes.</returns>
    private static byte[] SegmentTable(Segment[] segments)
    {
        var count = segments.Length + 1;
        var table = new byte[SegmentHeader + (count * sizeof(ushort) * ShortsPerSegment) + sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(table, (ushort)CmapFormat.Segment);
        BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(sizeof(uint) + sizeof(ushort)), (ushort)(count * sizeof(ushort)));
        const int ends = EndCodesOffset;
        var starts = ends + (count * sizeof(ushort)) + sizeof(ushort);
        var deltas = starts + (count * sizeof(ushort));
        for (var i = 0; i < count; i++)
        {
            var segment = i < segments.Length ? segments[i] : new(LargestBmpCode, LargestBmpCode, 1);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(ends + (i * sizeof(ushort))), (ushort)segment.End);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(starts + (i * sizeof(ushort))), (ushort)segment.Start);
            BinaryPrimitives.WriteUInt16BigEndian(table.AsSpan(deltas + (i * sizeof(ushort))), (ushort)segment.Delta);
        }

        return table;
    }

    /// <summary>Makes ordered, separate groups from raw numbers.</summary>
    /// <param name="raw">Twice as many numbers as groups.</param>
    /// <returns>The groups, in order of their codes.</returns>
    private static Group[] MakeGroups(uint[] raw)
    {
        var groups = new List<Group>();
        uint next = 0;
        for (var i = 0; i + 1 < raw.Length; i += RawPerGroup)
        {
            var start = next + (raw[i] % MostCodes);
            var end = start + (raw[i + 1] % MostCodes);
            groups.Add(new(start, end, raw[i] + raw[i + 1]));
            next = end + 1;
        }

        return [.. groups];
    }

    /// <summary>Writes a format 12 or 13 subtable.</summary>
    /// <param name="groups">The groups, in order.</param>
    /// <param name="constant">Whether to write format 13, where a group has one glyph.</param>
    /// <returns>The subtable bytes.</returns>
    private static byte[] GroupTable(Group[] groups, bool constant)
    {
        var table = new byte[GroupHeader + (groups.Length * sizeof(uint) * WordsPerGroup)];
        BinaryPrimitives.WriteUInt16BigEndian(table, (ushort)(constant ? CmapFormat.ManyToOne : CmapFormat.Coverage));
        BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(GroupHeader - sizeof(uint)), (uint)groups.Length);
        for (var i = 0; i < groups.Length; i++)
        {
            var at = GroupHeader + (i * sizeof(uint) * WordsPerGroup);
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(at), groups[i].Start);
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(at + sizeof(uint)), groups[i].End);
            BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(at + (sizeof(uint) * RawPerGroup)), groups[i].Glyph);
        }

        return table;
    }

    /// <summary>Finds the glyph of a code by looking at each segment in turn, the plain way.</summary>
    /// <param name="segments">The segments.</param>
    /// <param name="code">The code.</param>
    /// <returns>The glyph, or zero when no segment holds the code.</returns>
    private static int SegmentGlyph(Segment[] segments, int code)
    {
        foreach (var segment in segments)
        {
            if (code >= segment.Start && code <= segment.End)
            {
                return (code + segment.Delta) & LargestBmpCode;
            }
        }

        return 0;
    }

    /// <summary>Finds the glyph of a code by looking at each group in turn, the plain way.</summary>
    /// <param name="groups">The groups.</param>
    /// <param name="code">The code.</param>
    /// <param name="constant">Whether every code of a group has the group's glyph.</param>
    /// <returns>The glyph, or zero when no group holds the code.</returns>
    private static int GroupGlyph(Group[] groups, int code, bool constant)
    {
        foreach (var group in groups)
        {
            if (code >= group.Start && code <= group.End)
            {
                return (int)(group.Glyph + (constant ? 0 : (uint)code - group.Start));
            }
        }

        return 0;
    }

    /// <summary>A format 4 segment.</summary>
    /// <param name="Start">The first code.</param>
    /// <param name="End">The last code.</param>
    /// <param name="Delta">The number added to a code to give its glyph.</param>
    private sealed record Segment(int Start, int End, int Delta);

    /// <summary>A format 12 or 13 group.</summary>
    /// <param name="Start">The first code.</param>
    /// <param name="End">The last code.</param>
    /// <param name="Glyph">The glyph of the first code, or of every code.</param>
    private sealed record Group(uint Start, uint End, uint Glyph);
}
