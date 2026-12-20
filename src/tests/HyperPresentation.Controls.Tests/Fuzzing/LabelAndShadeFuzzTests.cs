// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="Labels"/>, <see cref="Frames"/> and <see cref="Shades"/>: text placing and measuring, framed boxes and the colours of states.</summary>
public sealed class LabelAndShadeFuzzTests
{
    /// <summary>The most a least width is drawn.</summary>
    private const double Farthest = 300;

    /// <summary>The farthest a character to underline is drawn past a text.</summary>
    private const int PastText = 14;

    /// <summary>Verifies that text of any kind is placed and measured finitely, draws the same twice, and that nothing measures no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Labels_AnyTextAndBox_MeasureAndDrawTheSame()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words, Gen.UInt, Gen.Int[-2, PastText]).Sample(
            (bounds, text, color, index) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var width = Labels.Width(look, text, look.Body);
                var top = Labels.TopOf(look, bounds, look.Body);
                return width >= 0 && double.IsFinite(width) && Labels.Width(look, string.Empty, look.Body) <= 0 && double.IsFinite(top)
                    && PainterRuns.Repeats((pass, shown) => Labels.Centered(pass, shown, bounds, text, color, shown.Body))
                    && PainterRuns.Repeats((pass, shown) => Labels.Centered(pass, shown, bounds, text.AsSpan(), color, shown.Body))
                    && PainterRuns.Repeats((pass, shown) => Labels.Leading(pass, shown, bounds, text, color, shown.Body))
                    && PainterRuns.Repeats((pass, shown) => Labels.Trailing(pass, shown, bounds, text, color, shown.Body))
                    && PainterRuns.Repeats((pass, shown) => Labels.Underline(pass, shown, bounds.X, bounds.Y, text, index, color));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a framed box and a labelled one draw the same twice for any colours, and that a label is never narrower than asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Frames_AnyColorsAndText_DrawTheSameAndMeasureAtLeastTheWidthAsked()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words, Gen.UInt, Gen.UInt, Gen.Int[0, 4], Gen.Double[0, Farthest]).Sample(
            (bounds, text, fill, outline, line, least) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var colors = new FrameColors(fill, outline, line, outline);
                var size = Frames.MeasureLabel(look, text, least);
                return size.Width >= least && size.Width >= Math.Ceiling(Labels.Width(look, text, look.Body)) && size.Height.CompareTo(look.Metrics.ControlHeight) == 0
                    && PainterRuns.Repeats((pass, shown) => Frames.Draw(pass, shown, bounds, colors))
                    && PainterRuns.Repeats((pass, shown) => Frames.Labelled(pass, shown, bounds, text, colors));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that every state's frame colours repeat, that the mixes lie between nothing and all, and that the state and mixing helpers follow their rules.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Shades_AnyStateAndColors_FollowTheRules()
    {
        double[] mixes =
        [
            Shades.OutlineMix, Shades.FrameMix, Shades.HoverMix, Shades.PressMix, Shades.DefaultMix, Shades.GrooveMix, Shades.DisabledMix,
            Shades.RowHighlightAlpha, Shades.ScrimAlpha, Shades.ShadowAlpha,
        ];
        var checkedCases = 0;
        Gen.Select(PainterRuns.States, PainterRuns.States, Gen.UInt, Gen.UInt).Sample(
            (state, flag, color, background) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var palette = look.Palette;
                return Shades.Button(look, state) == Shades.Button(look, state) && Shades.ToolButton(look, state) == Shades.ToolButton(look, state)
                    && Shades.View(look, state) == Shades.View(look, state) && Shades.Check(look, state) == Shades.Check(look, state)
                    && Shades.Has(state, flag) == ((state & flag) != 0)
                    && Shades.Fade(color, background) == ColorMath.Mix(color, background, Shades.DisabledMix)
                    && Shades.Separator(palette.View) == Shades.Mixed(palette.View, Shades.FrameMix)
                    && Shades.Groove(palette.View) == Shades.Mixed(palette.View, Shades.GrooveMix)
                    && (Shades.Shadow(palette) & 0x00FFFFFFU) == 0 && (Shades.Scrim(palette) & 0x00FFFFFFU) == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(Array.TrueForAll(mixes, static mix => mix is > 0 and < 1)).IsTrue();
    }
}
