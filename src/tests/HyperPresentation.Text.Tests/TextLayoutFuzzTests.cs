// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Lays out text the first face has every character of, and checks the glyphs placed, their order and the width against the face's own advances.</summary>
public sealed class TextLayoutFuzzTests
{
    /// <summary>The longest text tried.</summary>
    private const int LongestText = 20;

    /// <summary>The largest size tried.</summary>
    private const int LargestSize = 200;

    /// <summary>The generator of letters as code points.</summary>
    private static readonly Gen<int> Letter = Gen.Char['a', 'z'].Select(static letter => (int)letter);

    /// <summary>Verifies text in a face that has every character is placed as one glyph a character in that face, left to right with no gaps, and the width is where the last glyph ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TextTheFaceHasInFull_IsPlacedGlyphByGlyph()
    {
        var cases = new CaseCount();
        Gen.Select(Letter, Gen.Int[0, LongestText], Gen.Float[0, LargestSize]).Sample(
            (mapped, length, size) =>
            {
                _ = cases.Add();
                var face = FontFace.Open(TestFonts.WithCharacter(mapped), 0)!;
                var text = new string((char)mapped, length);
                var layout = new TextLayout();
                var width = layout.Run(text, face, size);
                var placed = layout.Placed;
                var advance = face.Advance(1, size);
                var ok = placed.Count == length && width >= 0 && FuzzFloats.Near(width, face.Measure(text, size));
                for (var i = 0; ok && i < placed.Count; i++)
                {
                    ok = ReferenceEquals(placed[i].Font, face) && placed[i].Glyph == 1 && FuzzFloats.Near(placed[i].X, i * advance);
                }

                return ok;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a layout used again forgets what an earlier run placed, and nothing at all has no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ARunAfterAnother_PlacesOnlyItsOwnGlyphs()
    {
        var cases = new CaseCount();
        Gen.Select(Letter, Gen.Int[0, LongestText], Gen.Int[0, LongestText], Gen.Float[1, LargestSize]).Sample(
            (mapped, first, second, size) =>
            {
                _ = cases.Add();
                var face = FontFace.Open(TestFonts.WithCharacter(mapped), 0)!;
                var layout = new TextLayout();
                _ = layout.Run(new string((char)mapped, first), face, size);
                var width = layout.Run(new string((char)mapped, second), face, size);
                return layout.Placed.Count == second && (second > 0 || width == 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
