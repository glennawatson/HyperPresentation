// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Builds small CFF fonts byte by byte, so the readers can be tested with exact, explainable data.</summary>
internal static class CffFontBuilder
{
    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The nibbles in a byte.</summary>
    private const int PairSize = 2;

    /// <summary>An INDEX offset size of two bytes.</summary>
    private const int TwoByteOffsets = 2;

    /// <summary>An INDEX offset size of three bytes.</summary>
    private const int ThreeByteOffsets = 3;

    /// <summary>The bytes of the CFF header: major 1, minor 0, header size 4, offset size 1.</summary>
    private static readonly byte[] Header = [1, 0, 4, 1];

    /// <summary>The Private operator.</summary>
    private static readonly byte[] PrivateOp = [0x12];

    /// <summary>The CharStrings operator.</summary>
    private static readonly byte[] CharStringsOp = [0x11];

    /// <summary>The Subrs operator.</summary>
    private static readonly byte[] SubrsOp = [0x13];

    /// <summary>The defaultWidthX operator.</summary>
    private static readonly byte[] DefaultWidthOp = [0x14];

    /// <summary>The nominalWidthX operator.</summary>
    private static readonly byte[] NominalWidthOp = [0x15];

    /// <summary>The ROS operator.</summary>
    private static readonly byte[] RosOp = [0x0C, 0x1E];

    /// <summary>The FontMatrix operator.</summary>
    private static readonly byte[] FontMatrixOp = [0x0C, 0x07];

    /// <summary>The FontBBox operator.</summary>
    private static readonly byte[] FontBBoxOp = [0x05];

    /// <summary>The charset operator.</summary>
    private static readonly byte[] CharsetOp = [0x0F];

    /// <summary>The Encoding operator.</summary>
    private static readonly byte[] EncodingOp = [0x10];

    /// <summary>The FDArray operator.</summary>
    private static readonly byte[] FdArrayOp = [0x0C, 0x24];

    /// <summary>The FDSelect operator.</summary>
    private static readonly byte[] FdSelectOp = [0x0C, 0x25];

    /// <summary>Gets the dictionary operators by name.</summary>
    private static Dictionary<string, byte[]> DictOperators { get; } = new(StringComparer.Ordinal)
    {
        ["bbox"] = FontBBoxOp,
        ["charset"] = CharsetOp,
        ["encoding"] = EncodingOp,
        ["charstrings"] = CharStringsOp,
        ["private"] = PrivateOp,
        ["subrs"] = SubrsOp,
        ["defaultwidth"] = DefaultWidthOp,
        ["nominalwidth"] = NominalWidthOp,
        ["matrix"] = FontMatrixOp,
        ["ros"] = RosOp,
        ["fdarray"] = FdArrayOp,
        ["fdselect"] = FdSelectOp,
        ["unknown"] = [0x0A],
    };

    /// <summary>Encodes a dictionary from text.</summary>
    /// <param name="text">Space separated tokens: integers, reals (with a point or an e), and operator names.</param>
    /// <returns>The dictionary bytes.</returns>
    internal static byte[] Dict(string text)
    {
        List<byte> bytes = [];
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (DictOperators.TryGetValue(token, out var op))
            {
                bytes.AddRange(op);
            }
            else if (token.Contains('.', StringComparison.Ordinal) || token.Contains('e', StringComparison.Ordinal))
            {
                bytes.AddRange(Real(token));
            }
            else
            {
                bytes.AddRange(Operand(int.Parse(token, System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        return [.. bytes];
    }

    /// <summary>Builds a CFF INDEX.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The INDEX bytes.</returns>
    internal static byte[] Index(params byte[][] objects)
    {
        if (objects.Length == 0)
        {
            return [0, 0];
        }

        var total = objects.Sum(static item => item.Length) + 1;
        var offsetSize = OffsetSize(total);
        List<byte> bytes = [(byte)(objects.Length >> 8), (byte)objects.Length, (byte)offsetSize];
        var offset = 1;
        AddOffset(bytes, offset, offsetSize);
        foreach (var item in objects)
        {
            offset += item.Length;
            AddOffset(bytes, offset, offsetSize);
        }

        foreach (var item in objects)
        {
            bytes.AddRange(item);
        }

        return [.. bytes];
    }

    /// <summary>Encodes a dictionary operand as a five byte integer.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The operand bytes.</returns>
    internal static byte[] Operand(int value) => [0x1D, (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];

    /// <summary>Encodes a dictionary operand as a real number in packed nibbles.</summary>
    /// <param name="text">The number as text: digits, a point, a leading minus, and an exponent written with e or e-.</param>
    /// <returns>The operand bytes.</returns>
    internal static byte[] Real(string text)
    {
        List<int> nibbles = [];
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == 'e' && i + 1 < text.Length && text[i + 1] == '-')
            {
                nibbles.Add(0xC);
                i++;
            }
            else
            {
                nibbles.Add(c switch
                {
                    '.' => 0xA,
                    'e' => 0xB,
                    '-' => 0xE,
                    _ => c - '0',
                });
            }
        }

        nibbles.Add(0xF);
        if ((nibbles.Count & 1) != 0)
        {
            nibbles.Add(0xF);
        }

        List<byte> bytes = [0x1E];
        for (var i = 0; i < nibbles.Count; i += PairSize)
        {
            bytes.Add((byte)((nibbles[i] << 4) | nibbles[i + 1]));
        }

        return [.. bytes];
    }

    /// <summary>Joins integer dictionary operands and an operator.</summary>
    /// <param name="op">The operator bytes.</param>
    /// <param name="operands">The operands.</param>
    /// <returns>The dictionary entry.</returns>
    internal static byte[] Entry(byte[] op, params int[] operands) =>
        [.. operands.SelectMany(Operand), .. op];

    /// <summary>Builds a whole CFF font.</summary>
    /// <param name="spec">The font.</param>
    /// <returns>The CFF bytes.</returns>
    internal static byte[] Build(CffFontSpec spec)
    {
        var name = Index("T"u8.ToArray());
        var strings = Index();
        var global = Index(spec.GlobalSubrs);
        var topLength = Index(BuildTop(spec, 0, 0, 0, 0, 0)).Length;
        var charStringsAt = Header.Length + name.Length + topLength + strings.Length + global.Length;
        var charStrings = Index(spec.CharStrings);

        var cursor = charStringsAt + charStrings.Length;
        var selectionOffset = cursor;
        cursor += spec.FdSelect.Length;

        List<byte> privateBlock = [];
        var privateOffsets = new List<int>();
        var privateSizes = new List<int>();
        foreach (var privateSpec in spec.Privates)
        {
            var dict = BuildPrivate(privateSpec, out var subrs);
            privateOffsets.Add(cursor + privateBlock.Count);
            privateSizes.Add(dict.Length);
            privateBlock.AddRange(dict);
            privateBlock.AddRange(subrs);
        }

        cursor += privateBlock.Count;
        var fontDicts = new List<byte[]>();
        for (var i = 0; spec.IsCid && i < spec.Privates.Length; i++)
        {
            fontDicts.Add([.. Entry(PrivateOp, privateSizes[i], privateOffsets[i]), .. spec.FontDictExtras]);
        }

        var top = BuildTop(spec, charStringsAt, selectionOffset, cursor, privateSizes[0], privateOffsets[0]);
        return
        [
            .. Header,
            .. name,
            .. Index(top),
            .. strings,
            .. global,
            .. charStrings,
            .. spec.FdSelect,
            .. privateBlock,
            .. (spec.IsCid ? Index([.. fontDicts]) : []),
        ];
    }

    /// <summary>Builds the top dictionary.</summary>
    /// <param name="spec">The font.</param>
    /// <param name="charStringsAt">The charstrings offset.</param>
    /// <param name="selectionOffset">The font dictionary selection offset.</param>
    /// <param name="arrayOffset">The font dictionary array offset.</param>
    /// <param name="privateSize">The private dictionary size.</param>
    /// <param name="privateAt">The private dictionary offset.</param>
    /// <returns>The dictionary bytes.</returns>
    private static byte[] BuildTop(CffFontSpec spec, int charStringsAt, int selectionOffset, int arrayOffset, int privateSize, int privateAt)
    {
        List<byte> top = [];
        if (spec.IsCid)
        {
            top.AddRange(Entry(RosOp, 0, 0, 0));
            top.AddRange(Entry(FdArrayOp, arrayOffset));
            if (spec.FdSelect.Length > 0)
            {
                top.AddRange(Entry(FdSelectOp, selectionOffset));
            }
        }
        else
        {
            top.AddRange(Entry(PrivateOp, privateSize, privateAt));
        }

        top.AddRange(Entry(CharStringsOp, charStringsAt));
        top.AddRange(spec.TopExtras);
        return [.. top];
    }

    /// <summary>Builds a private dictionary and its local subroutines.</summary>
    /// <param name="spec">The private dictionary.</param>
    /// <param name="subrs">The local subroutine INDEX, placed straight after the dictionary.</param>
    /// <returns>The private dictionary bytes.</returns>
    private static byte[] BuildPrivate(CffPrivateSpec spec, out byte[] subrs)
    {
        byte[] widths = [.. Entry(DefaultWidthOp, spec.DefaultWidth), .. Entry(NominalWidthOp, spec.NominalWidth)];
        if (spec.LocalSubrs.Length == 0)
        {
            subrs = [];
            return widths;
        }

        var length = widths.Length + Entry(SubrsOp, 0).Length;
        subrs = Index(spec.LocalSubrs);
        return [.. widths, .. Entry(SubrsOp, length)];
    }

    /// <summary>Gets the smallest offset size that holds a value.</summary>
    /// <param name="total">The largest offset.</param>
    /// <returns>The size in bytes.</returns>
    private static int OffsetSize(int total)
    {
        if (total > 0xFFFF)
        {
            return ThreeByteOffsets;
        }

        return total > 0xFF ? TwoByteOffsets : 1;
    }

    /// <summary>Adds an INDEX offset.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The offset.</param>
    /// <param name="size">The size of each offset in bytes.</param>
    private static void AddOffset(List<byte> bytes, int value, int size)
    {
        for (var shift = (size - 1) * ByteBits; shift >= 0; shift -= ByteBits)
        {
            bytes.Add((byte)((value >> shift) & 0xFF));
        }
    }
}
