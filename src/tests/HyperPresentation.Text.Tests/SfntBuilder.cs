// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds fonts byte by byte for tests: a table directory around tables a test describes.</summary>
internal static class SfntBuilder
{
    /// <summary>The scaler type of a TrueType font.</summary>
    internal const string TrueType = "\0\u0001\0\0";

    /// <summary>The scaler type of an OpenType font with CFF outlines.</summary>
    internal const string Otto = "OTTO";

    /// <summary>The size of the table directory header.</summary>
    private const int HeaderSize = 12;

    /// <summary>The size of one table record.</summary>
    private const int RecordSize = 16;

    /// <summary>The size tables are padded to.</summary>
    private const int Alignment = 4;

    /// <summary>The size of a collection header with one font.</summary>
    private const int CollectionHeader = 12;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The shift that brings the top byte of a 32 bit value down.</summary>
    private const int TopByteShift = 24;

    /// <summary>The shift that brings the third byte of a 32 bit value down.</summary>
    private const int ThirdByteShift = 16;

    /// <summary>The scale of a short loca entry.</summary>
    private const int ShortScale = 2;

    /// <summary>Builds a TrueType font.</summary>
    /// <param name="tables">The tables.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] Build(params SfntTable[] tables) => Build(TrueType, tables);

    /// <summary>Builds a font.</summary>
    /// <param name="scaler">The four byte scaler type.</param>
    /// <param name="tables">The tables.</param>
    /// <returns>The font bytes.</returns>
    internal static byte[] Build(string scaler, params SfntTable[] tables) => Directory(scaler, 0, tables);

    /// <summary>Builds a font collection.</summary>
    /// <param name="faces">The tables of each face.</param>
    /// <returns>The collection bytes.</returns>
    internal static byte[] Collection(params SfntTable[][] faces)
    {
        var header = CollectionHeader + (faces.Length * sizeof(uint));
        List<byte> bytes = [.. "ttcf"u8, 0, 1, 0, 0, .. Long(faces.Length)];
        var offsets = new List<int>();
        var body = new List<byte>();
        foreach (var face in faces)
        {
            offsets.Add(header + body.Count);
            body.AddRange(Directory(TrueType, header + body.Count, face));
        }

        foreach (var offset in offsets)
        {
            bytes.AddRange(Long(offset));
        }

        bytes.AddRange(body);
        return [.. bytes];
    }

    /// <summary>Builds the glyf and loca tables from glyph records.</summary>
    /// <param name="longLoca">Whether loca holds 32 bit offsets.</param>
    /// <param name="glyphs">The glyph records as table text; empty text makes an empty glyph.</param>
    /// <returns>The glyf table then the loca table.</returns>
    internal static SfntTable[] Glyphs(bool longLoca, params string[] glyphs)
    {
        var glyf = new List<byte>();
        var loca = new List<byte>();
        foreach (var glyph in glyphs)
        {
            AddLocation(loca, glyf.Count, longLoca);
            glyf.AddRange(TableAssembler.Assemble(glyph));
            while (glyf.Count % ShortScale != 0)
            {
                glyf.Add(0);
            }
        }

        AddLocation(loca, glyf.Count, longLoca);
        return [new("glyf", [.. glyf]), new("loca", [.. loca])];
    }

    /// <summary>Gets the bytes of a 32 bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The big-endian bytes.</returns>
    private static byte[] Long(int value) => [(byte)(value >> TopByteShift), (byte)(value >> ThirdByteShift), (byte)(value >> ByteBits), (byte)value];

    /// <summary>Adds a loca entry.</summary>
    /// <param name="loca">The loca bytes.</param>
    /// <param name="offset">The glyph's offset in glyf.</param>
    /// <param name="longLoca">Whether entries are 32 bit.</param>
    private static void AddLocation(List<byte> loca, int offset, bool longLoca)
    {
        if (longLoca)
        {
            loca.AddRange(Long(offset));
        }
        else
        {
            loca.Add((byte)((offset / ShortScale) >> ByteBits));
            loca.Add((byte)(offset / ShortScale));
        }
    }

    /// <summary>Builds a directory and its tables.</summary>
    /// <param name="scaler">The scaler type.</param>
    /// <param name="start">The offset the directory starts at in the file.</param>
    /// <param name="tables">The tables.</param>
    /// <returns>The directory and tables.</returns>
    private static byte[] Directory(string scaler, int start, SfntTable[] tables)
    {
        var bytes = new List<byte>([.. Encoding.Latin1.GetBytes(scaler), (byte)(tables.Length >> ByteBits), (byte)tables.Length, 0, 0, 0, 0, 0, 0]);
        var offset = start + HeaderSize + (tables.Length * RecordSize);
        var body = new List<byte>();
        foreach (var table in tables)
        {
            bytes.AddRange(Encoding.ASCII.GetBytes(table.Tag));
            bytes.AddRange(Long(0));
            bytes.AddRange(Long(offset + body.Count));
            bytes.AddRange(Long(table.Data.Length));
            body.AddRange(table.Data);
            while (body.Count % Alignment != 0)
            {
                body.Add(0);
            }
        }

        bytes.AddRange(body);
        return [.. bytes];
    }
}
