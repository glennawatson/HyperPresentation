// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds font files and font collections table by table, then gives the directory reader the files, damaged files and short files.</summary>
public sealed class SfntDirectoryFuzzTests
{
    /// <summary>The most tables in a font.</summary>
    private const int MostTables = 6;

    /// <summary>The most fonts in a collection.</summary>
    private const int MostFaces = 4;

    /// <summary>The size of the data of each table.</summary>
    private const int TableSize = 4;

    /// <summary>How many faces past the last a read may ask for.</summary>
    private const int MostExtraFaces = 8;

    /// <summary>Where a table record keeps the offset of its data.</summary>
    private const int RecordOffsetField = 8;

    /// <summary>Where a table record keeps the length of its data.</summary>
    private const int RecordLengthField = 12;

    /// <summary>Where a collection keeps its number of faces.</summary>
    private const int CollectionCountField = 8;

    /// <summary>The version tag of a collection.</summary>
    private const uint CollectionTag = 0x74746366;

    /// <summary>The size of the header of a collection before its offsets.</summary>
    private const int CollectionHeader = 12;

    /// <summary>The tags that name no known table, which a font's tables are built from.</summary>
    private static readonly uint[] KnownTags =
    [
        SfntDirectory.Head, SfntDirectory.Maxp, SfntDirectory.Hhea, SfntDirectory.Hmtx, SfntDirectory.Loca, SfntDirectory.Glyf, SfntDirectory.Cmap,
        SfntDirectory.Post, SfntDirectory.Os2, SfntDirectory.Cff,
    ];

    /// <summary>The generator of the tags of a font's tables: no tag twice.</summary>
    private static readonly Gen<uint[]> Tags = Gen.Int[0, KnownTags.Length - 1].HashSet[0, MostTables].Select(static picks => picks.Select(static pick => KnownTags[pick]).ToArray());

    /// <summary>Verifies every table of a built font is found with the range it was written with, and a tag that is not in the font finds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFont_FindsItsTablesAndNothingElse()
    {
        var cases = new CaseCount();
        Gen.Select(Tags, Gen.Int[0, MostTables]).Sample(
            (tags, absent) =>
            {
                _ = cases.Add();
                var data = BuildFont(tags, 0);
                var read = SfntDirectory.TryRead(data, 0, out var directory);
                if (tags.Length == 0 || !read)
                {
                    return tags.Length == 0 && !read;
                }

                var found = true;
                for (var i = 0; i < tags.Length; i++)
                {
                    var range = directory.Find(data, tags[i]);
                    found &= range == new TableRange(DataStart(tags.Length) + (i * TableSize), TableSize)
                        && SfntDirectory.FindRecord(data.AsSpan(SfntDirectory.HeaderSize), tags.Length, tags[i]) == range;
                }

                var missing = Array.IndexOf(tags, KnownTags[absent % KnownTags.Length]) < 0;
                return found && directory.TableCount == tags.Length && SfntDirectory.IsFace(BinaryPrimitives.ReadUInt32BigEndian(data))
                    && (!missing || directory.Find(data, KnownTags[absent % KnownTags.Length]).IsEmpty) && SfntDirectory.FaceCount(data) == 1;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every face of a built collection is read at the offset it was written at, and a face past the end is not a font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCollection_ReadsEachFaceAtItsOffset()
    {
        var cases = new CaseCount();
        Gen.Select(Tags.Array[1, MostFaces], Gen.Int[0, MostExtraFaces]).Sample(
            (faces, extra) =>
            {
                _ = cases.Add();
                var data = BuildCollection(faces);
                var ok = SfntDirectory.FaceCount(data) == faces.Length;
                for (var face = 0; face < faces.Length; face++)
                {
                    var read = SfntDirectory.TryRead(data, face, out var directory);
                    var offset = SfntDirectory.FaceOffset(data, face);
                    ok &= read == (faces[face].Length > 0);
                    ok &= !read || (offset == directory.Offset && directory.TableCount == faces[face].Length && !directory.Find(data, faces[face][0]).IsEmpty);
                }

                return ok && !SfntDirectory.TryRead(data, faces.Length + extra, out _) && SfntDirectory.FaceOffset(BuildFont([], 0), extra) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a plain font only has its first face, and a font file with any version but the four the standard names is not a font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVersion_IsAFaceOnlyIfTheStandardNamesIt()
    {
        var cases = new CaseCount();
        Gen.Select(Tags, FuzzNumbers.Mask, Gen.Int[1, MostFaces]).Sample(
            (tags, version, face) =>
            {
                _ = cases.Add();
                var data = BuildFont(tags, 0);
                BinaryPrimitives.WriteUInt32BigEndian(data, version);
                var named = version is 0x00010000 or 0x74727565 or 0x4F54544F;
                var plainCase = !SfntDirectory.TryRead(BuildFont(tags, 0), face, out _);
                return SfntDirectory.IsFace(version) == named && plainCase
                    && (version == CollectionTag || SfntDirectory.TryRead(data, 0, out _) == (named && tags.Length > 0));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a font made of any bytes, or a built font cut short or damaged, is read or refused with the format exception, and never anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_AreReadOrRefusedWithTheFormatException()
    {
        var cases = new CaseCount();
        var damaged = DamagedBytes.Of(Tags.Select(static tags => BuildFont(tags, 0)));
        Gen.Frequency((FuzzCounts.Rare, Gen.Byte.Array[0, FuzzValues.ListLength]), (FuzzCounts.Common, damaged)).Sample(
            data =>
            {
                _ = cases.Add();
                return Reads(data, 0) && Reads(data, 1) && Reads(data, -1) && FaceCountFor(data);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a table directory looked up at an offset that cannot hold a header finds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirectoryPastTheData_FindsNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, FuzzValues.ListLength], FuzzNumbers.Number, Gen.Int[0, MostTables], FuzzNumbers.Mask).Sample(
            (data, offset, count, tag) =>
            {
                _ = cases.Add();
                var directory = new SfntDirectory(Math.Abs(offset % FuzzValues.IndexLimit) + data.Length, count);
                return directory.Find(data, tag).IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Gets the offset of the first table's data in a font with a number of tables.</summary>
    /// <param name="tableCount">The number of tables.</param>
    /// <returns>The offset.</returns>
    private static int DataStart(int tableCount) => SfntDirectory.HeaderSize + (tableCount * SfntDirectory.RecordSize);

    /// <summary>Builds a font with a table for each tag, its directory first.</summary>
    /// <param name="tags">The tags.</param>
    /// <param name="at">The offset of the font in the file; the file is padded to it.</param>
    /// <returns>The file bytes.</returns>
    private static byte[] BuildFont(uint[] tags, int at)
    {
        var data = new byte[at + DataStart(tags.Length) + (tags.Length * TableSize)];
        var span = data.AsSpan(at);
        BinaryPrimitives.WriteUInt32BigEndian(span, 0x00010000);
        BinaryPrimitives.WriteUInt16BigEndian(span[SfntDirectory.TableCountOffset..], (ushort)tags.Length);
        for (var i = 0; i < tags.Length; i++)
        {
            var record = span[(SfntDirectory.HeaderSize + (i * SfntDirectory.RecordSize))..];
            BinaryPrimitives.WriteUInt32BigEndian(record, tags[i]);
            BinaryPrimitives.WriteUInt32BigEndian(record[RecordOffsetField..], (uint)(at + DataStart(tags.Length) + (i * TableSize)));
            BinaryPrimitives.WriteUInt32BigEndian(record[RecordLengthField..], TableSize);
        }

        return data;
    }

    /// <summary>Builds a collection whose faces are fonts of the given tags, one after the other.</summary>
    /// <param name="faces">The tags of each face.</param>
    /// <returns>The file bytes.</returns>
    private static byte[] BuildCollection(uint[][] faces)
    {
        var header = CollectionHeader + (faces.Length * sizeof(uint));
        var parts = new List<byte[]>();
        var offsets = new List<int>();
        var next = header;
        foreach (var tags in faces)
        {
            offsets.Add(next);
            var face = BuildFont(tags, next);
            parts.Add(face);
            next = face.Length;
        }

        var data = new byte[next];
        BinaryPrimitives.WriteUInt32BigEndian(data, CollectionTag);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(CollectionCountField), (uint)faces.Length);
        for (var i = 0; i < faces.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(CollectionHeader + (i * sizeof(uint))), (uint)offsets[i]);
            parts[i].AsSpan(offsets[i]).CopyTo(data.AsSpan(offsets[i]));
        }

        return data;
    }

    /// <summary>Reads a face, which may be refused only with the format exception.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="face">The face.</param>
    /// <returns><see langword="true"/> when the read ended as documented.</returns>
    private static bool Reads(byte[] data, int face)
    {
        try
        {
            if (SfntDirectory.TryRead(data, face, out var directory))
            {
                _ = directory.Find(data, SfntDirectory.Head);
            }

            return true;
        }
        catch (FontFormatException)
        {
            return true;
        }
    }

    /// <summary>Counts the faces, which may be refused only with the format exception.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns><see langword="true"/> when the count ended as documented.</returns>
    private static bool FaceCountFor(byte[] data)
    {
        try
        {
            return SfntDirectory.FaceCount(data) >= 0 && SfntDirectory.FaceOffset(data, 0) >= 0;
        }
        catch (FontFormatException)
        {
            return true;
        }
    }
}
