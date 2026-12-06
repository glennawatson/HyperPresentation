// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Assembles OpenType binary tables from text, so a test states the exact table it feeds a reader. Tokens are separated by
/// spaces: a number is a 16 bit value (negative numbers wrap), <c>b:HH</c> is one byte in hexadecimal, <c>i:N</c> is a 32 bit value,
/// <c>hex:AABB</c> is raw bytes, <c>{ ... }</c> is a child table reached by a 16 bit offset from the start of the table
/// that holds it, <c>[ ... ]</c> is a child reached by a 32 bit offset, and <c>~</c> and <c>~32</c> are null offsets. The
/// macros <c>cov:1,2</c>, <c>covr:1-3,7-9</c>, <c>cdr:1-3=1,7-9=2</c> and <c>cda:5=1,0,2</c> expand to a coverage table, a
/// ranged coverage table, a ranged class definition and an array class definition, each reached by a 16 bit offset.
/// </summary>
internal static class TableAssembler
{
    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The base of the digits of a byte token.</summary>
    private const int HexBase = 16;

    /// <summary>The shift that brings the top byte of a 32 bit value down.</summary>
    private const int TopByteShift = 24;

    /// <summary>The shift that brings the third byte of a 32 bit value down.</summary>
    private const int ThirdByteShift = 16;

    /// <summary>The format number of a ranged coverage table or class definition.</summary>
    private const int RangeFormat = 2;

    /// <summary>The size of a 16 bit offset.</summary>
    private const int ShortOffsetSize = 2;

    /// <summary>The size of a 32 bit offset.</summary>
    private const int LongOffsetSize = 4;

    /// <summary>The size of a 16 bit value.</summary>
    private const int ShortSize = 2;

    /// <summary>Gets the tokens that give plain bytes, by prefix.</summary>
    private static Dictionary<string, Func<string, byte[]>> DataPrefixes { get; } = new(StringComparer.Ordinal)
    {
        ["b:"] = static text => [Convert.ToByte(text, HexBase)],
        ["i:"] = static text => LongBytes(long.Parse(text, CultureInfo.InvariantCulture)),
        ["hex:"] = Convert.FromHexString,
    };

    /// <summary>Gets the tokens that give a child table reached by a 16 bit offset, by prefix.</summary>
    private static Dictionary<string, Func<string, Node>> MacroPrefixes { get; } = new(StringComparer.Ordinal)
    {
        ["cov:"] = Coverage,
        ["covr:"] = RangedCoverage,
        ["cdr:"] = RangedClasses,
        ["cda:"] = ArrayClasses,
    };

    /// <summary>Assembles a table.</summary>
    /// <param name="text">The table as text.</param>
    /// <returns>The table bytes.</returns>
    internal static byte[] Assemble(string text)
    {
        var tokens = text.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        var position = 0;
        var root = ParseBody(tokens, ref position, false);
        var output = new List<byte>();
        Place(root, output);
        return [.. output];
    }

    /// <summary>Gets the bytes of a 16 bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The big-endian bytes.</returns>
    private static byte[] ShortBytes(int value) => [(byte)(value >> ByteBits), (byte)value];

    /// <summary>Gets the bytes of a 32 bit value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The big-endian bytes.</returns>
    private static byte[] LongBytes(long value) =>
        [(byte)(value >> TopByteShift), (byte)(value >> ThirdByteShift), (byte)(value >> ByteBits), (byte)value];

    /// <summary>Gets a null offset.</summary>
    /// <param name="token">The token: <c>~</c> for 16 bits or <c>~32</c> for 32 bits.</param>
    /// <returns>The zero bytes.</returns>
    private static byte[] NullOffset(string token) => token == "~" ? ShortBytes(0) : LongBytes(0);

    /// <summary>Parses tokens up to a closing bracket, or to the end.</summary>
    /// <param name="tokens">The tokens.</param>
    /// <param name="position">The position, advanced past the closing bracket.</param>
    /// <param name="nested">Whether a closing bracket is expected.</param>
    /// <returns>The table.</returns>
    /// <exception cref="FormatException">The brackets do not balance.</exception>
    private static Node ParseBody(string[] tokens, ref int position, bool nested)
    {
        var node = new Node();
        while (position < tokens.Length)
        {
            var token = tokens[position];
            position++;
            if (token is "}" or "]")
            {
                if (!nested)
                {
                    throw new FormatException("Unbalanced bracket in the table text.");
                }

                return node;
            }

            Add(node, token, tokens, ref position);
        }

        return nested ? throw new FormatException("A bracket in the table text is not closed.") : node;
    }

    /// <summary>Adds one token to a table.</summary>
    /// <param name="node">The table.</param>
    /// <param name="token">The token.</param>
    /// <param name="tokens">All tokens.</param>
    /// <param name="position">The position after the token.</param>
    private static void Add(Node node, string token, string[] tokens, ref int position)
    {
        if (token is "{" or "[")
        {
            var child = ParseBody(tokens, ref position, true);
            node.Parts.Add(new(null, child, token == "{" ? ShortOffsetSize : LongOffsetSize));
            return;
        }

        var colon = token.IndexOf(':', StringComparison.Ordinal);
        var prefix = colon > 0 ? token[..(colon + 1)] : string.Empty;
        var argument = colon > 0 ? token[(colon + 1)..] : token;
        if (DataPrefixes.TryGetValue(prefix, out var data))
        {
            node.Parts.Add(new(data(argument), null, 0));
        }
        else if (MacroPrefixes.TryGetValue(prefix, out var macro))
        {
            node.Parts.Add(new(null, macro(argument), ShortOffsetSize));
        }
        else
        {
            node.Parts.Add(new(token.StartsWith('~') ? NullOffset(token) : ShortBytes(int.Parse(token, CultureInfo.InvariantCulture)), null, 0));
        }
    }

    /// <summary>Builds a format 1 coverage table.</summary>
    /// <param name="list">The glyphs separated by commas.</param>
    /// <returns>The table.</returns>
    private static Node Coverage(string list)
    {
        var glyphs = list.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var node = new Node();
        node.Parts.Add(new(ShortBytes(1), null, 0));
        node.Parts.Add(new(ShortBytes(glyphs.Length), null, 0));
        foreach (var glyph in glyphs)
        {
            node.Parts.Add(new(ShortBytes(int.Parse(glyph, CultureInfo.InvariantCulture)), null, 0));
        }

        return node;
    }

    /// <summary>Builds a format 2 coverage table.</summary>
    /// <param name="list">The ranges as first-last separated by commas.</param>
    /// <returns>The table.</returns>
    private static Node RangedCoverage(string list)
    {
        var ranges = list.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var node = new Node();
        node.Parts.Add(new(ShortBytes(RangeFormat), null, 0));
        node.Parts.Add(new(ShortBytes(ranges.Length), null, 0));
        var index = 0;
        foreach (var range in ranges)
        {
            var ends = range.Split('-');
            var first = int.Parse(ends[0], CultureInfo.InvariantCulture);
            var last = int.Parse(ends[1], CultureInfo.InvariantCulture);
            node.Parts.Add(new(ShortBytes(first), null, 0));
            node.Parts.Add(new(ShortBytes(last), null, 0));
            node.Parts.Add(new(ShortBytes(index), null, 0));
            index += last - first + 1;
        }

        return node;
    }

    /// <summary>Builds a format 2 class definition.</summary>
    /// <param name="list">The ranges as first-last=class separated by commas.</param>
    /// <returns>The table.</returns>
    private static Node RangedClasses(string list)
    {
        var ranges = list.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var node = new Node();
        node.Parts.Add(new(ShortBytes(RangeFormat), null, 0));
        node.Parts.Add(new(ShortBytes(ranges.Length), null, 0));
        foreach (var range in ranges)
        {
            var assignment = range.Split('=');
            var ends = assignment[0].Split('-');
            node.Parts.Add(new(ShortBytes(int.Parse(ends[0], CultureInfo.InvariantCulture)), null, 0));
            node.Parts.Add(new(ShortBytes(int.Parse(ends[1], CultureInfo.InvariantCulture)), null, 0));
            node.Parts.Add(new(ShortBytes(int.Parse(assignment[1], CultureInfo.InvariantCulture)), null, 0));
        }

        return node;
    }

    /// <summary>Builds a format 1 class definition.</summary>
    /// <param name="list">The first glyph, an equals sign, then the classes of consecutive glyphs separated by commas.</param>
    /// <returns>The table.</returns>
    private static Node ArrayClasses(string list)
    {
        var assignment = list.Split('=');
        var classes = assignment[1].Split(',', StringSplitOptions.RemoveEmptyEntries);
        var node = new Node();
        node.Parts.Add(new(ShortBytes(1), null, 0));
        node.Parts.Add(new(ShortBytes(int.Parse(assignment[0], CultureInfo.InvariantCulture)), null, 0));
        node.Parts.Add(new(ShortBytes(classes.Length), null, 0));
        foreach (var value in classes)
        {
            node.Parts.Add(new(ShortBytes(int.Parse(value, CultureInfo.InvariantCulture)), null, 0));
        }

        return node;
    }

    /// <summary>Writes a table and then its children, patching each offset.</summary>
    /// <param name="node">The table.</param>
    /// <param name="output">The output.</param>
    private static void Place(Node node, List<byte> output)
    {
        var start = output.Count;
        var patches = new List<Patch>();
        foreach (var part in node.Parts)
        {
            if (part.Child is null)
            {
                output.AddRange(part.Bytes!);
            }
            else
            {
                patches.Add(new(output.Count, part.Child, part.OffsetSize));
                output.AddRange(new byte[part.OffsetSize]);
            }
        }

        foreach (var patch in patches)
        {
            var childStart = output.Count;
            Place(patch.Child, output);
            var value = childStart - start;
            var bytes = patch.Size == ShortOffsetSize ? ShortBytes(value) : LongBytes(value);
            for (var i = 0; i < bytes.Length; i++)
            {
                output[patch.At + i] = bytes[i];
            }
        }
    }

    /// <summary>A table being assembled.</summary>
    private sealed class Node
    {
        /// <summary>Gets the pieces of the table.</summary>
        internal List<Part> Parts { get; } = [];
    }

    /// <summary>One piece of a table: bytes, or a child reached by an offset.</summary>
    /// <param name="Bytes">The bytes, when the piece is plain data.</param>
    /// <param name="Child">The child, when the piece is an offset.</param>
    /// <param name="OffsetSize">The size of the offset.</param>
    private sealed record Part(byte[]? Bytes, Node? Child, int OffsetSize);

    /// <summary>An offset waiting for its child's position.</summary>
    /// <param name="At">Where the offset is written.</param>
    /// <param name="Child">The child.</param>
    /// <param name="Size">The size of the offset.</param>
    private sealed record Patch(int At, Node Child, int Size);
}
