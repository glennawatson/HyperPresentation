// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the font byte readers any data and any offset, including offsets far outside the data.</summary>
public sealed class FontBytesFuzzTests
{
    /// <summary>The most bytes of generated font data.</summary>
    private const int MostBytes = 12;

    /// <summary>The scale of a 2.14 fixed point number.</summary>
    private const float FixedScale = 16384F;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Gets small data, so the offsets reach both its ends often.</summary>
    private static Gen<byte[]> Data { get; } = Gen.Byte.Array[0, MostBytes];

    /// <summary>Verifies every reader gives what a plain big-endian read gives inside the data, and zero anywhere else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOffset_ReadsBigEndianInsideTheDataAndZeroOutside()
    {
        var cases = new CaseCount();
        Gen.Select(Data, FuzzValues.Int).Sample(
            (data, offset) =>
            {
                _ = cases.Add();
                var u8 = (int)ReadModel(data, offset, 1);
                var u16 = (int)ReadModel(data, offset, FontBytes.U16Size);
                var u32 = ReadModel(data, offset, FontBytes.U32Size);
                return FontBytes.U8(data, offset) == u8
                    && FontBytes.S8(data, offset) == (sbyte)u8
                    && FontBytes.U16(data, offset) == u16
                    && FontBytes.S16(data, offset) == (short)u16
                    && FontBytes.U32(data, offset) == u32
                    && FontBytes.Offset32(data, offset) == (int)Math.Min(u32, int.MaxValue)
                    && FuzzFloats.Near(FontBytes.F2Dot14(data, offset), (short)u16 / FixedScale);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a relative offset is added when it stays inside the data, and is otherwise refused as a bad font, never as anything else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRelativeOffset_IsAddedInsideTheDataOrRefusedAsABadFont()
    {
        var cases = new CaseCount();
        var relative = Gen.Frequency((FuzzCounts.Common, Gen.UInt[0, MostBytes + 1]), (FuzzCounts.Rare, Gen.OneOf(uint.MaxValue, (uint)int.MaxValue, (uint)int.MaxValue + 1)));
        Gen.Select(Data, FuzzValues.Int, relative).Sample(
            (data, basis, offset) =>
            {
                _ = cases.Add();
                var valid = basis >= 0 && basis <= data.Length && offset <= (uint)(data.Length - basis);
                try
                {
                    return FontBytes.AddOffset(data, basis, offset) == basis + (int)offset && valid;
                }
                catch (FontFormatException)
                {
                    return !valid;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a slice is the same bytes as the data holds there when the range is inside it, and is otherwise refused as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRange_IsSlicedInsideTheDataOrRefusedAsABadFont()
    {
        var cases = new CaseCount();
        Gen.Select(Data, FuzzValues.Int, FuzzValues.Int).Sample(
            (data, offset, length) =>
            {
                _ = cases.Add();
                var valid = offset >= 0 && length >= 0 && offset <= data.Length && length <= data.Length - offset;
                try
                {
                    var sliced = FontBytes.Slice(data, offset, length);
                    return valid && sliced.SequenceEqual(data.AsSpan(offset, length));
                }
                catch (FontFormatException)
                {
                    return !valid;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the sizes the readers use are the sizes of the numbers they read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyData_ReadsNumbersOfTheDeclaredSizes()
    {
        var cases = new CaseCount();
        Data.Sample(
            data =>
            {
                _ = cases.Add();
                var span = data.AsSpan();
                var last = data.Length - 1;
                return FontBytes.U16Size == sizeof(ushort)
                    && FontBytes.U32Size == sizeof(uint)
                    && FontBytes.U16(span, data.Length - FontBytes.U16Size + 1) == 0
                    && FontBytes.U32(span, data.Length - FontBytes.U32Size + 1) == 0
                    && FontBytes.U8(span, last + 1) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Reads a big-endian number the plain way, one byte at a time.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="size">The number of bytes.</param>
    /// <returns>The number, or zero when it does not lie wholly inside the data.</returns>
    private static uint ReadModel(byte[] data, int offset, int size)
    {
        if (offset < 0 || offset > data.Length - size)
        {
            return 0;
        }

        uint value = 0;
        for (var i = 0; i < size; i++)
        {
            value = (value << ByteBits) | data[offset + i];
        }

        return value;
    }
}
