// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the slider, range slider, progress, scroll, list, busy and tab painters: their boxes, hit tests and drawing.</summary>
public sealed class RangePainterFuzzTests
{
    /// <summary>The farthest a number is drawn.</summary>
    private const double Farthest = 600;

    /// <summary>A fraction past the whole.</summary>
    private const double PastAll = 2;

    /// <summary>How many more ticks than a slider draws are asked for.</summary>
    private const int PastTicks = 8;

    /// <summary>The largest least thumb asked for.</summary>
    private const double LargestThumb = 40;

    /// <summary>The most rows a list holds.</summary>
    private const int MostRows = 30;

    /// <summary>Verifies that a slider's handle stays on its track, that a point reads back as a fraction from nothing to all, and that it draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SliderPainter_AnyFractionAndPoint_StaysOnTheTrack()
    {
        var checkedCases = 0;
        var fractions = Gen.Double[-1, PastAll];
        var places = Gen.Double[-Farthest, Farthest];
        var ticks = Gen.Int[-1, SliderPainter.MostTicks + PastTicks];
        Gen.Select(PainterRuns.Boxes, fractions, places, places, Gen.Bool, ticks, PainterRuns.States).Sample(
            (bounds, fraction, x, y, vertical, steps, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var size = SliderPainter.Measure(look, vertical);
                var flat = SliderPainter.Measure(look);
                var handle = SliderPainter.HandleBounds(look, bounds, fraction, vertical);
                var across = SliderPainter.HandleBounds(look, bounds, fraction);
                var at = SliderPainter.FractionAt(look, bounds, x, y, vertical);
                var along = SliderPainter.FractionAt(look, bounds, x);
                return PainterRuns.Same(size.Width, vertical ? flat.Height : flat.Width) && PainterRuns.Same(handle.Width, handle.Height) && PainterRuns.Same(across.Width, across.Height)
                    && at is >= 0 and <= 1 && along is >= 0 and <= 1
                    && PainterRuns.Repeats((pass, shown) => SliderPainter.Draw(pass, shown, bounds, fraction, state, vertical, steps))
                    && PainterRuns.Repeats((pass, shown) => SliderPainter.Draw(pass, shown, bounds, fraction, state))
                    && PainterRuns.Repeats((pass, shown) => SliderPainter.DrawTicks(pass, shown, bounds, vertical, steps));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a range slider names the nearer handle, hits only a handle or none, and draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RangeSliderPainter_AnyContentAndPoint_NamesAHandle()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.Double[0, 1], Gen.Double[0, 1], Gen.Bool, Gen.Double[-Farthest, Farthest], Gen.Int[0, 12], PainterRuns.States).Sample(
            (bounds, lower, upper, active, x, steps, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var content = new RangeSliderContent(Math.Min(lower, upper), Math.Max(lower, upper), active, -1, steps);
                var nearest = RangeSliderPainter.NearestHandle(look, bounds, content, x);
                var hit = RangeSliderPainter.HandleAt(look, bounds, content, x);
                return RangeSliderPainter.Measure(look) == SliderPainter.Measure(look)
                    && (nearest == RangeSliderPainter.LowerHandle || nearest == RangeSliderPainter.UpperHandle)
                    && (hit == RangeSliderPainter.NoHandle || hit == RangeSliderPainter.LowerHandle || hit == RangeSliderPainter.UpperHandle)
                    && PainterRuns.Repeats((pass, shown) => RangeSliderPainter.Draw(pass, shown, bounds, content, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a scroll thumb stays in its track for any place and length, and that the bar draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ScrollPainter_AnyPlaceAndLength_KeepsTheThumbOnTheTrack()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.Double[-1, PastAll], Gen.Double[-1, PastAll], Gen.Bool, Gen.Double[0, LargestThumb], PainterRuns.States).Sample(
            (bounds, start, length, down, least, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var thumb = ScrollPainter.ThumbBounds(look, bounds, start, length, down, least);
                var plain = ScrollPainter.ThumbBounds(look, bounds, start, length, down);
                var guessed = ScrollPainter.ThumbBounds(look, bounds, start, length);
                var span = new ScrollSpan(start, length, down);
                return Within(thumb, bounds) && Within(plain, bounds) && Within(guessed, bounds)
                    && PainterRuns.Repeats((pass, shown) => ScrollPainter.Draw(pass, shown, bounds, start, length, state))
                    && PainterRuns.Repeats((pass, shown) => ScrollPainter.Draw(pass, shown, bounds, start, length, state, down))
                    && PainterRuns.Repeats((pass, shown) => ScrollPainter.Draw(pass, shown, bounds, span, state, default));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a list's rows and scroll follow the plain rules, and that the list, the progress bar and the busy dots draw the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ListProgressAndBusy_AnyInput_FollowTheRowRulesAndRepeat()
    {
        var checkedCases = 0;
        var rows = PainterRuns.Words.Array[0, MostRows];
        var places = Gen.Double[-Farthest, Farthest];
        Gen.Select(PainterRuns.Boxes, rows, Gen.Int[-1, MostRows], Gen.Double[0, Farthest], places, Gen.Double[-1, PastAll], PainterRuns.States).Sample(
            (bounds, items, picked, scroll, y, fraction, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var area = ListPainter.RowArea(look, bounds);
                var most = ListPainter.MostScroll(look, bounds, items.Length);
                var row = ListPainter.RowAt(look, bounds, scroll, y);
                var content = new ListContent(items, picked, picked, Math.Min(scroll, most));
                return most >= 0 && row == (int)Math.Floor((y - area.Y + scroll) / look.Metrics.RowHeight)
                    && ListPainter.Measure(look, items.Length).Height > ListPainter.Measure(look, 0).Height - 1 && ListPainter.ButtonWidthsAcross > 0
                    && ProgressPainter.Measure(look).Width > 0 && BusyPainter.Measure(look).Width > 0 && BusyPainter.LeastDot > 0
                    && PainterRuns.Repeats((pass, shown) => ListPainter.Draw(pass, shown, bounds, content, state, default))
                    && PainterRuns.Repeats((pass, shown) => ProgressPainter.Draw(pass, shown, bounds, fraction, state))
                    && PainterRuns.Repeats((pass, shown) => ProgressPainter.DrawRunning(pass, shown, bounds, scroll, state))
                    && PainterRuns.Repeats((pass, shown) => BusyPainter.Draw(pass, shown, bounds, scroll));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether a thumb lies along its track, within a pixel of rounding.</summary>
    /// <param name="thumb">The thumb.</param>
    /// <param name="track">The track.</param>
    /// <returns>Whether it does.</returns>
    private static bool Within(in LayoutRect thumb, in LayoutRect track) =>
        thumb.X >= track.X - 1 && thumb.Y >= track.Y - 1 && thumb.Right <= track.Right + 1 && thumb.Bottom <= track.Bottom + 1;
}
