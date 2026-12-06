// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the private dictionary of a CFF font gives its widths and local subroutines.</summary>
public sealed class CffPrivateTests
{
    /// <summary>The data the relative offset tests measure against.</summary>
    private const int DataLength = 10;

    /// <summary>The offset the relative offset tests start from.</summary>
    private const int BaseOffset = 4;

    /// <summary>A relative offset that fits.</summary>
    private const int FittingRelative = 3;

    /// <summary>A relative offset that runs past the data.</summary>
    private const int TooFarRelative = 7;

    /// <summary>The size of the dictionary in the subroutine test: three operators with one five byte operand each.</summary>
    private const int ThreeEntries = 18;

    /// <summary>Verifies the widths and local subroutines the dictionary gives.</summary>
    /// <param name="dict">The dictionary as text.</param>
    /// <param name="expected">The subroutine count, default width and nominal width.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("300 defaultwidth 400 nominalwidth", "0/300/400")]
    [Arguments("50.5 defaultwidth 7 unknown 9 nominalwidth", "0/50.5/9")]
    [Arguments("0 subrs", "0/0/0")]
    [Arguments("", "0/0/0")]
    public async Task Read_GivesTheWidths(string dict, string expected)
    {
        var bytes = CffFontBuilder.Dict(dict);

        await Assert.That(Describe(CffPrivate.Read(bytes, bytes.Length, 0))).IsEqualTo(expected);
    }

    /// <summary>Verifies that the local subroutines are found after the dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_FindsTheLocalSubroutines()
    {
        var dict = CffFontBuilder.Dict("300 defaultwidth 400 nominalwidth 18 subrs");
        byte[] data = [.. dict, .. CffFontBuilder.Index("ab"u8.ToArray())];

        await Assert.That(dict.Length).IsEqualTo(ThreeEntries);
        await Assert.That(Describe(CffPrivate.Read(data, dict.Length, 0))).IsEqualTo("1/300/400");
    }

    /// <summary>Verifies that a size of zero gives an empty private dictionary without reading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_SizeZero_IsEmpty() =>
        await Assert.That(Describe(CffPrivate.Read([], 0, 0))).IsEqualTo("0/0/0");

    /// <summary>Verifies that a negative or out-of-range subroutine offset is refused.</summary>
    /// <param name="dict">The dictionary as text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("-5 subrs")]
    [Arguments("1000 subrs")]
    public async Task Read_BadSubroutineOffset_Throws(string dict)
    {
        var bytes = CffFontBuilder.Dict(dict);

        await Assert.That(() => CffPrivate.Read(bytes, bytes.Length, 0)).Throws<FontFormatException>();
    }

    /// <summary>Verifies that a dictionary outside the data is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_DictionaryOutsideTheData_Throws() =>
        await Assert.That(static () => CffPrivate.Read([], 1, 0)).Throws<FontFormatException>();

    /// <summary>Verifies that an offset relative to the dictionary is added when it fits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RelativeOffset_Fits_AddsTheOffset() =>
        await Assert.That(CffPrivate.RelativeOffset(new byte[DataLength], BaseOffset, FittingRelative)).IsEqualTo(BaseOffset + FittingRelative);

    /// <summary>Verifies that offsets that leave the data are refused.</summary>
    /// <param name="offset">The base offset.</param>
    /// <param name="relative">The relative offset.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BaseOffset, -1)]
    [Arguments(-1, FittingRelative)]
    [Arguments(DataLength + 1, 0)]
    [Arguments(BaseOffset, TooFarRelative)]
    public async Task RelativeOffset_OutsideTheData_Throws(int offset, int relative) =>
        await Assert.That(() => CffPrivate.RelativeOffset(new byte[DataLength], offset, relative)).Throws<FontFormatException>();

    /// <summary>Describes a private dictionary.</summary>
    /// <param name="value">The dictionary.</param>
    /// <returns>The subroutine count, default width and nominal width separated by slashes.</returns>
    private static string Describe(CffPrivate value) => $"{value.Subrs.Count}/{value.DefaultWidth}/{value.NominalWidth}";
}
