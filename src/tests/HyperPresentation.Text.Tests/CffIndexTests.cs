// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that CFF INDEX structures are read and bounds-checked.</summary>
public sealed class CffIndexTests
{
    /// <summary>A position past the end of a two byte INDEX.</summary>
    private const int PastTheEnd = 4;

    /// <summary>The offset array start of the hand-built INDEX that holds one object with one byte offsets.</summary>
    private const int OffsetsStart = 3;

    /// <summary>The data base of that INDEX.</summary>
    private const int DataBase = 4;

    /// <summary>Verifies that every offset size reads its objects.</summary>
    /// <param name="hex">The INDEX bytes as hexadecimal text.</param>
    /// <param name="expected">The objects as text, then the end position.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0001 01 01 03 6162", "ab|7")]
    [Arguments("0002 01 01 02 04 6162 63", "a|bc|9")]
    [Arguments("0001 02 0001 0003 6162", "ab|9")]
    [Arguments("0001 03 000001 000003 6162", "ab|11")]
    [Arguments("0001 04 00000001 00000003 6162", "ab|13")]
    [Arguments("0000", "|2")]
    public async Task Read_ReadsTheObjects(string hex, string expected) =>
        await Assert.That(ReadObjects(HexBytes.Parse(hex))).IsEqualTo(expected);

    /// <summary>Verifies that an INDEX that does not fit its data is refused.</summary>
    /// <param name="hex">The INDEX bytes as hexadecimal text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("00")]
    [Arguments("0001 01 01")]
    [Arguments("0001 00 01 03 6162")]
    [Arguments("0001 05 01 03 6162")]
    [Arguments("0001 01 02 03 6162")]
    [Arguments("0001 01 01 00 6162")]
    [Arguments("0001 01 01 09 61")]
    public async Task Read_BadIndex_Throws(string hex) =>
        await Assert.That(() => ReadObjects(HexBytes.Parse(hex))).Throws<FontFormatException>();

    /// <summary>Verifies that reading from a position outside the data is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_PositionOutsideTheData_Throws()
    {
        await Assert.That(static () => ReadAt(HexBytes.Parse("0000"), -1)).Throws<FontFormatException>();
        await Assert.That(static () => ReadAt(HexBytes.Parse("0000"), PastTheEnd)).Throws<FontFormatException>();
    }

    /// <summary>Verifies that an object whose offsets are reversed or past the data is refused.</summary>
    /// <param name="hex">The data the INDEX header points into.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0001 01 03 01 6162")]
    [Arguments("0001 01 01 09 6162")]
    public async Task Get_BadOffsets_Throws(string hex) =>
        await Assert.That(() => GetFirst(HexBytes.Parse(hex))).Throws<FontFormatException>();

    /// <summary>Verifies that an object number outside the INDEX gives nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_OutOfRange_IsEmpty()
    {
        var data = CffFontBuilder.Index("ab"u8.ToArray());

        await Assert.That(GetLength(data, -1)).IsEqualTo(0);
        await Assert.That(GetLength(data, 1)).IsEqualTo(0);
    }

    /// <summary>Reads an INDEX at the start of the data and lists its objects.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The objects as text separated by bars, then the end position.</returns>
    private static string ReadObjects(byte[] data)
    {
        var index = CffIndex.Read(data, 0, out var end);
        var objects = new List<string>();
        for (var i = 0; i < index.Count; i++)
        {
            objects.Add(System.Text.Encoding.ASCII.GetString(index.Get(data, i)));
        }

        return $"{string.Join('|', objects)}|{end}";
    }

    /// <summary>Reads an INDEX at a position.</summary>
    /// <param name="data">The data.</param>
    /// <param name="position">The position.</param>
    /// <returns>The object count.</returns>
    private static int ReadAt(byte[] data, int position) => CffIndex.Read(data, position, out _).Count;

    /// <summary>Gets the first object of an INDEX whose header describes one object, without checking the offsets first.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The object length.</returns>
    private static int GetFirst(byte[] data) => new CffIndex(1, 1, OffsetsStart, DataBase).Get(data, 0).Length;

    /// <summary>Gets the length of one object.</summary>
    /// <param name="data">The data.</param>
    /// <param name="number">The object number.</param>
    /// <returns>The length.</returns>
    private static int GetLength(byte[] data, int number) => CffIndex.Read(data, 0, out _).Get(data, number).Length;
}
