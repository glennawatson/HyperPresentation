// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a field draws the runs of text a spell checker marked.</summary>
public sealed class TextUnderlineTests
{
    /// <summary>The frame's width.</summary>
    private const int Wide = 240;

    /// <summary>The frame's height.</summary>
    private const int Tall = 40;

    /// <summary>The text drawn.</summary>
    private const string Words = "A wrod in a sentense";

    /// <summary>The most runs of one field.</summary>
    private const int MostRuns = 4;

    /// <summary>Where the misspelled word starts.</summary>
    private const int WordStart = 2;

    /// <summary>How long the misspelled word is.</summary>
    private const int WordLength = 4;

    /// <summary>How far past the text a fuzzed run may start or reach.</summary>
    private const int Beyond = 5;

    /// <summary>How far before the text a run starts.</summary>
    private const int Before = -9;

    /// <summary>Verifies a run is drawn, and a run of nothing or outside the text is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Runs_AreDrawnOnlyWhereTheyHoldText()
    {
        var none = Drawn([]);
        var marked = Drawn([new(WordStart, WordLength)]);
        var empty = Drawn([new(WordStart, 0)]);
        var negative = Drawn([new(WordStart, -WordLength)]);
        var outside = Drawn([new(Words.Length + 1, WordLength), new(Before, WordStart)]);

        await Assert.That(marked).IsNotEquivalentTo(none);
        await Assert.That(empty).IsEquivalentTo(none);
        await Assert.That(negative).IsEquivalentTo(none);
        await Assert.That(outside).IsEquivalentTo(none);
    }

    /// <summary>Verifies a field keeps its runs, and a missing list means none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Field_KeepsItsRuns()
    {
        var field = new TextField { Text = Words };
        TextUnderline[] runs = [new(WordStart, WordLength)];

        field.Underlines = runs;
        var kept = field.Underlines;
        field.Underlines = null!;

        await Assert.That(kept).IsEquivalentTo(runs);
        await Assert.That(field.Underlines).IsEmpty();
        await Assert.That(ElementTextInput.ContentOf(new() { Text = Words, Underlines = runs }, string.Empty, 0, 0).Underlines).IsEquivalentTo(runs);
        await Assert.That(default(TextFieldContent).Underlines).IsEmpty();
    }

    /// <summary>Fuzzes runs: a frame differs from the unmarked one exactly when some run holds some of the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRuns_DrawWhenTheyHoldText() =>
        Gen.Select(Gen.Int[-Beyond, Words.Length + Beyond], Gen.Int[-Beyond, Words.Length + Beyond]).Array[0, MostRuns].Sample(
            static runs =>
            {
                var marked = Array.ConvertAll(runs, static run => new TextUnderline(run.Item1, run.Item2));
                var holds = Array.Exists(marked, static run => Math.Max(run.Start, 0) < Math.Min(run.Start + Math.Max(run.Length, 0), Words.Length));
                return holds == !Drawn(marked).SequenceEqual(Drawn([]));
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Draws a field of the text with some runs marked and gives the frame's bytes.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>The frame's pixels.</returns>
    private static byte[] Drawn(TextUnderline[] runs)
    {
        using var frame = new CpuFrame(Wide, Tall);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, frame.Shapes, new BlockTextPainter());
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
            TextFieldPainter.Draw(pass, look, new(0, 0, Wide, Tall), new(Words, string.Empty, -1, 0, 0, 0) { Underlines = runs }, ControlState.None);
        }

        return [.. frame.Backend.FramePixels];
    }
}
