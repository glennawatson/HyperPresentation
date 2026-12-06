// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace HyperPresentation.Text.Tests;

/// <summary>Encodes Type 2 charstrings from text, so a test reads as the program it runs.</summary>
internal static class CharstringEncoder
{
    /// <summary>The operator names with their bytes, as hexadecimal text. A two-byte operator starts with 0C.</summary>
    private const string OperatorTable = """
        hstem=01 vstem=03 vmoveto=04 rlineto=05 hlineto=06 vlineto=07 rrcurveto=08 callsubr=0A return=0B endchar=0E
        hstemhm=12 hintmask=13 cntrmask=14 rmoveto=15 hmoveto=16 vstemhm=17 rcurveline=18 rlinecurve=19 vvcurveto=1A
        hhcurveto=1B callgsubr=1D vhcurveto=1E hvcurveto=1F reserved=00 dotsection=0C00 and=0C03 or=0C04 not=0C05
        abs=0C09 add=0C0A sub=0C0B div=0C0C neg=0C0E eq=0C0F drop=0C12 put=0C14 get=0C15 ifelse=0C16 random=0C17
        mul=0C18 sqrt=0C1A dup=0C1B exch=0C1C index=0C1D roll=0C1E hflex=0C22 flex=0C23 hflex1=0C24 flex1=0C25
        escape-unknown=0C63
        """;

    /// <summary>The prefix of a token that carries raw bytes as hexadecimal text.</summary>
    private const string RawPrefix = "raw:";

    /// <summary>The bias of a single-byte integer.</summary>
    private const int SmallBias = 139;

    /// <summary>The largest single-byte integer magnitude.</summary>
    private const int SmallLimit = 107;

    /// <summary>The largest two-byte integer magnitude.</summary>
    private const int TwoByteLimit = 1131;

    /// <summary>The bias of two-byte integers.</summary>
    private const int TwoByteBias = 108;

    /// <summary>The first prefix of a positive two-byte integer.</summary>
    private const int PositivePrefix = 247;

    /// <summary>The first prefix of a negative two-byte integer.</summary>
    private const int NegativePrefix = 251;

    /// <summary>The scale of a 16.16 fixed-point number.</summary>
    private const int FixedScale = 65_536;

    /// <summary>Gets the operators, by name.</summary>
    private static Dictionary<string, byte[]> Operators { get; } = ReadOperators();

    /// <summary>Encodes a charstring from text.</summary>
    /// <param name="program">Space separated tokens: integers, decimals (16.16 fixed point), operator names, and <c>raw:</c> hexadecimal bytes.</param>
    /// <returns>The charstring bytes.</returns>
    internal static byte[] Parse(string program)
    {
        List<byte> bytes = [];
        foreach (var token in program.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Operators.TryGetValue(token, out var op))
            {
                bytes.AddRange(op);
            }
            else if (token.StartsWith(RawPrefix, StringComparison.Ordinal))
            {
                bytes.AddRange(Convert.FromHexString(token[RawPrefix.Length..]));
            }
            else if (token.Contains('.', StringComparison.Ordinal))
            {
                AddFixed(bytes, double.Parse(token, CultureInfo.InvariantCulture));
            }
            else
            {
                AddInteger(bytes, int.Parse(token, CultureInfo.InvariantCulture));
            }
        }

        return [.. bytes];
    }

    /// <summary>Reads the operator table.</summary>
    /// <returns>The operators by name.</returns>
    private static Dictionary<string, byte[]> ReadOperators()
    {
        var operators = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var entry in OperatorTable.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = entry.Split('=');
            operators[parts[0]] = Convert.FromHexString(parts[1]);
        }

        return operators;
    }

    /// <summary>Adds a 16.16 fixed-point number.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The value.</param>
    private static void AddFixed(List<byte> bytes, double value)
    {
        bytes.Add(0xFF);
        var fixedValue = (int)Math.Round(value * FixedScale);
        bytes.Add((byte)(fixedValue >> 24));
        bytes.Add((byte)(fixedValue >> 16));
        bytes.Add((byte)(fixedValue >> 8));
        bytes.Add((byte)fixedValue);
    }

    /// <summary>Adds an integer in the shortest charstring form.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="value">The value.</param>
    private static void AddInteger(List<byte> bytes, int value)
    {
        if (Math.Abs(value) <= SmallLimit)
        {
            bytes.Add((byte)(value + SmallBias));
        }
        else if (Math.Abs(value) <= TwoByteLimit)
        {
            var adjusted = Math.Abs(value) - TwoByteBias;
            bytes.Add((byte)((adjusted >> 8) + (value > 0 ? PositivePrefix : NegativePrefix)));
            bytes.Add((byte)(adjusted & 0xFF));
        }
        else
        {
            bytes.Add(0x1C);
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }
    }
}
