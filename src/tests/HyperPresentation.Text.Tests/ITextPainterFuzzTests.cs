// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text.Tests;

/// <summary>Calls the span overloads of a painter that writes only the string ones, and checks the interface's own versions pass the text on whole.</summary>
public sealed class ITextPainterFuzzTests
{
    /// <summary>The longest text tried.</summary>
    private const int LongestText = 24;

    /// <summary>The side of the frame the painter is given.</summary>
    private const int FrameSide = 8;

    /// <summary>The generator of text, lone surrogates and all.</summary>
    private static readonly Gen<string> Texts = Gen.Frequency(
        (FuzzCounts.Common, FuzzValues.Text.Select(static text => text ?? string.Empty)),
        (FuzzCounts.Common, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, LongestText]));

    /// <summary>Verifies the span overload of measuring asks the string overload for the same text, and returns its answer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MeasuringASpan_AsksForTheSameString()
    {
        var cases = new CaseCount();
        Gen.Select(Texts, Gen.Int[1, LongestText]).Sample(
            (text, size) =>
            {
                _ = cases.Add();
                var recorder = new RecordingTextPainter();
                ITextPainter painter = recorder;
                var width = painter.Measure(text.AsSpan(), new(size, TextWeight.Normal));
                return recorder.Measured.SequenceEqual([text]) && FuzzFloats.Near(width, text.Length + size);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the span overload of drawing passes the string overload the same text, position, colour and style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DrawingASpan_DrawsTheSameString()
    {
        var cases = new CaseCount();
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(FrameSide, FrameSide));
        Gen.Select(Texts, Gen.Double.Special, Gen.Double.Special, Gen.UInt, Gen.Int[1, LongestText]).Sample(
            (text, x, top, color, size) =>
            {
                _ = cases.Add();
                var recorder = new RecordingTextPainter();
                ITextPainter painter = recorder;
                using var pass = backend.BeginFrame();
                painter.Draw(pass, text.AsSpan(), x, top, color, new(size, TextWeight.Strong));
                return recorder.Drawn.Count == 1 && recorder.Drawn[0] == new Drawn(text, BitConverter.DoubleToInt64Bits(x), BitConverter.DoubleToInt64Bits(top), color, size);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await cases.AssertRanAsync();
    }

    /// <summary>A text painter that writes down what it is asked and measures a text as its length plus the size.</summary>
    private sealed class RecordingTextPainter : ITextPainter
    {
        /// <summary>Gets the texts measured.</summary>
        public List<string> Measured { get; } = [];

        /// <summary>Gets the draws asked for.</summary>
        public List<Drawn> Drawn { get; } = [];

        /// <inheritdoc/>
        public int LineHeight(in TextStyle style) => style.Size;

        /// <inheritdoc/>
        public double Measure(string text, in TextStyle style)
        {
            Measured.Add(text);
            return text.Length + style.Size;
        }

        /// <inheritdoc/>
        public double Measure(string text, int length, in TextStyle style) => Math.Min(length, text.Length);

        /// <inheritdoc/>
        public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style) =>
            Drawn.Add(new(text, BitConverter.DoubleToInt64Bits(x), BitConverter.DoubleToInt64Bits(top), argb, style.Size));
    }

    /// <summary>A draw a painter was asked for.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="XBits">The bits of the left edge.</param>
    /// <param name="TopBits">The bits of the top.</param>
    /// <param name="Color">The colour.</param>
    /// <param name="Size">The size.</param>
    private sealed record Drawn(string Text, long XBits, long TopBits, uint Color, int Size);
}
