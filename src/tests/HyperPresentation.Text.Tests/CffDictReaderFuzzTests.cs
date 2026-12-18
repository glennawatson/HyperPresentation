// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the CFF dictionary reader operands in every encoding, real numbers, any nibble and any bytes.</summary>
public sealed class CffDictReaderFuzzTests
{
    /// <summary>The most operands written before an operator.</summary>
    private const int MostOperands = 6;

    /// <summary>The room the reader is given for operands.</summary>
    private const int Room = 4;

    /// <summary>The operator byte that starts a two byte operator.</summary>
    private const int Escape = 12;

    /// <summary>The most bytes of damaged dictionary data.</summary>
    private const int MostBytes = 24;

    /// <summary>The most bytes of text room given to the nibble appender.</summary>
    private const int MostText = 6;

    /// <summary>The largest integer written, which needs every encoding.</summary>
    private const int Largest = 40_000;

    /// <summary>The size of the largest one byte operand.</summary>
    private const int OneByteLimit = 107;

    /// <summary>The bias of the one byte operands.</summary>
    private const int OneByteBias = 139;

    /// <summary>The smallest two byte operand magnitude.</summary>
    private const int TwoByteBias = 108;

    /// <summary>The largest two byte operand magnitude.</summary>
    private const int TwoByteLimit = 1_131;

    /// <summary>The first byte of positive two byte operands.</summary>
    private const int PositivePrefix = 247;

    /// <summary>The first byte of negative two byte operands.</summary>
    private const int NegativePrefix = 251;

    /// <summary>The prefix of a 16 bit operand.</summary>
    private const int ShortPrefix = 28;

    /// <summary>The prefix of a 32 bit operand.</summary>
    private const int LongPrefix = 29;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The mask of a byte.</summary>
    private const int ByteMask = 0xFF;

    /// <summary>The mask of the 16 bit integers.</summary>
    private const int ShortLimit = short.MaxValue;

    /// <summary>The nibble that ends a real number.</summary>
    private const int EndNibble = 0xF;

    /// <summary>The largest nibble that is a digit.</summary>
    private const int LastDigit = 9;

    /// <summary>The largest operator byte.</summary>
    private const int MaxOperator = 21;

    /// <summary>The room the appender keeps free for the longest piece of text it adds.</summary>
    private const int LeastNibbleRoom = 2;

    /// <summary>The largest of the small bytes that start the operands and operators.</summary>
    private const int LowBytes = 40;

    /// <summary>How close a real number must be, relative to its size.</summary>
    private const double RealTolerance = 1e-9;

    /// <summary>The shift that brings the top byte of a 32 bit integer down.</summary>
    private const int LongTopShift = 24;

    /// <summary>The shift that brings the third byte of a 32 bit integer down.</summary>
    private const int LongThirdShift = 16;

    /// <summary>Verifies integers written in any of the four encodings are read back with their operator, and no more operands are kept than there is room for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIntegers_AreReadBackWithTheirOperator()
    {
        var cases = new CaseCount();
        var operands = Gen.Frequency(
            (FuzzCounts.Common, Gen.Int[-Largest, Largest]),
            (FuzzCounts.Common, Gen.Int[-TwoByteLimit - 1, TwoByteLimit + 1]),
            (FuzzCounts.Rare, Gen.OneOf(int.MinValue, int.MaxValue, 0))).Array[0, MostOperands];
        var plainOperator = Gen.Int[0, MaxOperator].Where(static op => op != Escape);
        Gen.Select(operands, plainOperator, Gen.Bool, Gen.Byte).Sample(
            (values, op, escaped, second) =>
            {
                _ = cases.Add();
                var bytes = new List<byte>();
                foreach (var value in values)
                {
                    bytes.AddRange(Encode(value));
                }

                if (escaped)
                {
                    bytes.Add(Escape);
                    bytes.Add(second);
                }
                else
                {
                    bytes.Add((byte)op);
                }

                var reader = new CffDictReader(bytes.ToArray(), new double[Room]);
                var read = reader.TryRead(out var found);
                var kept = Math.Min(values.Length, Room);
                var same = read && found == (escaped ? (Escape << ByteBits) | second : op) && reader.Count == kept;
                for (var i = 0; i < kept; i++)
                {
                    same &= reader.GetInt(i) == values[i] && FuzzFloats.Near((float)reader.Get(i), values[i]);
                }

                return same && reader.Get(kept) == 0 && reader.Get(-1) == 0 && !reader.TryRead(out _) && reader.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a real number written in packed nibbles is read as the number the text names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReal_IsReadAsItsText()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, Largest], Gen.Int[0, Largest], Gen.Bool, Gen.Bool).Sample(
            (whole, fraction, negative, hasFraction) =>
            {
                _ = cases.Add();
                var text = string.Concat(
                    negative ? "-" : string.Empty,
                    whole.ToString(CultureInfo.InvariantCulture),
                    hasFraction ? $".{fraction.ToString(CultureInfo.InvariantCulture)}" : string.Empty);
                var reader = new CffDictReader([.. CffFontBuilder.Real(text), 0], new double[Room]);
                var read = reader.TryRead(out var op);
                var expected = double.Parse(text, CultureInfo.InvariantCulture);
                return read && op == 0 && reader.Count == 1 && Math.Abs(reader.Get(0) - expected) <= Math.Abs(expected) * RealTolerance;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies each nibble adds the text the specification gives it, and an end nibble or too little room ends the number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNibble_AddsItsTextOrEndsTheNumber()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[-1, EndNibble + 1], Gen.Int[0, MostText], Gen.Int[0, MostText]).Sample(
            (nibble, room, used) =>
            {
                _ = cases.Add();
                var text = new byte[room];
                var length = used;
                try
                {
                    var ended = CffDictReader.AppendNibble(nibble, text, ref length);
                    var wanted = nibble switch
                    {
                        >= 0 and <= LastDigit => ((char)('0' + nibble)).ToString(),
                        0xA => ".",
                        0xB => "E",
                        0xC => "E-",
                        0xE => "-",
                        _ => string.Empty,
                    };
                    return used <= room
                        && (nibble == EndNibble || used > room - LeastNibbleRoom
                            ? ended && length == used
                            : !ended && length == used + wanted.Length && Encoding.ASCII.GetString(text, used, wanted.Length) == wanted);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return used > room;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any bytes are read to their end without failing, and never keep more operands than the room allows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_AreReadToTheEnd()
    {
        var cases = new CaseCount();
        Gen.Frequency((FuzzCounts.Common, Gen.Byte), (FuzzCounts.Common, Gen.Byte[0, LowBytes])).Array[0, MostBytes].Sample(
            data =>
            {
                _ = cases.Add();
                var reader = new CffDictReader(data, new double[Room]);
                var operators = 0;
                while (reader.TryRead(out _))
                {
                    operators++;
                    if (reader.Count > Room || operators > data.Length)
                    {
                        return false;
                    }
                }

                return reader.Count <= Room;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Writes an integer the way a CFF dictionary does, in the shortest of its encodings.</summary>
    /// <param name="value">The integer.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Encode(int value)
    {
        if (value is >= -OneByteLimit and <= OneByteLimit)
        {
            return [(byte)(value + OneByteBias)];
        }

        if (value is >= TwoByteBias and <= TwoByteLimit)
        {
            var offset = value - TwoByteBias;
            return [(byte)(PositivePrefix + (offset >> ByteBits)), (byte)(offset & ByteMask)];
        }

        if (value is <= -TwoByteBias and >= -TwoByteLimit)
        {
            var offset = -value - TwoByteBias;
            return [(byte)(NegativePrefix + (offset >> ByteBits)), (byte)(offset & ByteMask)];
        }

        return value is >= short.MinValue and <= ShortLimit
            ? [ShortPrefix, (byte)(value >> ByteBits), (byte)value]
            : [LongPrefix, (byte)(value >> LongTopShift), (byte)(value >> LongThirdShift), (byte)(value >> ByteBits), (byte)value];
    }
}
