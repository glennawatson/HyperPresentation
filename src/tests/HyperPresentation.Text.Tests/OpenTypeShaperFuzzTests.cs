// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Shapes any text in any direction and writing mode, from several threads, and checks the glyphs, clusters and direction against the text.</summary>
public sealed class OpenTypeShaperFuzzTests
{
    /// <summary>The most characters in a text.</summary>
    private const int MostCharacters = 20;

    /// <summary>The generator of lower case letters as characters.</summary>
    private static readonly Gen<char> Letter = Gen.Char['a', 'z'];

    /// <summary>The generator of text of any characters, lone surrogates and all.</summary>
    private static readonly Gen<string> Texts = Gen.Frequency(
        (FuzzCounts.Common, FuzzValues.Text.Select(static text => text ?? string.Empty)),
        (FuzzCounts.Common, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, MostCharacters]));

    /// <summary>Verifies letters shape to one glyph each in a cluster each, and the answer is true only for a forced right to left direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Letters_ShapeOneGlyphEachInTheirOwnCluster()
    {
        var cases = new CaseCount();
        var shaper = new OpenTypeShaper(new(TestFonts.Open(TestFonts.WithCharacter('a'))));
        Gen.Select(Letter.Array[0, MostCharacters], Gen.Enum<TextDirection>(), Gen.Enum<WritingMode>()).Sample(
            (letters, direction, mode) =>
            {
                _ = cases.Add();
                var output = new List<ShapedGlyph>();
                var rightToLeft = shaper.Shape(letters, new(mode) { Direction = direction }, output);
                int[] clusters = [.. output.Select(static glyph => glyph.Cluster).Order()];
                return output.Count == letters.Length && clusters.SequenceEqual(Enumerable.Range(0, letters.Length))
                    && output.TrueForAll(glyph => glyph.Glyph == (letters[glyph.Cluster] == 'a' ? 1 : 0))
                    && rightToLeft == (direction == TextDirection.RightToLeft && mode == WritingMode.Horizontal && letters.Length > 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any text in any options is shaped without failing, with every cluster inside the text, and a shared shaper gives from several threads what a new one gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_ShapesTheSameFromSeveralThreads()
    {
        var cases = new CaseCount();
        var font = TestFonts.Open(TestFonts.WithCharacter('a'));
        var shared = new OpenTypeShaper(new(font));
        Gen.Select(Texts, Gen.Enum<TextDirection>(), Gen.Enum<WritingMode>()).Sample(
            (text, direction, mode) =>
            {
                _ = cases.Add();
                ShapingOptions options = new(mode) { Direction = direction };
                var fromShared = new List<ShapedGlyph>();
                var fresh = new List<ShapedGlyph>();
                var first = shared.Shape(text, options, fromShared);
                var second = new OpenTypeShaper(new(font)).Shape(text, options, fresh);
                return first == second && fromShared.SequenceEqual(fresh)
                    && fromShared.TrueForAll(glyph => glyph.Cluster >= 0 && glyph.Cluster < text.Length && glyph.Glyph >= 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies empty text adds nothing and is not right to left, and a missing font, options or output is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyText_AddsNothing_AndMissingArgumentsAreRefused()
    {
        var shaper = new OpenTypeShaper(new(TestFonts.Open(TestFonts.WithCharacter('a'))));
        var output = new List<ShapedGlyph>();
        using (Assert.Multiple())
        {
            await Assert.That(shaper.Shape(string.Empty, ShapingOptions.Default, output)).IsFalse();
            await Assert.That(output).IsEmpty();
            _ = await Assert.That(static () => new OpenTypeShaper(null!)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => shaper.Shape("a", null!, output)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => shaper.Shape("a", ShapingOptions.Default, null!)).Throws<ArgumentNullException>();
        }
    }
}
