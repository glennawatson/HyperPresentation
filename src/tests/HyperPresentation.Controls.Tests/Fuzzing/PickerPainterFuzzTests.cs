// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the calendar, carousel, choice and swatch painters: their boxes, their hit tests and their drawing.</summary>
public sealed class PickerPainterFuzzTests
{
    /// <summary>The cells of a month grid.</summary>
    private const int Cells = 42;

    /// <summary>The days of the longest month.</summary>
    private const int LongestMonth = 31;

    /// <summary>The most swatches a row is drawn with.</summary>
    private const int MostColumns = 8;

    /// <summary>Every day mark set at once.</summary>
    private const int EveryMark = (1 << 10) - 1;

    /// <summary>The most a count is drawn.</summary>
    private const int MostCount = 40;

    /// <summary>The part a point left of a strip names.</summary>
    private const int PreviousPart = -1;

    /// <summary>The part a point right of a strip names.</summary>
    private const int NextPart = -2;

    /// <summary>The half of a box.</summary>
    private const double Half = 0.5;

    /// <summary>The farthest a point is drawn.</summary>
    private const double Farthest = 600;

    /// <summary>Verifies that the middle of every cell of a month hits that cell, that points outside the grid hit none, and that the arrows are squares inside the calendar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CalendarPainter_AnyPlaceAndPoint_HitsTheCellItDraws()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[0, Farthest], Gen.Double[0, Farthest], Gen.Double[-Farthest, Farthest], Gen.Double[-Farthest, Farthest]).Sample(
            (left, top, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var size = CalendarPainter.Measure(look);
                var bounds = new LayoutRect(Math.Round(left), Math.Round(top), size.Width, size.Height);
                for (var cell = 0; cell < Cells; cell++)
                {
                    var box = CalendarPainter.CellBounds(look, bounds, cell);
                    if (CalendarPainter.CellAt(look, bounds, box.X + (box.Width * Half), box.Y + (box.Height * Half)) != cell)
                    {
                        return false;
                    }
                }

                var hit = CalendarPainter.CellAt(look, bounds, x, y);
                var previous = CalendarPainter.PreviousBounds(look, bounds);
                var next = CalendarPainter.NextBounds(look, bounds);
                return hit is >= -1 and < Cells && (bounds.Contains(x, y) || hit == -1)
                    && PainterRuns.Same(previous.Width, previous.Height) && PainterRuns.Same(next.Width, next.Height) && previous.X >= bounds.X && next.Right <= bounds.Right;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a month's heading and days draw the same twice for any marks, and that a day outside a month is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CalendarPainter_AnyMarksAndState_DrawsTheSameTwiceAndRefusesBadDays()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words, Gen.Int[-MostCount, MostCount], Gen.Int[0, EveryMark], PainterRuns.States).Sample(
            (bounds, title, day, marks, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var drawn = PainterRuns.Repeats((pass, look) => CalendarPainter.DrawHeading(pass, look, bounds, title, ["M", "T"], state));
                var valid = day is >= 1 and <= LongestMonth;
                try
                {
                    return PainterRuns.Repeats((pass, look) => CalendarPainter.DrawDay(pass, look, bounds, day, (DayMarks)marks)) && drawn && valid;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !valid;
                }
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a carousel strip sits at the bottom of its room, that each point names an arrow, a dot of the strip or nothing, and that it draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CarouselPainter_AnyCountAndPoint_NamesAPartOfTheStrip()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.Int[0, MostCount], Gen.Int[-MostCount, MostCount], Gen.Double[-Farthest, Farthest], Gen.Bool, PainterRuns.States).Sample(
            (room, count, index, x, loops, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // The kept texts belong to one control on one thread, and cases run on several.
                var texts = new NumberTexts(MostCount);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var strip = CarouselPainter.StripBounds(look, room);
                var part = CarouselPainter.PartAt(look, strip, count, x);
                var content = new CarouselContent(count, index, index, loops, texts);
                var grows = count >= CarouselPainter.MostDots || CarouselPainter.StripWidth(look, count) <= CarouselPainter.StripWidth(look, count + 1);
                var named = part is PreviousPart or NextPart || part == CarouselPainter.None || (part >= 0 && part < count);
                return PainterRuns.Same(strip.Height, Math.Min(CarouselPainter.StripHeight(look), room.Height)) && PainterRuns.Same(strip.Bottom, room.Bottom)
                    && grows && named && PainterRuns.Repeats((pass, shown) => CarouselPainter.Draw(pass, shown, strip, content, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a rating's stars, a spinner and a pager measure finite sizes, hit only what they show, and draw the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChoicePainter_AnyCountsAndPoint_HitsOnlyWhatItShows()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.Int[-2, MostCount], Gen.Int[0, MostCount], Gen.Double[-Farthest, Farthest], PainterRuns.Words, PainterRuns.States).Sample(
            (bounds, stars, count, x, item, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var texts = new NumberTexts(MostCount);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var rating = ChoicePainter.MeasureRating(look, stars);
                var star = ChoicePainter.StarAt(look, bounds, stars, x);
                var slot = ChoicePainter.SlotAt(look, bounds, count, stars, x);
                var pager = ChoicePainter.MeasurePager(look, count);
                var spinner = ChoicePainter.MeasureSpinner(look, stars);
                var content = new PagerContent(count, stars, count, texts);
                return rating.Width >= 0 && double.IsFinite(rating.Width) && ChoicePainter.StarSide(look) > 0
                    && star >= 0 && (x >= bounds.X || star == 0) && slot >= -1 && slot < Math.Max(0, stars)
                    && ChoicePainter.SlotWidth(look, count) >= look.Metrics.ControlHeight && pager.Width >= 0 && spinner.Width >= 0
                    && PainterRuns.Repeats((pass, shown) => ChoicePainter.Rating(pass, shown, bounds, count, stars, count, state))
                    && PainterRuns.Repeats((pass, shown) => ChoicePainter.Spinner(pass, shown, bounds, item, state))
                    && PainterRuns.Repeats((pass, shown) => ChoicePainter.Pager(pass, shown, bounds, content, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the middle of every swatch hits it, that points outside the set hit none, and that swatches draw the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SwatchPainter_AnySetAndPoint_HitsTheSwatchItDraws()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostCount], Gen.Int[-1, MostColumns], Gen.Double[-Farthest, Farthest], Gen.Double[-Farthest, Farthest], Gen.UInt, PainterRuns.States).Sample(
            (count, columns, x, y, color, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var size = SwatchPainter.Measure(look, count, columns);
                var bounds = new LayoutRect(0, 0, size.Width, size.Height);
                for (var index = 0; index < count; index++)
                {
                    var box = SwatchPainter.Bounds(look, bounds, index, columns);
                    if (SwatchPainter.At(look, bounds, count, columns, box.X + (box.Width * Half), box.Y + (box.Height * Half)) != index)
                    {
                        return false;
                    }
                }

                var hit = SwatchPainter.At(look, bounds, count, columns, x, y);
                var cell = SwatchPainter.Bounds(look, bounds, 0, columns);
                return hit >= -1 && hit < Math.Max(1, count)
                    && PainterRuns.Repeats((pass, shown) => SwatchPainter.Draw(pass, shown, cell, color, state))
                    && PainterRuns.Repeats((pass, shown) => SwatchPainter.DrawCustom(pass, shown, cell, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
