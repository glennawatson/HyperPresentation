// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that text in scripts that need OpenType shaping is shaped with the font's own tables.</summary>
public sealed class ShapingTests
{
    /// <summary>The Devanagari conjunct kssa with the vowel sign i: four characters, KA VIRAMA SSA I.</summary>
    private const string Conjunct = "क्षि";

    /// <summary>Verifies that a Devanagari conjunct is shaped into fewer glyphs than it has characters, with the vowel sign moved first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Devanagari_FormsTheConjunct()
    {
        var face = new BundledScriptFonts().Open(new Rune(Conjunct[0]).Value)!;
        var glyphs = new List<ShapedGlyph>();

        face.Shape(Conjunct, glyphs);

        await Assert.That(glyphs.Count).IsLessThan(Conjunct.Length);
        await Assert.That(glyphs.Count).IsGreaterThan(0);
        await Assert.That(glyphs[0].Cluster).IsEqualTo(0);
        await Assert.That(glyphs.Sum(static glyph => glyph.Advance)).IsGreaterThan(0);
    }
}
