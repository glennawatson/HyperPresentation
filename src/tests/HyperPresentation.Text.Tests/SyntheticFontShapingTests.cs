// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the choices the shaper makes about characters a font lacks, with fonts that have only the characters a test gives them.</summary>
public sealed class SyntheticFontShapingTests
{
    /// <summary>Verifies the number of glyphs a text shapes to in a font that has only some characters.</summary>
    /// <param name="text">The code points of the text in hexadecimal.</param>
    /// <param name="fontHas">The code points the font has a glyph for, in hexadecimal.</param>
    /// <param name="glyphs">The expected number of glyphs.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0E33", "0E4D 0E32", 2)]
    [Arguments("0E33", "0E33", 1)]
    [Arguments("0EB3", "0ECD 0EB2", 2)]
    [Arguments("1112 1161 11AB", "D558 D55C", 1)]
    [Arguments("1112 1161 11AB", "0041", 3)]
    [Arguments("0B95 0BCC", "0B95 0BC6 0BD7", 3)]
    [Arguments("0B95 0BCC", "0B95 0BCC", 2)]
    [Arguments("0061 200D 0062", "0061 0062", 2)]
    [Arguments("0061 200D 0062", "0061 0062 200D", 2)]
    [Arguments("05D0 0028 05D1", "05D0 05D1 0029", 3)]
    public async Task Shape_ChoosesWhatTheFontHas(string text, string fontHas, int glyphs)
    {
        var program = TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(Parse(fontHas))));
        var shaped = new List<ShapedGlyph>();

        _ = new OpenTypeShaper(new ShapingFont(program)).Shape(string.Concat(Parse(text).Select(char.ConvertFromUtf32)), ShapingOptions.Default, shaped);

        await Assert.That(shaped.Count).IsEqualTo(glyphs);
    }

    /// <summary>Verifies that a bracket in right to left text is replaced by its mirror image when the font has the mirror image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_RightToLeftBracket_UsesTheMirrorGlyph()
    {
        var program = TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(Parse("05D0 05D1 0029"))));
        var shaped = new List<ShapedGlyph>();

        _ = new OpenTypeShaper(new ShapingFont(program)).Shape(string.Concat(Parse("05D0 0028 05D1").Select(char.ConvertFromUtf32)), ShapingOptions.Default, shaped);

        await Assert.That(shaped.TrueForAll(static glyph => glyph.Glyph != 0)).IsTrue();
    }

    /// <summary>Lists the code points of a text of hexadecimal words.</summary>
    /// <param name="hex">The code points in hexadecimal separated by spaces.</param>
    /// <returns>The code points.</returns>
    private static int[] Parse(string hex) => [.. hex.Split(' ').Select(static word => int.Parse(word, NumberStyles.HexNumber, CultureInfo.InvariantCulture))];
}
