// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Shapes runs of letters with a font that has no layout tables, and checks every character gets one glyph, in order, in its own cluster.</summary>
public sealed class SegmentShaperFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 20;

    /// <summary>The distance between one run's clusters and the next one's, so a cluster is not the place of a character.</summary>
    private const int ClusterStride = 3;

    /// <summary>Verifies every character of a run gets a glyph in order: the font's glyph for the character it has, and the missing glyph for any other, each in the cluster it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_GetsOneGlyphPerCharacterInOrder()
    {
        var cases = new CaseCount();
        var letters = Gen.Char['a', 'z'].Select(static letter => (int)letter);
        Gen.Select(letters, letters.Array[0, MostCharacters], Gen.Bool, Gen.Bool, Gen.Int[0, ClusterStride]).Sample(
            (mapped, run, rightToLeft, vertical, first) =>
            {
                _ = cases.Add();
                var font = new ShapingFont(TestFonts.Open(TestFonts.WithCharacter(mapped)));
                var context = new ShapingContext(font, new(font));
                var script = UnicodeScripts.Of(mapped);
                var plan = context.Layout.PlanFor(script, 0, rightToLeft, vertical, null);
                int[] clusters = [.. Enumerable.Range(0, run.Length).Select(index => first + (index * ClusterStride))];
                var output = new List<ShapedGlyph>();
                SegmentShaper.Shape(new(), context, plan, new(script, rightToLeft, vertical), run, clusters, output);
                return output.Count == run.Length && output.Select(static glyph => glyph.Cluster).SequenceEqual(clusters)
                    && output.Select(static glyph => glyph.Glyph).SequenceEqual(run.Select(letter => letter == mapped ? 1 : 0));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
