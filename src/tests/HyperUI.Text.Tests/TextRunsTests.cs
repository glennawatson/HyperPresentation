// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Rendering.Cpu;

namespace HyperUI.Text.Tests;

/// <summary>Checks that runs of text are drawn, kept and placed.</summary>
public sealed class TextRunsTests
{
    /// <summary>The text size in pixels.</summary>
    private const int Size = 18;

    /// <summary>The frame's side.</summary>
    private const int Side = 200;

    /// <summary>A label the tests draw.</summary>
    private const string Label = "Save changes";

    /// <summary>A word the tests draw and measure.</summary>
    private const string Word = "Hello";

    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Opaque white.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>Gets the style the tests draw in.</summary>
    private static TextStyle Style => new(Size, TextWeight.Normal);

    /// <summary>Verifies that a run is drawn once, kept, and as wide as it measures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_KeepsTheRun()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);

        var first = runs.Get(Label, Style, Black);
        var again = runs.Get(Label, Style, Black);

        await Assert.That(again.Surface).IsSameReferenceAs(first.Surface);
        await Assert.That(first.Surface).IsNotNull();
        await Assert.That(first.Width).IsEqualTo(runs.Width(Label, Style) + 1 + 1);
        await Assert.That(first.Height).IsEqualTo(TextRuns.LineHeight(Style));
    }

    /// <summary>Verifies that placed text puts dark ink on a white frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_PutsInkInTheFrame()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(Side, Side));
        using var painter = new FontTextPainter(backend.Surfaces);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(White);
            painter.Draw(pass, Word, 0, 0, Black, Style);
        }

        var darkest = byte.MaxValue;
        var pixels = backend.FramePixels;
        for (var i = 0; i < pixels.Length; i += PixelBytes)
        {
            darkest = Math.Min(darkest, pixels[i]);
        }

        await Assert.That((int)darkest).IsLessThan(sbyte.MaxValue);
    }

    /// <summary>Verifies that measuring the start of a text is narrower than the whole and grows character by character.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasurePrefix_GrowsToTheWhole()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var painter = new FontTextPainter(backend.Surfaces);

        var one = painter.Measure(Word, 1, Style);
        var three = painter.Measure(Word, 1 + 1 + 1, Style);
        var all = painter.Measure(Word, Style);

        await Assert.That(one).IsGreaterThan(0);
        await Assert.That(three).IsGreaterThan(one);
        await Assert.That(painter.Measure(Word, Word.Length, Style)).IsEqualTo(all);
    }

    /// <summary>Verifies that a script the sans face lacks takes a bundled script face, so it is not drawn as missing boxes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherScript_TakesABundledFace()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);
        const string thai = "สวัสดี";

        var sans = BundledFaces.Get(TextFamily.Sans, false, false)!;

        await Assert.That(sans.HasAll(thai)).IsFalse();
        await Assert.That(runs.Measure(thai, Style)).IsGreaterThan(0);
    }
}
