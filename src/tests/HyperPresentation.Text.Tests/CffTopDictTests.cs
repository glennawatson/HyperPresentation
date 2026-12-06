// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the top dictionary of a CFF font gives its offsets, bounds and matrix.</summary>
public sealed class CffTopDictTests
{
    /// <summary>Verifies that every operator the font reader uses is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_GivesTheOffsetsAndGeometry()
    {
        var top = CffTopDict.Read(CffFontBuilder.Dict(
            "5 charset 6 encoding 7 charstrings 8 9 private 10 fdarray 11 fdselect 0 0 0 ros 100 200 -50 -60 bbox 0.5 0 0 0.25 3 4 matrix"));

        var described = $"{top.Charset}/{top.Encoding}/{top.CharStrings}/{top.PrivateSize}/{top.PrivateOffset}/{top.FdArray}/{top.FdSelect}/{top.IsCid}";

        await Assert.That(described).IsEqualTo("5/6/7/8/9/10/11/True");
        await Assert.That(top.BoundingBox.ToString()).IsEqualTo("FontBounds { Left = -50, Bottom = -60, Right = 100, Top = 200 }");
        await Assert.That(top.Matrix?.ToString()).IsEqualTo("FontMatrix { A = 0.5, B = 0, C = 0, D = 0.25, E = 3, F = 4 }");
    }

    /// <summary>Verifies that an empty dictionary, a short matrix and an unknown operator leave the defaults.</summary>
    /// <param name="text">The dictionary as text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("0.5 0 0 0.25 3 matrix")]
    [Arguments("4 unknown")]
    public async Task Read_NothingUseful_KeepsTheDefaults(string text) =>
        await Assert.That(CffTopDict.Read(CffFontBuilder.Dict(text))).IsEqualTo(CffTopDict.Default);

    /// <summary>Verifies that a negative offset is refused.</summary>
    /// <param name="text">The dictionary as text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("-1 charset")]
    [Arguments("-1 5 private")]
    public async Task Read_NegativeOffset_Throws(string text)
    {
        var dict = CffFontBuilder.Dict(text);

        await Assert.That(() => CffTopDict.Read(dict)).Throws<FontFormatException>();
    }
}
