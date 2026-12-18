// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Chooses runs of days, and marks and blocks days, on calendars and pickers through any steps, and checks them against a plain model.</summary>
public sealed class CalendarRangeFuzzTests
{
    /// <summary>The days either side of the month's start the generated days reach, so runs, blocks and the month's ends meet.</summary>
    private const int DayReach = 40;

    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 24;

    /// <summary>The most days in a list.</summary>
    private const int MostListed = 6;

    /// <summary>The cells in a calendar.</summary>
    private const int Cells = 42;

    /// <summary>The furthest from the origin a generated calendar sits.</summary>
    private const double MostOffset = 50;

    /// <summary>How far apart two edges that must be one can be, which is far less than a pixel: the edges are whole numbers.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The narrowest generated calendar.</summary>
    private const double LeastWidth = 260;

    /// <summary>The widest generated calendar.</summary>
    private const double MostWidth = 800;

    /// <summary>The width of the window a generated calendar is drawn in.</summary>
    private const int DriverWidth = 900;

    /// <summary>The height of the window a generated calendar is drawn in.</summary>
    private const int DriverHeight = 900;

    /// <summary>The day, from the month's start, the key and click fuzzer blocks.</summary>
    private const int BlockedOffset = 2;

    /// <summary>The day the generated days count from.</summary>
    private static readonly DateOnly Base = new(2026, 3, 1);

    /// <summary>The keys pressed on a calendar, with those that move it first.</summary>
    private static readonly Key[] Keys = [Key.Left, Key.Right, Key.Up, Key.Down, Key.PageUp, Key.PageDown, Key.Home, Key.End, Key.Enter, Key.Space, Key.A];

    /// <summary>The ways a step acts on a calendar.</summary>
    private enum StepKind
    {
        /// <summary>Chooses a day.</summary>
        Choose = 0,

        /// <summary>Extends a run to a day.</summary>
        Extend = 1,

        /// <summary>Moves the keyboard to a day.</summary>
        Move = 2,

        /// <summary>Replaces the blocked days.</summary>
        Block = 3,

        /// <summary>Turns range off or on.</summary>
        Toggle = 4,
    }

    /// <summary>The ways a choice acts on a picker.</summary>
    private enum ChoiceKind
    {
        /// <summary>Chooses a run of days.</summary>
        Range = 0,

        /// <summary>Chooses one day.</summary>
        Single = 1,

        /// <summary>Turns range off or on.</summary>
        Toggle = 2,

        /// <summary>Replaces the blocked days.</summary>
        Block = 3,
    }

    /// <summary>Gets any day near the month, as an offset from <see cref="Base"/>.</summary>
    private static Gen<int> Offsets { get; } = Gen.Int[-DayReach, DayReach];

    /// <summary>Gets any steps, weighted so choosing and extending come most.</summary>
    private static Gen<Step[]> Steps { get; } = Gen.Select(
        Gen.Frequency(
            (FuzzCounts.Common, Gen.Const(StepKind.Choose)),
            (FuzzCounts.Common, Gen.Const(StepKind.Extend)),
            (FuzzCounts.Common >> 1, Gen.Const(StepKind.Move)),
            (FuzzCounts.Rare, Gen.Const(StepKind.Block)),
            (FuzzCounts.Rare, Gen.Const(StepKind.Toggle))),
        Offsets,
        Offsets.Array[0, MostListed],
        static (kind, day, listed) => new Step(kind, day, listed)).Array[1, MostSteps];

    /// <summary>Verifies that a span between any two days reads earlier day first and holds both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTwoDays_MakeAnOrderedSpanHoldingBoth()
    {
        var checkedCases = 0;
        Gen.Select(PropertyValues.Dates, PropertyValues.Dates).Sample(
            (one, other) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var span = DateSpan.Between(one, other);
                return span.Start <= span.End && span.Contains(one) && span.Contains(other) && span == DateSpan.Between(other, one);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any lists of marked and blocked days answer as sets do, and a new list forgets the old.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLists_AnswerAsSetsDo()
    {
        var checkedCases = 0;
        Gen.Select(Offsets.Array[0, MostListed], Offsets.Array[0, MostListed], Offsets.Array[0, MostListed], Offsets).Sample(
            (marked, blocked, replacement, probe) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var calendar = new CalendarView(CultureInfo.InvariantCulture);
                var day = Day(probe);
                calendar.MarkedDates = [.. marked.Select(Day)];
                calendar.BlockedDates = [.. blocked.Select(Day)];
                var before = calendar.IsMarked(day) == marked.Contains(probe) && calendar.IsBlocked(day) == blocked.Contains(probe);
                calendar.MarkedDates = [.. replacement.Select(Day)];
                return before && calendar.IsMarked(day) == replacement.Contains(probe) && calendar.IsBlocked(day) == blocked.Contains(probe);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any steps leave a calendar's chosen run, waiting state and keyboard day as a plain model of the rules says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepACalendarsRunAsTheModelSays()
    {
        var checkedCases = 0;
        Steps.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true };
                var model = new RunModel(calendar.Current);
                foreach (var step in steps)
                {
                    Apply(calendar, model, step);
                    if (!model.Matches(calendar) || (calendar.Range is { } span && span.Start > span.End))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any keys and clicks on a range calendar never leave a run out of order or a run waiting with no start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeysAndClicks_KeepARunOrderedAndStarted()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Keys.Length - 1], Gen.Bool, Gen.Int[-1, Cells], Gen.Bool, static (key, shift, cell, click) => new Input(key, shift, cell, click))
            .Array[1, MostSteps].Sample(
                inputs =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true, BlockedDates = [Day(BlockedOffset)], MarkedDates = [Base] };
                    calendar.MoveTo(Base);
                    var column = new Column();
                    column.Add(calendar);
                    using var driver = new ElementDriver(column);
                    foreach (var input in inputs)
                    {
                        Send(driver, calendar, input);
                        if ((calendar.Range is { } span && span.Start > span.End) || (calendar.IsPending && calendar.SelectedDate is null))
                        {
                            return false;
                        }
                    }

                    return true;
                },
                iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any choices on a date picker keep its calendar and text in step with its dates, and never take a blocked end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_KeepAPickerAndItsCalendarInStep()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ChoiceKind>(), Offsets, Offsets, Offsets.Array[0, MostListed], static (kind, one, other, blocked) => new Choice(kind, one, other, blocked))
            .Array[1, MostSteps].Sample(
                choices =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var picker = new DatePicker(CultureInfo.InvariantCulture);
                    foreach (var choice in choices)
                    {
                        var before = HeldBy(picker);
                        Apply(picker, choice);
                        var chose = choice.Kind is ChoiceKind.Range or ChoiceKind.Single && before != HeldBy(picker);
                        if ((chose && TookABlockedDay(picker)) || !InStep(picker))
                        {
                            return false;
                        }
                    }

                    return true;
                },
                iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that at any size and place the cells tile the grid: each cell's far edge is the next cell's near edge, across and down.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCalendarBounds_TileTheirCellsWithNoGap()
    {
        var checkedCases = 0;
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        Gen.Select(Gen.Double[0, MostOffset], Gen.Double[0, MostOffset], Gen.Double[LeastWidth, MostWidth]).Sample(
            (x, y, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bounds = new Core.Layout.LayoutRect(x, y, width, width);
                for (var row = 0; row < CalendarPainter.Weeks; row++)
                {
                    for (var column = 0; column < CalendarView.DaysInWeek; column++)
                    {
                        var cell = (row * CalendarView.DaysInWeek) + column;
                        var box = CalendarPainter.CellBounds(look, bounds, cell);
                        var right = column < CalendarView.DaysInWeek - 1 ? CalendarPainter.CellBounds(look, bounds, cell + 1).X : box.X + box.Width;
                        var below = row < CalendarPainter.Weeks - 1 ? CalendarPainter.CellBounds(look, bounds, cell + CalendarView.DaysInWeek).Y : box.Y + box.Height;
                        if (Math.Abs(right - (box.X + box.Width)) > Tolerance || Math.Abs(below - (box.Y + box.Height)) > Tolerance || box.Width < 0 || box.Height < 0)
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a run across whole weeks draws as one unbroken band at any calendar width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCalendarWidth_DrawsAWholeWeekBandWithNoSeam()
    {
        var checkedCases = 0;
        Gen.Double[LeastWidth, MostWidth].Sample(
            width =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true, Width = width };
                calendar.MoveTo(Base);
                var column = new Column();
                column.Add(calendar);
                using var driver = new ElementDriver(column, DriverWidth, DriverHeight);
                driver.Paint();
                var background = CalendarSeams.BandRow(driver, calendar, 1)[0];
                calendar.SelectedDate = calendar.GridStart;
                calendar.RangeEnd = calendar.GridStart.AddDays(Cells - 1);
                driver.Paint();
                for (var row = 1; row < CalendarPainter.Weeks - 1; row++)
                {
                    if (!CalendarSeams.IsSolidBand(CalendarSeams.BandRow(driver, calendar, row), background))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Gets a day from an offset.</summary>
    /// <param name="offset">The days from <see cref="Base"/>.</param>
    /// <returns>The day.</returns>
    private static DateOnly Day(int offset) => Base.AddDays(offset);

    /// <summary>Gets the two dates a picker holds as a span, an empty date being the first day there is.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns>The dates.</returns>
    private static DateSpan HeldBy(DatePicker picker) => new(picker.Date ?? DateOnly.MinValue, picker.EndDate ?? DateOnly.MinValue);

    /// <summary>Gets whether a picker holds a blocked day as its start, or as its end when it is a range.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TookABlockedDay(DatePicker picker) =>
        (picker.Date is { } start && picker.Picker.IsBlocked(start)) || (picker.IsRange && picker.EndDate is { } end && picker.Picker.IsBlocked(end));

    /// <summary>Gets whether a picker's calendar and text agree with its dates.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool InStep(DatePicker picker) =>
        picker.Picker.IsRange == picker.IsRange
        && picker.Picker.SelectedDate == picker.Date
        && picker.Picker.RangeEnd == (picker.IsRange ? picker.EndDate : null)
        && picker.Shown.Contains(DatePicker.RangeSeparator, StringComparison.Ordinal) == (picker.IsRange && picker.Date is not null && picker.EndDate is not null);

    /// <summary>Presses a key or clicks a cell.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="input">The input.</param>
    private static void Send(ElementDriver driver, CalendarView calendar, Input input)
    {
        if (!input.Click)
        {
            _ = ElementDates.Key(driver.Host, calendar, Keys[input.Key], input.Shift ? KeyModifiers.Shift : KeyModifiers.None);
            return;
        }

        var box = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, Math.Max(0, input.Cell));
        ElementDates.Click(driver.Host, calendar, box.X + 1, box.Y + 1);
    }

    /// <summary>Does a step to a calendar and to the model that follows it.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The step.</param>
    private static void Apply(CalendarView calendar, RunModel model, Step step)
    {
        var day = Day(step.Day);
        switch (step.Kind)
        {
            case StepKind.Choose:
            {
                calendar.Choose(day);
                model.Choose(day);
                break;
            }

            case StepKind.Extend:
            {
                calendar.Extend(day);
                model.Extend(day);
                break;
            }

            case StepKind.Move:
            {
                calendar.MoveTo(day);
                model.Move(day);
                break;
            }

            case StepKind.Block:
            {
                calendar.BlockedDates = [.. step.Listed.Select(Day)];
                model.Block([.. step.Listed.Select(Day)]);
                break;
            }

            default:
            {
                calendar.IsRange = !calendar.IsRange;
                model.Toggle();
                break;
            }
        }
    }

    /// <summary>Does a choice to a picker.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="choice">The choice.</param>
    private static void Apply(DatePicker picker, Choice choice)
    {
        switch (choice.Kind)
        {
            case ChoiceKind.Range:
            {
                picker.ChooseRange(DateSpan.Between(Day(choice.First), Day(choice.Second)));
                break;
            }

            case ChoiceKind.Single:
            {
                picker.Choose(Day(choice.First));
                break;
            }

            case ChoiceKind.Toggle:
            {
                picker.IsRange = !picker.IsRange;
                break;
            }

            default:
            {
                picker.BlockedDates = [.. choice.Blocked.Select(Day)];
                break;
            }
        }
    }

    /// <summary>The rules of choosing a run, written plainly.</summary>
    private sealed class RunModel
    {
        /// <summary>The blocked days.</summary>
        private HashSet<DateOnly> _blocked = [];

        /// <summary>Whether the calendar is a range.</summary>
        private bool _isRange = true;

        /// <summary>The first day chosen.</summary>
        private DateOnly? _start;

        /// <summary>The last day.</summary>
        private DateOnly? _end;

        /// <summary>Whether a run waits for its end.</summary>
        private bool _pending;

        /// <summary>The keyboard's day.</summary>
        private DateOnly _current;

        /// <summary>Initializes a new instance of the <see cref="RunModel"/> class.</summary>
        /// <param name="current">The day the keyboard starts on.</param>
        internal RunModel(DateOnly current) => _current = current;

        /// <summary>Chooses a day.</summary>
        /// <param name="day">The day.</param>
        internal void Choose(DateOnly day)
        {
            if (_blocked.Contains(day))
            {
                return;
            }

            _current = day;
            if (_isRange && _pending && _start is { } start)
            {
                _start = start < day ? start : day;
                _end = start < day ? day : start;
                _pending = false;
                return;
            }

            _start = day;
            _end = _isRange ? null : _end;
            _pending = _isRange;
        }

        /// <summary>Moves the keyboard.</summary>
        /// <param name="day">The day.</param>
        internal void Move(DateOnly day)
        {
            _current = day;
            _end = _pending ? null : _end;
        }

        /// <summary>Moves the keyboard and previews a run.</summary>
        /// <param name="day">The day.</param>
        internal void Extend(DateOnly day)
        {
            var anchor = _start ?? _current;
            Move(day);
            if (!_isRange || _blocked.Contains(anchor))
            {
                return;
            }

            _start = anchor;
            _end = day;
            _pending = true;
        }

        /// <summary>Replaces the blocked days.</summary>
        /// <param name="days">The days.</param>
        internal void Block(HashSet<DateOnly> days) => _blocked = days;

        /// <summary>Turns range off or on; off clears the end and what waits.</summary>
        internal void Toggle()
        {
            _isRange = !_isRange;
            _end = _isRange ? _end : null;
            _pending = _isRange && _pending;
        }

        /// <summary>Gets whether a calendar holds what the model does.</summary>
        /// <param name="calendar">The calendar.</param>
        /// <returns><see langword="true"/> when it does.</returns>
        internal bool Matches(CalendarView calendar) =>
            calendar.SelectedDate == _start && calendar.RangeEnd == _end && calendar.IsPending == _pending && calendar.Current == _current;
    }

    /// <summary>One key press or click on a calendar.</summary>
    /// <param name="Key">The place of the key in the keys pressed.</param>
    /// <param name="Shift">Whether Shift is held.</param>
    /// <param name="Cell">The cell clicked.</param>
    /// <param name="Click">Whether the step clicks rather than presses a key.</param>
    private sealed record Input(int Key, bool Shift, int Cell, bool Click);

    /// <summary>One choice made on a picker.</summary>
    /// <param name="Kind">What the choice does.</param>
    /// <param name="First">One end, as an offset from <see cref="Base"/>.</param>
    /// <param name="Second">The other end, as an offset.</param>
    /// <param name="Blocked">The days a block choice lists, as offsets.</param>
    private sealed record Choice(ChoiceKind Kind, int First, int Second, int[] Blocked);

    /// <summary>One step of a sequence.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Day">The day it acts on, as an offset from <see cref="Base"/>.</param>
    /// <param name="Listed">The days a block step lists, as offsets.</param>
    private sealed record Step(StepKind Kind, int Day, int[] Listed);
}
