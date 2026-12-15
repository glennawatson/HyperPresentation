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
                _ = Refused(() => runs.Measure(text, style));
                _ = Refused(() => (int)painter.Measure(text, Math.Min(Math.Max(length, 0), text.Length), style));
                using (var pass = backend.BeginFrame())
                {
                    _ = Refused(() =>
                    {
                        painter.Draw(pass, text, 0, 0, colour, style);
                        return 0;
                    });
                }

                return lineHeight >= 0 && (width is null ? again is null && run is null : width >= 0 && width == again && (run is null or 0 || run == width + RunPadding));
            },
            iter: FuzzCounts.CostlyIterations,
            print: static fuzz => $"text \"{fuzz.Item1}\" style {fuzz.Item2} length {fuzz.Item4}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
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
