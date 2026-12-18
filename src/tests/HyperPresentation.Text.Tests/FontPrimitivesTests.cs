// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the readers of font bytes, table ranges, font directories, the font exception and the sink that ignores outlines.</summary>
public sealed class FontPrimitivesTests
{
    /// <summary>The message of an exception.</summary>
    private const string Message = "message";

    /// <summary>The length the test directory gives its table.</summary>
    private const int TableLength = 4;

    /// <summary>The big-endian bytes 00 01 02 03.</summary>
    private static readonly byte[] Counting = [0, 1, 2, 3];

    /// <summary>Verifies that reads past the end of the data give zero, and that the 32 bit offset is clamped to a positive number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reads_PastTheEnd_AreZero()
    {
        await Assert.That(FontBytes.U8(Counting, 1)).IsEqualTo(1);
        await Assert.That(FontBytes.U8(Counting, Counting.Length)).IsEqualTo(0);
        await Assert.That(FontBytes.U16(Counting, 1)).IsEqualTo(0x0102);
        await Assert.That(FontBytes.U16(Counting, Counting.Length - 1)).IsEqualTo(0);
        await Assert.That(FontBytes.U16(Counting, -1)).IsEqualTo(0);
        await Assert.That(FontBytes.U32(Counting, 0)).IsEqualTo(0x00010203U);
        await Assert.That(FontBytes.U32(Counting, 1)).IsEqualTo(0U);
        await Assert.That(FontBytes.U32(Counting, -1)).IsEqualTo(0U);
        await Assert.That(FontBytes.Offset32(HexBytes.Parse("FFFFFFFF"), 0)).IsEqualTo(int.MaxValue);
        await Assert.That(FontBytes.S8(HexBytes.Parse("FF"), 0)).IsEqualTo(-1);
    }

    /// <summary>Verifies that offsets and ranges outside the data throw, and that ones inside it are returned.</summary>
    /// <param name="basis">The offset the relative offset counts from.</param>
    /// <param name="relative">The relative offset.</param>
    /// <param name="valid">Whether the offset lies inside the data.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 4U, true)]
    [Arguments(1, 3U, true)]
    [Arguments(0, 5U, false)]
    [Arguments(-1, 0U, false)]
    [Arguments(5, 0U, false)]
    public async Task AddOffset_ChecksTheData(int basis, uint relative, bool valid)
    {
        if (valid)
        {
            await Assert.That(FontBytes.AddOffset(Counting, basis, relative)).IsEqualTo(basis + (int)relative);
        }
        else
        {
            await Assert.That(() => FontBytes.AddOffset(Counting, basis, relative)).Throws<FontFormatException>();
        }
    }

    /// <summary>Verifies the slices that are inside the data and the ones that are not.</summary>
    /// <param name="offset">The start of the slice.</param>
    /// <param name="length">The length of the slice.</param>
    /// <param name="valid">Whether the slice lies inside the data.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 4, true)]
    [Arguments(4, 0, true)]
    [Arguments(-1, 1, false)]
    [Arguments(0, -1, false)]
    [Arguments(5, 0, false)]
    [Arguments(2, 3, false)]
    public async Task Slice_ChecksTheData(int offset, int length, bool valid)
    {
        if (valid)
        {
            await Assert.That(FontBytes.Slice(Counting, offset, length).Length).IsEqualTo(length);
        }
        else
        {
            await Assert.That(() => FontBytes.Slice(Counting, offset, length)).Throws<FontFormatException>();
        }
    }

    /// <summary>Verifies that table ranges are cut to the data, and are empty when nothing of them lies inside it.</summary>
    /// <param name="offset">The range's offset.</param>
    /// <param name="length">The range's length.</param>
    /// <param name="expected">The expected range as offset and length, or empty for an empty range.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0L, 4L, "0 4")]
    [Arguments(1L, 99L, "1 3")]
    [Arguments(-1L, 2L, "")]
    [Arguments(4L, 1L, "")]
    [Arguments(1L, 0L, "")]
    public async Task Clamp_CutsToTheData(long offset, long length, string expected)
    {
        var range = TableRange.Clamp(offset, length, Counting.Length);

        await Assert.That(range.IsEmpty).IsEqualTo(expected.Length == 0);
        await Assert.That(expected.Length == 0 || $"{range.Offset} {range.Length}" == expected).IsTrue();
        await Assert.That(range.Of(Counting).Length).IsEqualTo(range.Length);
    }

    /// <summary>Verifies that every constructor of the font exception keeps what it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FontFormatException_KeepsItsDetails()
    {
        var inner = new InvalidOperationException("inner");

        await Assert.That(new FontFormatException().Message).IsNotNull();
        await Assert.That(new FontFormatException(Message).Message).IsEqualTo(Message);
        await Assert.That(new FontFormatException(Message, inner).InnerException).IsSameReferenceAs(inner);
    }

    /// <summary>Verifies that the sink that ignores outlines takes every command.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullOutlineSink_IgnoresEveryCommand()
    {
        var sink = default(NullOutlineSink);

        sink.MoveTo(0, 0);
        sink.LineTo(1, 1);
        sink.QuadraticTo(1, 1, 1, 1);
        sink.CubicTo(1, 1, 1, 1, 1, 1);
        sink.Close();

        await Assert.That(sink).IsEqualTo(default(NullOutlineSink));
    }

    /// <summary>Verifies that a collection whose face offset is outside the data throws, and that data with an unknown tag is not a font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryRead_DamagedDirectories()
    {
        var collection = TableAssembler.Assemble("hex:74746366 1 0 i:1 i:99999");
        var unknown = TableAssembler.Assemble("hex:12345678 0 0 0 0 0 0 0 0");

        await Assert.That(() => SfntDirectory.TryRead(collection, 0, out _)).Throws<FontFormatException>();
        await Assert.That(SfntDirectory.TryRead(unknown, 0, out _)).IsFalse();
        await Assert.That(SfntDirectory.TryRead(unknown, 1, out _)).IsFalse();
    }

    /// <summary>Verifies that a table is not found when the data is shorter than the directory's offset and header, and is found when it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_DataShorterThanTheDirectory_FindsNothing()
    {
        var data = TableAssembler.Assemble("hex:00010000 1 0 0 0 hex:68656164 i:0 i:28 i:4 i:1234");
        var found = new SfntDirectory(0, 1).Find(data, SfntDirectory.Head);
        var inShortData = new SfntDirectory(0, 1).Find(data.AsSpan(0, SfntDirectory.HeaderSize - 1), SfntDirectory.Head);

        await Assert.That(found.Length).IsEqualTo(TableLength);
        await Assert.That(inShortData).IsEqualTo(default(TableRange));
        await Assert.That(new SfntDirectory(data.Length, 1).Find(data, SfntDirectory.Head)).IsEqualTo(default(TableRange));
    }
}
