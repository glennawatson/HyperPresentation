// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the glyph to font dictionary selection of a CID-keyed CFF font is read.</summary>
public sealed class CffFdSelectTests
{
    /// <summary>The number of font dictionaries the selections choose among.</summary>
    private const int FontDicts = 2;

    /// <summary>The number of glyphs the selections cover.</summary>
    private const int Glyphs = 3;

    /// <summary>Verifies the list and range formats, and that an unusable selection leaves every glyph on the first dictionary.</summary>
    /// <param name="hex">The data, which has one filler byte before the selection.</param>
    /// <param name="offset">The offset of the selection.</param>
    /// <param name="expected">The selected font dictionary of each glyph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("09 00 01 00 02", 1, "1 0 0")]
    [Arguments("09 03 0002 0000 01 0002 00 0003", 1, "1 1 0")]
    [Arguments("09 03 0001 0000 05 0003", 1, "0 0 0")]
    [Arguments("09 03 0001 000A 01 000C", 1, "0 0 0")]
    [Arguments("09 07 01 01 01", 1, "0 0 0")]
    [Arguments("09 00 01 00 02", 0, "0 0 0")]
    [Arguments("09 00 01 00 02", -1, "0 0 0")]
    public async Task Read_SelectsTheFontDictionary(string hex, int offset, string expected) =>
        await Assert.That(Select(hex, offset)).IsEqualTo(expected);

    /// <summary>Verifies that a selection that starts outside the data, or runs past it, is refused.</summary>
    /// <param name="hex">The data.</param>
    /// <param name="offset">The offset of the selection.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("09 00 01 00 02", 5)]
    [Arguments("09 00 01 00 02", -2)]
    [Arguments("09 00 01", 1)]
    public async Task Read_OutsideTheData_Throws(string hex, int offset) =>
        await Assert.That(() => Select(hex, offset)).Throws<FontFormatException>();

    /// <summary>Reads a selection.</summary>
    /// <param name="hex">The data as hexadecimal text.</param>
    /// <param name="offset">The offset of the selection.</param>
    /// <returns>The font dictionary of each glyph, separated by spaces.</returns>
    private static string Select(string hex, int offset) =>
        string.Join(' ', CffFdSelect.Read(HexBytes.Parse(hex), offset, Glyphs, FontDicts));
}
