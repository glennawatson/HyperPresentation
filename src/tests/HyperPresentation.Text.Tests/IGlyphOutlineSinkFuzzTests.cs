// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the outline sinks every glyph of the bundled fonts, and checks the commands a font sends a sink make well-formed outlines.</summary>
public sealed class IGlyphOutlineSinkFuzzTests
{
    /// <summary>Verifies every glyph of a bundled font sends its sink contours that each start with a move, hold only drawing commands, and end with a close.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_SendsWellFormedContours()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(Gen.Enum<TextFamily>(), Gen.Bool, Gen.Bool, Gen.Int[0, ushort.MaxValue]).Sample(
            (family, bold, italic, pick) =>
            {
                _ = cases.Add();
                var program = faces.Get(family, bold, italic)!.Program;
                var sink = new RecordingOutlineSink();
                program.DecodeGlyph(pick % program.GlyphCount, ref sink);
                var open = false;
                foreach (var command in sink.Events)
                {
                    if (command[0] == 'M')
                    {
                        if (open)
                        {
                            return false;
                        }

                        open = true;
                    }
                    else if (command[0] == 'Z')
                    {
                        if (!open)
                        {
                            return false;
                        }

                        open = false;
                    }
                    else if (!open)
                    {
                        return false;
                    }
                }

                return !open;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a sink that ignores everything lets any glyph be decoded, and any commands be sent, without a failure or a change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphAndCommands_AreIgnoredByTheNullSink()
    {
        var cases = new CaseCount();
        var program = new BundledFaces().Get(TextFamily.Sans, false, false)!.Program;
        Gen.Select(Gen.Int[0, ushort.MaxValue], FuzzValues.Float, FuzzValues.Float).Sample(
            (pick, x, y) =>
            {
                _ = cases.Add();
                var sink = default(NullOutlineSink);
                program.DecodeGlyph(pick % program.GlyphCount, ref sink);
                sink.MoveTo(x, y);
                sink.LineTo(x, y);
                sink.QuadraticTo(x, y, x, y);
                sink.CubicTo(x, y, x, y, x, y);
                sink.Close();
                return sink == default;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
