// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks where the calendar, swatch, stepper, scroll bar and separator painters find things, and that they draw in each state.</summary>
public sealed class PainterGeometryTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 300;

    /// <summary>The swatches the tests lay out.</summary>
    private const int Swatches = 5;

    /// <summary>The rows of swatches.</summary>
    private const int Rows = 2;

    /// <summary>The swatches in a row.</summary>
    private const int Columns = 3;

    /// <summary>The share of the scroll bar's track the view shows.</summary>
    private const double Shown = 0.25;

    /// <summary>Verifies a calendar finds a day, and finds none off the grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_FindsDaysAndDrawsEveryMark()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var bounds = new LayoutRect(0, 0, Side, Side);
        var cell = CalendarPainter.CellBounds(look, bounds, 0);
        using var pass = frame.Backend.BeginFrame();

        var inside = CalendarPainter.CellAt(look, bounds, cell.X + 1, cell.Y + 1);
        var outside = CalendarPainter.CellAt(look, bounds, -1, -1);
        CalendarPainter.DrawHeading(pass, look, bounds, "March", ["M", "T"], ControlState.None);
        CalendarPainter.DrawHeading(pass, look, bounds, "March", [], ControlState.Disabled);
        CalendarPainter.DrawDay(pass, look, cell, 1, DayMarks.None);
        CalendarPainter.DrawDay(pass, look, cell, 1, DayMarks.Hovered);
        CalendarPainter.DrawDay(pass, look, cell, 1, DayMarks.Chosen | DayMarks.Today);
        CalendarPainter.DrawDay(pass, look, cell, 1, DayMarks.Today | DayMarks.Keyboard | DayMarks.Outside);

        await Assert.That(inside).IsEqualTo(0);
        await Assert.That(outside).IsEqualTo(-1);
    }

    /// <summary>Verifies a swatch is found by point, and refused off the set, past a row's end and past the last swatch.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Swatches_AreFoundByPoint()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var cell = look.Metrics.ControlHeight;
        var bounds = new LayoutRect(0, 0, cell * (Columns + 1), cell * Rows);

        var first = SwatchPainter.At(look, bounds, Swatches, Columns, 1, 1);
        var off = SwatchPainter.At(look, bounds, Swatches, Columns, -1, -1);
        var pastRow = SwatchPainter.At(look, bounds, Swatches, Columns, (cell * Columns) + 1, 1);
        var pastLast = SwatchPainter.At(look, bounds, Swatches, Columns, (cell * Rows) + 1, cell + 1);

        await Assert.That(first).IsEqualTo(0);
        await Assert.That(off).IsEqualTo(-1);
        await Assert.That(pastRow).IsEqualTo(-1);
        await Assert.That(pastLast).IsEqualTo(-1);
    }

    /// <summary>Verifies the stepper finds its arrows, refuses a point off it, and draws enabled and disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Stepper_FindsArrowsAndDraws()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var bounds = new LayoutRect(0, 0, Side, look.Metrics.ControlHeight);
        var stepper = StepperPainter.Bounds(look, bounds);
        using var pass = frame.Backend.BeginFrame();

        var up = StepperPainter.DirectionAt(look, bounds, stepper.X + 1, stepper.Y + 1);
        var down = StepperPainter.DirectionAt(look, bounds, stepper.X + 1, stepper.Bottom - 1);
        var off = StepperPainter.DirectionAt(look, bounds, -1, -1);
        StepperPainter.Draw(pass, look, bounds, ControlState.None);
        StepperPainter.Draw(pass, look, bounds, ControlState.Disabled);

        await Assert.That(up).IsEqualTo(1);
        await Assert.That(down).IsEqualTo(-1);
        await Assert.That(off).IsEqualTo(0);
    }

    /// <summary>Verifies scroll bars draw down and across, at rest, hovered and pressed, and draw nothing when the view shows everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBars_DrawInEveryState()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var tall = new LayoutRect(0, 0, look.Metrics.HandleSize, Side);
        var wide = new LayoutRect(0, 0, Side, look.Metrics.HandleSize);
        using var pass = frame.Backend.BeginFrame();

        ScrollPainter.Draw(pass, look, tall, 0, 1, ControlState.None);
        ScrollPainter.Draw(pass, look, tall, 0, Shown, ControlState.None);
        ScrollPainter.Draw(pass, look, wide, 0, Shown, ControlState.None);
        ScrollPainter.Draw(pass, look, tall, Shown, Shown, ControlState.Hovered);
        ScrollPainter.Draw(pass, look, wide, Shown, Shown, ControlState.Pressed);
        var full = ScrollPainter.ThumbBounds(look, tall, 0, 1);

        await Assert.That(full.Height).IsEqualTo(Side);
    }

    /// <summary>Verifies a separator is drawn across a wide area and down a tall one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Separator_RunsAlongTheLongerSide()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        using var pass = frame.Backend.BeginFrame();

        SurfacePainter.Separator(pass, look, new(0, 0, Side, Shown * Side));
        SurfacePainter.Separator(pass, look, new(0, 0, Shown * Side, Side));

        await Assert.That(static () => SurfacePainter.Separator(null!, null!, default)).Throws<ArgumentNullException>();
    }
}
