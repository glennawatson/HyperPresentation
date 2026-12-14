// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Builds TrueType fonts with any simple and composite glyphs, any character maps and any metrics, alone or in a collection,
/// damages them, and reads everything from them. Reading may fail only as a bad font.
/// </summary>
public sealed class SyntheticFontFuzzTests
{
    /// <summary>The most glyphs in one font.</summary>
    private const int MostGlyphs = 5;

    /// <summary>The most parts of one composite glyph and subtables of one character map.</summary>
    private const int MostParts = 3;

    /// <summary>The most bytes of a glyph's points.</summary>
    private const int MostPoints = 48;

    /// <summary>The most characters or segments in one character map subtable.</summary>
    private const int MostSegments = 4;

    /// <summary>The size text is drawn at.</summary>
    private const int Size = 16;

    /// <summary>The length of the metrics headers and of an OS/2 table.</summary>
    private const int MetricsBytes = 100;

    /// <summary>The bytes of a glyph's header after its contour count.</summary>
    private const int BoundsBytes = 8;

    /// <summary>The length of the byte encoding table's glyph array.</summary>
    private const int ByteGlyphs = 256;

    /// <summary>The segment mapping format.</summary>
    private const int Segmented = 0x4;

    /// <summary>The group formats.</summary>
    private const int Coverage = 0xC;

    /// <summary>The group format that maps a whole group to one glyph.</summary>
    private const int ManyToOne = 0xD;

    /// <summary>The length of a head table.</summary>
    private const int HeadBytes = 0x36;

    /// <summary>Where a head table gives the units per em.</summary>
    private const int HeadEm = 0x12;

    /// <summary>Where a head table says whether glyph locations are long.</summary>
    private const int HeadLocaFormat = 0x32;

    /// <summary>The platforms of character maps, mostly Windows.</summary>
    private static readonly int[] PlatformChoices = [0x0, 0x1, 0x3, 0x3, 0x3];

    /// <summary>The encodings of character maps.</summary>
    private static readonly int[] EncodingChoices = [0x0, 0x0, 0x1, 0x3, 0x4, 0x6, 0xA];

    /// <summary>The subtable formats, one of them unsupported.</summary>
    private static readonly int[] FormatChoices = [0x0, 0x4, 0x6, 0xC, 0xD, 0xE];

    /// <summary>The units per em, some out of range.</summary>
    private static readonly int[] EmChoices = [0x3E8, 0x800, 0x10, 0x0, 0xFFFF];

    /// <summary>The characters the maps and texts use: Latin, symbol, ideograph and astral ones.</summary>
    private static readonly int[] Codes = [0x20, 0x41, 0x42, 0x43, 0x7E, 0xE9, 0x4E00, 0xF020, 0xF041, 0xFFFF, 0x1F600, 0x10FFFF];

    /// <summary>The flags a composite part may have: words, offsets, scales, more parts and how offsets scale.</summary>
    private static readonly int[] PartFlags = [0x0001, 0x0002, 0x0008, 0x0040, 0x0080, 0x0800, 0x1000];

    /// <summary>Gets a glyph with contours, instructions and any point data.</summary>
    private static Gen<byte[]> Simple { get; } = Gen.Select(
        Gen.Int[0, MostParts],
        Gen.Int[0, MostPoints / BoundsBytes].Array[MostParts],
        Gen.Bool,
        Gen.Int[0, MostParts],
        Gen.Byte.Array[0, MostPoints],
        static (contours, ends, sorted, instructions, points) =>
        {
            var bytes = new List<byte>();
            U16(bytes, contours);
            bytes.AddRange(new byte[BoundsBytes]);
            var chosen = ends.Take(contours).ToArray();
            if (sorted)
            {
                Array.Sort(chosen);
            }

            foreach (var end in chosen)
            {
                U16(bytes, end);
            }

            U16(bytes, instructions);
            bytes.AddRange(new byte[instructions]);
            bytes.AddRange(points);
            return bytes.ToArray();
        });

    /// <summary>Gets one part of a composite glyph: its flags, the glyph it draws and the numbers after them.</summary>
    private static Gen<Part> Parts { get; } = Gen.Select(
        Gen.Int[0, (1 << (BoundsBytes - 1)) - 1],
        Gen.Int[0, MostGlyphs],
        Gen.Byte.Array[MostParts * MostSegments],
        static (chosen, glyph, numbers) => new Part(PartFlags.Where((_, bit) => (chosen & (1 << bit)) != 0).Sum(), glyph, numbers));

    /// <summary>Gets a glyph made of other glyphs, sometimes cut short.</summary>
    private static Gen<byte[]> Composite { get; } = Gen.Select(
        Parts.Array[1, MostParts],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, MostPoints])),
        static (parts, keep) =>
        {
            var bytes = new List<byte>();
            U16(bytes, -1);
            bytes.AddRange(new byte[BoundsBytes]);
            foreach (var part in parts)
            {
                U16(bytes, part.Flags);
                U16(bytes, part.Glyph);
                var words = (part.Flags & 0x0001) != 0 ? MostSegments : 1 + 1;
                var scale = (part.Flags & 0x0008) != 0 ? 1 + 1 : 0;
                var two = (part.Flags & 0x0040) != 0 ? MostSegments : 0;
                var four = (part.Flags & 0x0080) != 0 ? BoundsBytes : 0;
                bytes.AddRange(part.Numbers.Take(words + Math.Max(scale, Math.Max(two, four))));
            }

            return bytes.Take(keep).ToArray();
        });

    /// <summary>Gets a glyph.</summary>
    private static Gen<byte[]> Glyph { get; } = Gen.Frequency(
        (FuzzCounts.Rare, Gen.Const(Array.Empty<byte>())),
        (FuzzCounts.Common, Simple),
        (FuzzCounts.Common, Composite),
        (FuzzCounts.Rare, Gen.Byte.Array[1, BoundsBytes + BoundsBytes]));

    /// <summary>Gets one character map subtable with the platform it is for.</summary>
    private static Gen<Subtable> Subtables { get; } = Gen.Select(
        Gen.OneOf(PlatformChoices),
        Gen.OneOf(EncodingChoices),
        Gen.OneOf(FormatChoices),
        Gen.Select(Gen.Int[0, Codes.Length - 1], Gen.Int[-1, MostSegments], Gen.Int[0, MostGlyphs]).Array[0, MostSegments],
        static (platform, encoding, format, ranges) => new Subtable(platform, encoding, Map(format, ranges)));

    /// <summary>Gets a font's tables.</summary>
    private static Gen<SfntTable[]> Tables { get; } = Gen.Select(
        Gen.Select(Glyph.Array[1, MostGlyphs], Gen.Bool),
        Subtables.Array[0, MostParts],
        Gen.Select(Gen.OneOf(EmChoices), Gen.Int[0, MostGlyphs + 1]),
        Gen.Byte.Array[0, MetricsBytes].Array[1 + 1 + 1],
        Gen.Int[0, (1 << (MostSegments + 1)) - 1],
        static (glyphs, maps, numbers, metrics, keep) =>
        {
            var head = new byte[HeadBytes];
            BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(HeadEm), (ushort)numbers.Item1);
            BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(HeadLocaFormat), (ushort)(glyphs.Item2 ? 1 : 0));
            var maxp = new List<byte> { 0, 1, 0, 0 };
            U16(maxp, numbers.Item2);
            List<SfntTable> tables = [new("head", head), new("maxp", [.. maxp])];
            tables.AddRange(SfntBuilder.Glyphs(glyphs.Item2, [.. glyphs.Item1.Select(static glyph => glyph.Length == 0 ? string.Empty : $"hex:{Convert.ToHexString(glyph)}")]));
            tables.Add(new("cmap", CharacterMap(maps)));
            SfntTable[] optional = [new("hhea", metrics[0]), new("hmtx", metrics[1]), new("OS/2", metrics[1 + 1]), new("kern", Kerning(metrics[0]))];
            tables.AddRange(optional.Where((_, bit) => (keep & (1 << bit)) == 0));
            return tables.ToArray();
        });

    /// <summary>Verifies every read of any font, alone or in a collection and damaged or not, gives a value or fails as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFont_ReadsOrFailsAsBadFont()
    {
        var checkedCases = 0;
        var folder = Directory.CreateTempSubdirectory();
        var text = Gen.Int[0, Codes.Length - 1].Array[0, MostGlyphs].Select(static picks => string.Concat(picks.Select(static pick => char.ConvertFromUtf32(Codes[pick]))));
        var damage = Gen.Select(Gen.Int[0, int.MaxValue], Gen.Byte).Array[0, 1 + 1];
        var cut = Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, 512]));
        try
        {
            Gen.Select(Tables.Array[1, 1 + 1], Gen.Bool, damage, cut, text, Gen.Int[-1, 1 + 1]).Sample(
                (faces, collection, changes, keep, written, face) =>
                {
                    var file = Path.Combine(folder.FullName, $"{Interlocked.Increment(ref checkedCases)}.ttf");
                    var bytes = collection ? SfntBuilder.Collection(faces) : SfntBuilder.Build(faces[0]);
                    foreach (var (at, value) in changes)
                    {
                        bytes[at % bytes.Length] = value;
                    }

                    var kept = bytes[..Math.Min(keep, bytes.Length)];
                    File.WriteAllBytes(file, kept);
                    var found = ReadFile(file, written);
                    File.Delete(file);
                    return found && ReadFace(kept, collection ? face : 0, written);
                },
                iter: FuzzCounts.Iterations + FuzzCounts.Iterations);
        }
        finally
        {
            folder.Delete(true);
        }

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a lookup in any subtable, at any offset and for any code, gives a glyph or fails as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySubtable_LooksUpOrFailsAsBadFont()
    {
        var checkedCases = 0;
        Gen.Select(Subtables, Gen.Int[-1, MostPoints], Gen.OneOf(Gen.Int[-1, ByteGlyphs], Gen.OneOf(Codes)), Gen.Int[0, MostPoints]).Sample(
            (subtable, table, code, cut) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bytes = subtable.Data.AsSpan(0, Math.Max(subtable.Data.Length - cut, 0));
                try
                {
                    _ = TrueTypeCmap.IsSupported(bytes, table);
                    return TrueTypeCmap.Lookup(bytes, table, code) >= 0;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a bad font failure keeps any message and cause.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessage_IsKeptByTheFailure()
    {
        var checkedCases = 0;
        Gen.String.Sample(message =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var cause = new InvalidDataException(message);
            var failure = new FontFormatException(message, cause);
            return failure.Message == message && failure.InnerException == cause
                && new FontFormatException(message).Message == message && new FontFormatException().Message.Length > 0;
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Asks a font file which face has each character of a text.</summary>
    /// <param name="file">The file.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when every answer named a face or none.</returns>
    private static bool ReadFile(string file, string text)
    {
        using var handle = File.OpenHandle(file);
        try
        {
            foreach (var rune in text.EnumerateRunes())
            {
                if (SfntFileCmap.FaceWith(handle, rune, MostParts) is < -1 or >= MostParts)
                {
                    return false;
                }
            }
        }
        catch (FontFormatException)
        {
            // A file damaged badly enough is reported.
        }

        return true;
    }

    /// <summary>Opens a face and reads every glyph, width and map from it.</summary>
    /// <param name="bytes">The font.</param>
    /// <param name="face">The face.</param>
    /// <param name="text">A text to shape and draw.</param>
    /// <returns><see langword="true"/> when it read, or failed only as a bad font.</returns>
    private static bool ReadFace(byte[] bytes, int face, string text)
    {
        try
        {
            _ = FontFace.FaceCount(bytes);
            if (TrueTypeProgram.TryParse(bytes, face, out var program))
            {
                _ = program.Table(SfntDirectory.Cmap).Length;
                _ = program.HasCffOutlines;
                foreach (var code in Codes)
                {
                    _ = program.GetGlyphByUnicode(code);
                }
            }

            if (FontFace.Open(bytes, face) is not { } opened)
            {
                return true;
            }

            var outlines = new ImagePath();
            for (var glyph = 0; glyph <= MostGlyphs; glyph++)
            {
                opened.DrawGlyph(glyph, Size, new(0, Size), outlines);
                _ = opened.Advance(glyph, Size);
            }

            var shaped = new List<ShapedGlyph>();
            opened.Shape(text, shaped);
            opened.Draw(text, Size, new(0, Size), outlines);
            _ = opened.HasAll(text) && opened.Measure(text, Size) > 0;
            return float.IsFinite(opened.Ascent(Size)) && float.IsFinite(opened.Descent(Size));
        }
        catch (FontFormatException)
        {
            return true;
        }
    }

    /// <summary>Writes a kerning table whose subtables take their lengths and coverage from any bytes.</summary>
    /// <param name="seed">The bytes.</param>
    /// <returns>The table.</returns>
    private static byte[] Kerning(byte[] seed)
    {
        var bytes = new List<byte> { 0, 0 };
        U16(bytes, seed.Length % MostParts);
        foreach (var value in seed.Take(MostParts))
        {
            U16(bytes, 0);
            U16(bytes, MostParts * BoundsBytes);
            U16(bytes, value & 0x0707);
            U16(bytes, value & 1);
            bytes.AddRange(new byte[BoundsBytes]);
        }

        return [.. bytes];
    }

    /// <summary>Writes a character map with its subtables after its records.</summary>
    /// <param name="subtables">The subtables.</param>
    /// <returns>The table.</returns>
    private static byte[] CharacterMap(Subtable[] subtables)
    {
        var bytes = new List<byte> { 0, 0 };
        U16(bytes, subtables.Length);
        var offset = bytes.Count + (subtables.Length * BoundsBytes);
        foreach (var subtable in subtables)
        {
            U16(bytes, subtable.Platform);
            U16(bytes, subtable.Encoding);
            U32(bytes, offset);
            offset += subtable.Data.Length;
        }

        foreach (var subtable in subtables)
        {
            bytes.AddRange(subtable.Data);
        }

        return [.. bytes];
    }

    /// <summary>Writes a character map subtable.</summary>
    /// <param name="format">The subtable format.</param>
    /// <param name="ranges">Each range's first code, length less one and glyph.</param>
    /// <returns>The subtable.</returns>
    private static byte[] Map(int format, (int Code, int Length, int Glyph)[] ranges)
    {
        var sorted = ranges.Select(static range => new Range(Codes[range.Code], Codes[range.Code] + range.Length, range.Glyph)).OrderBy(static range => range.First).ToArray();
        var bytes = new List<byte>();
        U16(bytes, format);
        if (format is Coverage or ManyToOne)
        {
            U16(bytes, 0);
            U32(bytes, 0);
            U32(bytes, 0);
            U32(bytes, sorted.Length);
            foreach (var range in sorted)
            {
                U32(bytes, range.First);
                U32(bytes, range.Last);
                U32(bytes, range.Glyph == MostGlyphs ? int.MaxValue : range.Glyph);
            }

            return [.. bytes];
        }

        U16(bytes, 0);
        U16(bytes, 0);
        if (format == Segmented)
        {
            Segments(bytes, sorted);
        }
        else if (format == 0)
        {
            var glyphs = new byte[ByteGlyphs];
            foreach (var range in sorted)
            {
                glyphs[range.First % ByteGlyphs] = (byte)range.Glyph;
            }

            bytes.AddRange(glyphs);
        }
        else if (sorted.Length > 0)
        {
            // A trimmed table, whose first range gives its first code and glyphs.
            U16(bytes, sorted[0].First);
            U16(bytes, sorted.Length);
            foreach (var range in sorted)
            {
                U16(bytes, range.Glyph);
            }
        }

        return [.. bytes];
    }

    /// <summary>Writes the segments of a segment mapping, some with their glyphs in the array after them.</summary>
    /// <param name="bytes">The subtable so far.</param>
    /// <param name="ranges">The ranges, in order.</param>
    private static void Segments(List<byte> bytes, Range[] ranges)
    {
        U16(bytes, ranges.Length * (1 + 1));
        bytes.AddRange(new byte[1 + 1 + 1 + 1 + 1 + 1]);
        foreach (var range in ranges)
        {
            U16(bytes, range.Last);
        }

        U16(bytes, 0);
        foreach (var range in ranges)
        {
            U16(bytes, range.First);
        }

        foreach (var range in ranges)
        {
            U16(bytes, range.Glyph);
        }

        for (var i = 0; i < ranges.Length; i++)
        {
            // An odd glyph reads through the glyph array, which starts after the last offset.
            U16(bytes, (ranges[i].Glyph & 1) == 0 ? 0 : (ranges.Length - i) * (1 + 1));
        }

        for (var i = 0; i < MostSegments; i++)
        {
            U16(bytes, i);
        }
    }

    /// <summary>Appends a big-endian 16 bit number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The number.</param>
    private static void U16(List<byte> bytes, int value)
    {
        bytes.Add((byte)(value >> BoundsBytes));
        bytes.Add((byte)value);
    }

    /// <summary>Appends a big-endian 32 bit number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The number.</param>
    private static void U32(List<byte> bytes, int value)
    {
        U16(bytes, value >> (BoundsBytes + BoundsBytes));
        U16(bytes, value);
    }

    /// <summary>One part of a composite glyph.</summary>
    /// <param name="Flags">The part's flags.</param>
    /// <param name="Glyph">The glyph it draws.</param>
    /// <param name="Numbers">The offsets and scale.</param>
    private sealed record Part(int Flags, int Glyph, byte[] Numbers);

    /// <summary>One character map subtable.</summary>
    /// <param name="Platform">The platform.</param>
    /// <param name="Encoding">The encoding.</param>
    /// <param name="Data">The subtable.</param>
    private sealed record Subtable(int Platform, int Encoding, byte[] Data);

    /// <summary>One run of codes.</summary>
    /// <param name="First">The first code.</param>
    /// <param name="Last">The last code.</param>
    /// <param name="Glyph">The first glyph.</param>
    private sealed record Range(int First, int Last, int Glyph);
}
