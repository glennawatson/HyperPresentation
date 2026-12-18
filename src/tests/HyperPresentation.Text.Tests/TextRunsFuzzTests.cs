// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Lays out, measures and draws any text in any style through the text runs and the text painter: hostile fragments, any characters
/// including lone surrogates, and text mixing scripts, directions, joiners and marks. Nothing escapes, widths and line heights are never negative, a run's
/// surface is as wide as the text measures with a pixel of room either side, and measuring the same text twice gives the same width.
/// </summary>
public sealed class TextRunsFuzzTests
{
    /// <summary>The side of the frame drawn into.</summary>
    private const int FrameSide = 64;

    /// <summary>The largest text size tried.</summary>
    private const int LargestSize = 96;

    /// <summary>The pixels a run's surface leaves either side of its text, together.</summary>
    private const int RunPadding = 2;

    /// <summary>A size far past any a screen shows.</summary>
    private const int HugeSize = 1000;

    /// <summary>The longest text tried.</summary>
    private const int LongestText = 24;

    /// <summary>Gets text: hostile fragments, any characters, and pieces of several scripts run together.</summary>
    private static Gen<string> Texts { get; } = Gen.Frequency(
        (FuzzCounts.Common, FuzzValues.Text.Select(static text => text ?? string.Empty)),
        (FuzzCounts.Common, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, LongestText]),
        (FuzzCounts.Common, Gen.OneOf("Hello ", "مرحبا ", "שלום ", "नमस्ते ", "こんにちは", "ကမ္ဘာ", "e\u0301", "fi ffl", "\u200d\u200c", "\u202e", "😀👍🏽", "\t\n").Array[0, 4]
            .Select(string.Concat)));

    /// <summary>Gets styles: ordinary sizes, sizes outside what is sensible, and every family and weight, defined or not.</summary>
    private static Gen<TextStyle> Styles { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.Int[1, LargestSize]), (FuzzCounts.Rare, Gen.OneOf(0, -1, int.MinValue, int.MaxValue, HugeSize))),
        Gen.Int[-1, 2].Select(static weight => (TextWeight)weight),
        Gen.Int[-1, 3].Select(static family => (TextFamily)family),
        static (size, weight, family) => new TextStyle(size, weight) { Family = family });

    /// <summary>
    /// Verifies that any text in any style lays out, measures and draws without failing, its width is not negative, its run is as
    /// wide as it measures, and measuring it again gives the same width.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_LaysOutMeasuresAndDraws()
    {
        var checkedCases = 0;
        var faces = new BundledFaces();
        Gen.Select(Texts, Styles, Gen.UInt, Gen.Int[-1, LongestText + 1]).Sample(
            (text, style, colour, length) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                backend.Resize(new(FrameSide, FrameSide));
                using var runs = new TextRuns(backend.Surfaces, faces);
                using var painter = new FontTextPainter(backend.Surfaces, faces);
                var lineHeight = runs.LineHeight(style);
                var width = Refused(() => runs.Width(text, style));
                var again = Refused(() => runs.Width(text, style));
                var run = Refused(() => runs.Get(text, style, colour).Width);
                var spanWidth = Refused(() => runs.Width(text.AsSpan(), style));
                var spanRun = Refused(() => runs.Get(text.AsSpan(), style, colour).Width);
                var spanMeasure = Refused(() => (int)painter.Measure(text.AsSpan(), style));
                _ = Refused(() => runs.Measure(text, style));
                _ = Refused(() => (int)painter.Measure(text, Math.Min(Math.Max(length, 0), text.Length), style));
                using (var pass = backend.BeginFrame())
                {
                    _ = Refused(() =>
                    {
                        painter.Draw(pass, text, 0, 0, colour, style);
                        painter.Draw(pass, text.AsSpan(), 0, 0, colour, style);
                        return 0;
                    });
                }

                var sameAsString = spanWidth == width && spanRun == run && spanMeasure == Refused(() => (int)painter.Measure(text, style));
                return sameAsString && lineHeight >= 0 && (width is null ? again is null && run is null : width >= 0 && width == again && (run is null or 0 || run == width + RunPadding));
            },
            iter: FuzzCounts.CostlyIterations,
            print: static fuzz => $"text \"{fuzz.Item1}\" style {fuzz.Item2} length {fuzz.Item4}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies measuring without keeping, the kept width of a string, and the kept width of a span all agree, and a run asked for again is the same run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EveryWayOfAsking_GivesTheSameAnswer()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(FrameSide, FrameSide));
        using var runs = new TextRuns(backend.Surfaces, faces);
        Gen.Select(Gen.String[Gen.Char['a', 'z'], 0, LongestText], Gen.Int[1, LargestSize], Gen.Enum<TextWeight>(), Gen.Enum<TextFamily>(), Gen.UInt).Sample(
            (text, size, weight, family, color) =>
            {
                _ = cases.Add();
                var style = new TextStyle(size, weight) { Family = family };
                var first = runs.Get(text, style, color);
                var second = runs.Get(text.AsSpan(), style, color);
                var width = runs.Measure(text, style);
                return width == runs.Width(text, style) && width == runs.Width(text.AsSpan(), style) && first == second
                    && runs.LineHeight(style) == TextRuns.LineHeightOf(runs.FaceOf(style), size) && (text.Length > 0 || (width == 0 && first.Surface is null));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await cases.AssertRanAsync(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the line height of any size, awkward ones included, is never negative, and is nothing without a face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySize_GivesALineHeightThatIsNotNegative()
    {
        var cases = new CaseCount();
        var face = new BundledFaces().Get(TextFamily.Sans, false, false);
        Gen.Float.Special.Sample(
            size =>
            {
                _ = cases.Add();
                return TextRuns.LineHeightOf(face, size) >= 0 && TextRuns.LineHeightOf(null, size) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the face of any style is the bundled face of its family and weight, or the plain sans face when there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStyle_HasItsBundledFaceOrTheSansFace()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces, faces);
        Styles.Sample(
            style =>
            {
                _ = cases.Add();
                var expected = faces.Get(style.Family, style.Weight == TextWeight.Strong, false) ?? faces.Get(TextFamily.Sans, false, false);
                return ReferenceEquals(runs.FaceOf(style), expected) && ReferenceEquals(runs.Faces, faces);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the documented refusals of missing arguments, and that letting the runs go twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefusedWithTheDocumentedException()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        var runs = new TextRuns(backend.Surfaces);
        var style = new TextStyle(1, TextWeight.Normal);
        using (Assert.Multiple())
        {
            _ = await Assert.That(static () => new TextRuns(null!)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => new TextRuns(backend.Surfaces, null!)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => runs.Width((string)null!, style)).Throws<ArgumentNullException>();
            _ = await Assert.That(() => runs.Get((string)null!, style, 0)).Throws<ArgumentNullException>();
            runs.Dispose();
            runs.Dispose();
            await Assert.That(runs.Faces).IsNotNull();
        }
    }

    /// <summary>Runs a measurement, giving nothing for a style its contract refuses.</summary>
    /// <param name="measure">The measurement.</param>
    /// <returns>The width, or <see langword="null"/> when the style was refused.</returns>
    private static int? Refused(Func<int> measure)
    {
        try
        {
            return measure();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
