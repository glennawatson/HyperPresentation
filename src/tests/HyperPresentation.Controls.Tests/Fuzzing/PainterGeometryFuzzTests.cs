// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives the painters' hit tests and layout helpers generated bounds, points and sizes, and checks them against plain arithmetic.</summary>
public sealed class PainterGeometryFuzzTests
{
    /// <summary>The most segments or rows generated.</summary>
    private const int MostCount = 24;

    /// <summary>The widest a segment is, in whole pixels.</summary>
    private const int MostSegmentWidth = 90;

    /// <summary>The farthest past either end of a control a point is placed, in pixels.</summary>
    private const int Reach = 40;

    /// <summary>The most a list is scrolled, in pixels.</summary>
    private const int MostScroll = 600;

    /// <summary>The number of sides a span has: the line, padding or room is taken off both.</summary>
    private const int SidesOfASpan = 2;

    /// <summary>The number the middle of a span is found by dividing by.</summary>
    private const double MiddleDivisor = 2;

    /// <summary>How far a centred part may be off the middle, as pixel rounding allows.</summary>
    private const double CentreTolerance = 0.5;

    /// <summary>Gets a point's place across a control, as whole pixels past its start.</summary>
    private static Gen<int> Across => Gen.Int[-Reach, (MostCount * MostSegmentWidth) + Reach];

    /// <summary>Gets a point's place in pixels, a long way either side of a control.</summary>
    private static Gen<double> Point => Gen.Double[-Reach, Reach * MostSegmentWidth];

    /// <summary>Verifies the segment under a point against whole-pixel arithmetic: none outside the bounds or with no segments, otherwise the one the point is in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPoint_IsOnTheSegmentItIsIn()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-Reach, Reach], Gen.Int[1, MostSegmentWidth], Gen.Int[-1, MostCount], Across).Sample(
            (start, segmentWidth, count, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bounds = new LayoutRect(start, 0, segmentWidth * Math.Max(count, 0), 1);
                var expected = count <= 0 || offset < 0 || offset >= bounds.Width ? -1 : offset / segmentWidth;
                return SegmentPainter.SegmentAt(bounds, count, start + offset) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the segment under a point is always none or a real segment, for any bounds, count and point.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPointAndBounds_GiveNoneOrARealSegment()
    {
        var checkedCases = 0;
        Gen.Select(PainterInputs.Bounds, FuzzValues.Int, Point).Sample(
            (bounds, count, x) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var at = SegmentPainter.SegmentAt(bounds, count, x);
                return at >= -1 && (count <= 0 ? at == -1 : at < count);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the stepper sits at the right end of its bounds and a point in its upper half steps up, in its lower half steps down, and anywhere else steps nowhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPoint_StepsOnlyInsideTheStepper()
    {
        var checkedCases = 0;
        Gen.Select(PainterInputs.Metrics, PainterInputs.Bounds, Point, Point).Sample(
            (metrics, bounds, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var stepper = StepperPainter.Bounds(look, bounds);
                var inside = x >= stepper.X && x < bounds.Right && y >= bounds.Y && y < bounds.Bottom;
                var upper = y < bounds.Y + (bounds.Height / MiddleDivisor);
                var expected = 0;
                if (inside)
                {
                    expected = upper ? 1 : -1;
                }

                return PainterInputs.Near(stepper.Right, bounds.Right)
                    && PainterInputs.Near(stepper.Width, StepperPainter.Width(look))
                    && PainterInputs.Near(stepper.Y, bounds.Y)
                    && PainterInputs.Near(stepper.Height, bounds.Height)
                    && StepperPainter.DirectionAt(look, bounds, x, y) == expected;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the list's row under a point is the row whose middle is that point, for any scroll and bounds, and the row area and scroll limit follow from the bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRow_IsFoundByItsMiddle()
    {
        var checkedCases = 0;
        Gen.Select(PainterInputs.Metrics, PainterInputs.Bounds, Gen.Int[0, MostScroll], Gen.Int[0, MostCount], Gen.Int[0, MostCount]).Sample(
            (metrics, bounds, scroll, row, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var area = ListPainter.RowArea(look, bounds);
                var middle = area.Y - scroll + (row * metrics.RowHeight) + (metrics.RowHeight / MiddleDivisor);
                var most = Math.Max(0, (count * metrics.RowHeight) - area.Height);
                var edges = SidesOfASpan * metrics.Line;
                return PainterInputs.Near(area.X, bounds.X + metrics.Line)
                    && PainterInputs.Near(area.Y, bounds.Y + metrics.Line)
                    && PainterInputs.Near(area.Width, bounds.Width - edges)
                    && PainterInputs.Near(area.Height, bounds.Height - edges)
                    && ListPainter.RowAt(look, bounds, scroll, middle) == row
                    && PainterInputs.Near(ListPainter.MostScroll(look, bounds, count), most)
                    && most >= 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies the parts of a control found from its bounds sit where the control's sizes put them: marks at the start and centred up
    /// and down, arrows and close buttons at the end.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBounds_PlaceTheControlsPartsWhereTheSizesSayTheyGo()
    {
        var checkedCases = 0;
        Gen.Select(PainterInputs.Metrics, PainterInputs.Bounds).Sample(
            (metrics, bounds) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                return MarkIsPlaced(look, bounds) && EndPartsArePlaced(look, bounds);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the room kept at the end of a text field only ever narrows its text area, by exactly that room until the area is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyEndRoom_NarrowsTheTextArea()
    {
        var checkedCases = 0;
        Gen.Select(PainterInputs.Metrics, PainterInputs.Bounds, Gen.Int[0, MostScroll]).Sample(
            (metrics, bounds, room) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = PainterInputs.Look(scope.Shapes, metrics, SoftPalettes.Light, false);
                var open = TextFieldPainter.TextArea(look, bounds);
                var narrowed = TextFieldPainter.TextArea(look, bounds, room);
                var expectedWidth = Math.Max(0, bounds.Width - (SidesOfASpan * metrics.Padding) - room);
                return PainterInputs.Near(narrowed.Width, expectedWidth)
                    && PainterInputs.Near(narrowed.X, open.X)
                    && PainterInputs.Near(narrowed.Y, open.Y)
                    && PainterInputs.Near(narrowed.Height, open.Height)
                    && TextFieldPainter.TextArea(look, bounds, 0) == open;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies an information bar's tone gives the palette colour of its kind, and any other number gives the accent colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTone_GivesTheColourOfItsKindOrTheAccent()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, Gen.Bool).Sample(
            (tone, dark) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var palette = dark ? SoftPalettes.Dark : SoftPalettes.Light;
                var look = PainterInputs.Look(scope.Shapes, ControlMetrics.Default, palette, false);
                var expected = tone switch
                {
                    (int)InfoKind.Success => palette.Window.PositiveForeground,
                    (int)InfoKind.Warning => palette.Window.NeutralForeground,
                    (int)InfoKind.Error => palette.Window.NegativeForeground,
                    _ => palette.Accent,
                };
                return InfoBarPainter.ToneOf(look, tone) == expected;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Checks the marks of check boxes, radio buttons and switches: at the bounds' start, as large as the sizes say and centred up and down.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control's bounds.</param>
    /// <returns><see langword="true"/> when the marks are where they belong.</returns>
    private static bool MarkIsPlaced(ControlLook look, in LayoutRect bounds)
    {
        var check = look.Metrics.CheckSize;
        var mark = CheckPainter.MarkBounds(look, bounds);
        var track = SwitchPainter.TrackBounds(look, bounds);
        var off = (mark.Y + (mark.Height / MiddleDivisor)) - (bounds.Y + (bounds.Height / MiddleDivisor));
        return PainterInputs.Near(mark.Width, check)
            && PainterInputs.Near(mark.Height, check)
            && PainterInputs.Near(mark.X, Math.Round(bounds.X))
            && Math.Abs(off) <= CentreTolerance
            && PainterInputs.Near(track.Height, check)
            && PainterInputs.Near(track.Width, SidesOfASpan * track.Height)
            && PainterInputs.Near(track.Y, mark.Y);
    }

    /// <summary>Checks the parts at the end of a control, its header and its text area.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control's bounds.</param>
    /// <returns><see langword="true"/> when the parts are where they belong.</returns>
    private static bool EndPartsArePlaced(ControlLook look, in LayoutRect bounds)
    {
        var metrics = look.Metrics;
        var arrow = MenuButtonPainter.ArrowBounds(look, bounds);
        var close = InfoBarPainter.CloseBounds(look, bounds);
        return PainterInputs.Near(arrow.Right, bounds.Right)
            && PainterInputs.Near(arrow.Width, metrics.IconSize + metrics.Padding)
            && PainterInputs.Near(close.Right, bounds.Right)
            && PainterInputs.Near(close.Width, metrics.ControlHeight)
            && PainterInputs.Near(close.Height, metrics.ControlHeight)
            && HeaderAndTextAreArePlaced(look, bounds);
    }

    /// <summary>Checks an expander's header and a text field's text area.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control's bounds.</param>
    /// <returns><see langword="true"/> when they are where they belong.</returns>
    private static bool HeaderAndTextAreArePlaced(ControlLook look, in LayoutRect bounds)
    {
        var metrics = look.Metrics;
        var header = ExpanderPainter.HeaderBounds(look, bounds);
        var text = TextFieldPainter.TextArea(look, bounds);
        return PainterInputs.Near(header.X, bounds.X)
            && PainterInputs.Near(header.Y, bounds.Y)
            && PainterInputs.Near(header.Width, bounds.Width)
            && PainterInputs.Near(header.Height, Math.Min(bounds.Height, metrics.ControlHeight))
            && PainterInputs.Near(text.X, bounds.X + metrics.Padding)
            && text.Width >= 0
            && text.Width <= bounds.Width;
    }
}
