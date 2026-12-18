// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Measures and draws any text and call sequence with the font text painter, and checks every way of asking agrees with the others.</summary>
public sealed class FontTextPainterFuzzTests
{
    /// <summary>The side of the frame drawn into.</summary>
    private const int FrameSide = 64;

    /// <summary>The largest text size tried.</summary>
    private const int LargestSize = 64;

    /// <summary>The longest text tried.</summary>
    private const int LongestText = 20;

    /// <summary>How far past both ends of a text the lengths measured reach.</summary>
    private const int LengthMargin = 3;

    /// <summary>The most steps in a call sequence.</summary>
    private const int MostSteps = 12;

    /// <summary>The texts a call sequence picks from.</summary>
    private static readonly string[] SequenceTexts = ["Hello", "fi ffl", "é", "HyperPresentation"];

    /// <summary>The shared faces, so each is read once.</summary>
    private static readonly BundledFaces Faces = new();

    /// <summary>The generator of text.</summary>
    private static readonly Gen<string> Texts = Gen.Frequency(
        (FuzzCounts.Common, Gen.String[Gen.Char['a', 'z'], 0, LongestText]),
        (FuzzCounts.Common, FuzzValues.Text.Select(static text => text ?? string.Empty)),
        (FuzzCounts.Rare, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, LongestText]));

    /// <summary>The generator of styles.</summary>
    private static readonly Gen<TextStyle> Styles = Gen.Select(
        Gen.Int[1, LargestSize],
        Gen.Enum<TextWeight>(),
        Gen.Enum<TextFamily>(),
        static (size, weight, family) => new TextStyle(size, weight) { Family = family });

    /// <summary>What a step of a call sequence does.</summary>
    private enum StepAction
    {
        /// <summary>Draws the text as a string.</summary>
        DrawString = 0,

        /// <summary>Draws the text as a span.</summary>
        DrawSpan = 1,

        /// <summary>Draws nothing.</summary>
        Skip = 2,
    }

    /// <summary>Verifies measuring a string, a span of it, and its start agree: the start is the measure of the cut text, and no text has no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EveryWayOfMeasuring_Agrees()
    {
        var cases = new CaseCount();
        using var backend = Backend();
        using var painter = new FontTextPainter(backend.Surfaces, Faces);
        Gen.Select(Texts, Styles, Gen.Int[-LengthMargin, LongestText + LengthMargin]).Sample(
            (text, style, length) =>
            {
                _ = cases.Add();
                var whole = painter.Measure(text, style);
                var cut = Math.Clamp(length, 0, text.Length);
                var start = painter.Measure(text, length, style);
                var expected = cut >= text.Length ? whole : painter.Measure(text.AsSpan(0, cut), style);
                return whole >= 0 && FuzzFloats.Near(whole, painter.Measure(text.AsSpan(), style)) && FuzzFloats.Near(start, length <= 0 ? 0 : expected)
                    && (text.Length > 0 || (whole <= 0 && start <= 0));
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the line height is not negative and is the height the text runs of the same faces give.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStyle_HasTheLineHeightOfItsFace()
    {
        var cases = new CaseCount();
        using var backend = Backend();
        using var painter = new FontTextPainter(backend.Surfaces, Faces);
        using var runs = new TextRuns(backend.Surfaces, Faces);
        Styles.Sample(
            style =>
            {
                _ = cases.Add();
                var height = painter.LineHeight(style);
                return height >= 0 && height == runs.LineHeight(style) && ReferenceEquals(painter.Faces, Faces);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies after any sequence of draws, measures and trims, a text measures what it measured the first time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCallSequence_KeepsWidthsStable()
    {
        var cases = new CaseCount();
        using var backend = Backend();
        var style = new TextStyle(LargestSize / FrameSide, TextWeight.Normal);
        Gen.Select(Gen.Int[0, SequenceTexts.Length - 1], Gen.Enum<StepAction>(), Gen.UInt).Array[1, MostSteps].Sample(
            steps =>
            {
                _ = cases.Add();
                using var painter = new FontTextPainter(backend.Surfaces, Faces);
                var first = new double?[SequenceTexts.Length];
                foreach (var (pick, action, color) in steps)
                {
                    var text = SequenceTexts[pick];
                    first[pick] ??= painter.Measure(text, style);
                    Draw(backend, painter, text, action, color, style);
                    _ = painter.Trim();
                    if (!FuzzFloats.Near(painter.Measure(text, style), first[pick]!.Value))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await cases.AssertRanAsync(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the documented refusals: missing surfaces, missing faces and a missing frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefusedWithTheDocumentedException()
    {
        using var backend = Backend();
        using var painter = new FontTextPainter(backend.Surfaces);
        var style = new TextStyle(1, TextWeight.Normal);
        using (Assert.Multiple())
        {
            _ = await Assert.That(static () => new FontTextPainter(null!)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => new FontTextPainter(backend.Surfaces, null!)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => painter.Draw(null!, "a", 0, 0, 0, style)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => painter.Draw(null!, "a".AsSpan(), 0, 0, 0, style)).Throws<ArgumentNullException>();
            await Assert.That(painter.Measure(null!, style)).IsEqualTo(0);
            await Assert.That(painter.Faces).IsNotNull();
        }
    }

    /// <summary>Draws text in a frame of its own, which has ended when this returns.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="painter">The painter.</param>
    /// <param name="text">The text.</param>
    /// <param name="action">What to do.</param>
    /// <param name="color">The colour.</param>
    /// <param name="style">The style.</param>
    private static void Draw(CpuRenderBackend backend, FontTextPainter painter, string text, StepAction action, uint color, in TextStyle style)
    {
        using var pass = backend.BeginFrame();
        if (action == StepAction.DrawString)
        {
            painter.Draw(pass, text, 0, 0, color, style);
        }
        else if (action == StepAction.DrawSpan)
        {
            painter.Draw(pass, text.AsSpan(), 0, 0, color, style);
        }
    }

    /// <summary>Makes a backend with a small frame.</summary>
    /// <returns>The backend.</returns>
    private static CpuRenderBackend Backend()
    {
        var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(FrameSide, FrameSide));
        return backend;
    }
}
