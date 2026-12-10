// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Text.Tests;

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

    /// <summary>Latin text followed by Devanagari text, which takes a second face.</summary>
    private const string Mixed = "Hello कर्म";

    /// <summary>A family number no family has, so the face of the style falls back to the sans face.</summary>
    private const int NoFamily = 9;

    /// <summary>More labels than a run cache keeps.</summary>
    private const int Beyond = 800;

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
        await Assert.That(first.Height).IsEqualTo(runs.LineHeight(Style));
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

    /// <summary>Verifies that text with characters of another script is laid out from several faces and drawn into a surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_MixedScripts_DrawsEveryFace()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);

        var plain = runs.Get(Word, Style, Black);
        var mixed = runs.Get(Mixed, Style, Black);

        await Assert.That(mixed.Surface).IsNotNull();
        await Assert.That(mixed.Width).IsGreaterThan(plain.Width);
        await Assert.That(runs.Width(Mixed, Style)).IsGreaterThan(runs.Width(Word, Style));
    }

    /// <summary>Verifies that empty text, a missing size and empty strings give runs with no surface and no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_NothingToDraw_IsAnEmptyRun()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);

        await Assert.That(runs.Get(string.Empty, Style, Black).Surface).IsNull();
        await Assert.That(runs.Get(Word, new(0, TextWeight.Normal), Black).Surface).IsNull();
        await Assert.That(runs.Measure(string.Empty, Style)).IsEqualTo(0);
        await Assert.That(runs.Width(string.Empty, Style)).IsEqualTo(0);
        await Assert.That(() => runs.Get(null!, Style, Black)).Throws<ArgumentNullException>();
        await Assert.That(() => runs.Width(null!, Style)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TextRuns(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the kept runs and widths are let go when too many are kept, and that every family and weight has a line height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_PastCapacity_StartsOver()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        var runs = new TextRuns(backend.Surfaces);
        for (var i = 0; i < Beyond; i++)
        {
            _ = runs.Get(i.ToString(CultureInfo.InvariantCulture), Style, Black);
            _ = runs.Width(i.ToString(CultureInfo.InvariantCulture), Style);
        }

        runs.Dispose();
        runs.Dispose();

        await Assert.That(runs.Get(Word, Style, Black).Surface).IsNotNull();
        await Assert.That(runs.LineHeight(new(Size, TextWeight.Strong) { Family = TextFamily.Mono })).IsGreaterThan(0);
        await Assert.That(runs.LineHeight(new(Size, TextWeight.Normal) { Family = TextFamily.Serif })).IsGreaterThan(0);
        await Assert.That(runs.LineHeight(new(Size, TextWeight.Normal) { Family = (TextFamily)NoFamily })).IsEqualTo(runs.LineHeight(Style));
        await Assert.That(TextRuns.LineHeightOf(null, Size)).IsEqualTo(0);
    }

    /// <summary>Verifies that the painter measures nothing for no text, and measures prefixes, and that drawing nothing draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Painter_NothingToMeasureOrDraw_IsZero()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(Side, Side));
        using var painter = new FontTextPainter(backend.Surfaces);
        using var runs = new TextRuns(backend.Surfaces, painter.Faces);
        using var pass = backend.BeginFrame();

        painter.Draw(pass, string.Empty, 0, 0, Black, Style);
        painter.Draw(pass, Word, 0, 0, Black, new(0, TextWeight.Normal));

        await Assert.That(painter.Measure(null!, Style)).IsEqualTo(0);
        await Assert.That(painter.Measure(string.Empty, 1, Style)).IsEqualTo(0);
        await Assert.That(painter.Measure(Word, 0, Style)).IsEqualTo(0);
        await Assert.That(painter.Measure(Word, Word.Length + 1, Style)).IsEqualTo(painter.Measure(Word, Style));
        await Assert.That(painter.LineHeight(Style)).IsEqualTo(runs.LineHeight(Style));
        await Assert.That(runs.Faces).IsSameReferenceAs(painter.Faces);
        await Assert.That(() => painter.Draw(null!, Word, 0, 0, Black, Style)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a script the sans face lacks takes a bundled script face, so it is not drawn as missing boxes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherScript_TakesABundledFace()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);
        const string thai = "สวัสดี";

        var sans = new BundledFaces().Get(TextFamily.Sans, false, false)!;

        await Assert.That(sans.HasAll(thai)).IsFalse();
        await Assert.That(runs.Measure(thai, Style)).IsGreaterThan(0);
    }

    /// <summary>
    /// Verifies that text of no size measures nothing, and that text too large for one surface is not drawn and has a line height
    /// that does not wrap round, where each used to give a negative width or fail sizing the run.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SizesOutsideTheScreen_MeasureAndDrawNothing()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        using var runs = new TextRuns(backend.Surfaces);
        var negative = new TextStyle(-1, TextWeight.Normal);
        var huge = new TextStyle(int.MaxValue, TextWeight.Strong) { Family = TextFamily.Mono };

        using (Assert.Multiple())
        {
            await Assert.That(runs.Measure(Word, negative)).IsEqualTo(0);
            await Assert.That(runs.LineHeight(negative)).IsGreaterThanOrEqualTo(0);
            await Assert.That(runs.Get(Word, huge, Black).Surface).IsNull();
            await Assert.That(runs.LineHeight(huge)).IsEqualTo(int.MaxValue);
        }
    }
}
