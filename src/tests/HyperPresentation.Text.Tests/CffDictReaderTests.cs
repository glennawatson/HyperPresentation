// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that CFF dictionaries are read into operators with their operands.</summary>
public sealed class CffDictReaderTests
{
    /// <summary>The operand capacity most reads use.</summary>
    private const int Capacity = 8;

    /// <summary>The smallest capacity the overflow test uses.</summary>
    private const int TinyCapacity = 2;

    /// <summary>The digits in the over-long real number, more than the reader's text buffer holds.</summary>
    private const int RealDigits = 70;

    /// <summary>The value of the real number 1E10, which is larger than an integer.</summary>
    private const double TenBillion = 10_000_000_000;

    /// <summary>The room in the text buffer the nibble test writes into.</summary>
    private const int NibbleRoom = 4;

    /// <summary>
    /// Verifies the text each nibble of a real number adds, from the CFF specification's table: digits, a point, the two exponent
    /// forms and a minus; the reserved nibble adds nothing and the last ends the number. A value past a nibble's four bits adds nothing.
    /// </summary>
    /// <param name="nibble">The nibble.</param>
    /// <param name="text">The text it should add.</param>
    /// <param name="ends">Whether it should end the number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0, "0", false)]
    [Arguments(0x9, "9", false)]
    [Arguments(0xA, ".", false)]
    [Arguments(0xB, "E", false)]
    [Arguments(0xC, "E-", false)]
    [Arguments(0xD, "", false)]
    [Arguments(0xE, "-", false)]
    [Arguments(0xF, "", true)]
    [Arguments(0x10, "", false)]
    public async Task AppendNibble_AddsTheSpecifiedText(int nibble, string text, bool ends)
    {
        Span<byte> buffer = stackalloc byte[NibbleRoom];
        var length = 0;

        var ended = CffDictReader.AppendNibble(nibble, buffer, ref length);
        var written = System.Text.Encoding.ASCII.GetString(buffer[..length]);

        using (Assert.Multiple())
        {
            await Assert.That(written).IsEqualTo(text);
            await Assert.That(ended).IsEqualTo(ends);
        }
    }

    /// <summary>Verifies that every operand form and operator form is read.</summary>
    /// <param name="hex">The dictionary bytes as hexadecimal text.</param>
    /// <param name="expected">The operators with their operands, then what is left at the end.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("8B 8C 15", "21:0,1|end:")]
    [Arguments("20 F6 15", "21:-107,107|end:")]
    [Arguments("F7 00 F8 00 15", "21:108,364|end:")]
    [Arguments("FB 00 FC 01 15", "21:-108,-365|end:")]
    [Arguments("1C 01 00 15", "21:256|end:")]
    [Arguments("1C FF FF 15", "21:-1|end:")]
    [Arguments("1D 00 01 00 00 15", "21:65536|end:")]
    [Arguments("1D FF FF FF FF 15", "21:-1|end:")]
    [Arguments("1E 1A 5F 15", "21:1.5|end:")]
    [Arguments("1E E2 A2 5F 15", "21:-2.25|end:")]
    [Arguments("1E 1C 3F 15", "21:0.001|end:")]
    [Arguments("1E 1B 3F 15", "21:1000|end:")]
    [Arguments("1E A5 FF 15", "21:0.5|end:")]
    [Arguments("1E 1D 2F 15", "21:12|end:")]
    [Arguments("1E EF 15", "21:0|end:")]
    [Arguments("1E 12", "end:12")]
    [Arguments("0C 07", "3079:|end:")]
    [Arguments("0C", "3072:|end:")]
    [Arguments("1F 8C 15", "21:0,1|end:")]
    [Arguments("FF 15", "21:0|end:")]
    [Arguments("1C 01", "end:0")]
    [Arguments("00 01", "0:|1:|end:")]
    public async Task TryRead_ReadsOperandsAndOperators(string hex, string expected) =>
        await Assert.That(Read(hex, Capacity)).IsEqualTo(expected);

    /// <summary>Verifies that operands beyond the capacity are dropped instead of overflowing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRead_TooManyOperands_DropsTheExtra() =>
        await Assert.That(Read("8B 8C 8D 15", TinyCapacity)).IsEqualTo("21:0,1|end:");

    /// <summary>Verifies that a real number longer than the reader's text buffer stops at the buffer instead of overflowing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRead_RealLongerThanTheBuffer_IsCut()
    {
        var hex = $"1E{new string('1', RealDigits)}FF 15";

        await Assert.That(Read(hex, Capacity)).IsEqualTo("17:1.1111E+62|17:|17:|21:0|end:");
    }

    /// <summary>Verifies that an operand out of range reads as zero and that integers are clamped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_OutOfRangeAndClamped()
    {
        var read = ReadOperands("1E 1B 10 FF 15");

        await Assert.That(read.Count).IsEqualTo(1);
        await Assert.That(read.Operand).IsEqualTo(TenBillion);
        await Assert.That(read.Missing).IsEqualTo(0);
        await Assert.That(read.Negative).IsEqualTo(0);
        await Assert.That(read.Clamped).IsEqualTo(int.MaxValue);
    }

    /// <summary>Reads a dictionary into text.</summary>
    /// <param name="hex">The dictionary bytes as hexadecimal text.</param>
    /// <param name="capacity">The operand capacity.</param>
    /// <returns>Each operator with its operands, then the operands left at the end.</returns>
    private static string Read(string hex, int capacity)
    {
        var reader = new CffDictReader(Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal)), new double[capacity]);
        var parts = new List<string>();
        while (reader.TryRead(out var op))
        {
            parts.Add($"{op}:{Operands(reader)}");
        }

        parts.Add($"end:{Operands(reader)}");
        return string.Join('|', parts);
    }

    /// <summary>Reads the first operator of a dictionary and inspects its operands.</summary>
    /// <param name="hex">The dictionary bytes as hexadecimal text.</param>
    /// <returns>What the reader reports.</returns>
    private static OperandReport ReadOperands(string hex)
    {
        var reader = new CffDictReader(Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal)), new double[Capacity]);
        _ = reader.TryRead(out _);
        return new(reader.Count, reader.Get(0), reader.Get(Capacity), reader.Get(-1), reader.GetInt(0));
    }

    /// <summary>Formats the operands a reader holds.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The operands separated by commas.</returns>
    private static string Operands(CffDictReader reader)
    {
        var values = new List<string>();
        for (var i = 0; i < reader.Count; i++)
        {
            values.Add(reader.Get(i).ToString("G5", CultureInfo.InvariantCulture));
        }

        return string.Join(',', values);
    }

    /// <summary>What a reader reports about its operands.</summary>
    /// <param name="Count">The operand count.</param>
    /// <param name="Operand">The first operand.</param>
    /// <param name="Missing">The operand past the end.</param>
    /// <param name="Negative">The operand at a negative index.</param>
    /// <param name="Clamped">The first operand as an integer.</param>
    private sealed record OperandReport(int Count, double Operand, double Missing, double Negative, int Clamped);
}
