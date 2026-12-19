// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.WindowInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks calendars and date pickers.</summary>
public sealed class DateElementsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 480;

    /// <summary>The year the tests are set in.</summary>
    private const int Year = 2026;

    /// <summary>The month the tests are set in.</summary>
    private const int March = 3;

    /// <summary>The day the keyboard starts on.</summary>
    private const int Ides = 15;

    /// <summary>A day of the month two weeks and more on.</summary>
    private const int Thirtieth = 30;

    /// <summary>The cell the first click of a run lands on.</summary>
    private const int FirstCell = 10;

    /// <summary>The cell the second click of a run lands on.</summary>
    private const int SecondCell = 12;

    /// <summary>A width for a calendar that leaves cells of a fractional size.</summary>
    private const double StretchedWidth = 331.3;

    /// <summary>A cell no run, mark or block touches.</summary>
    private const int PlainCell = 24;

    /// <summary>How far inside a cell's far edge the edge pixel is read, in pixels.</summary>
    private const int Inset = 2;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The viewport's side for the drawing tests.</summary>
    private const int Side = 400;

    /// <summary>Gets a culture whose week starts on Monday.</summary>
    private static CultureInfo British => CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Gets the day the keyboard starts on.</summary>
    private static DateOnly Start => new(Year, March, Ides);

    /// <summary>Verifies that a calendar's keys move by days, weeks and months and choose with Enter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_KeysMoveAndChoose()
    {
        using var window = new FakeWindow(Width, Height);
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(Start);
        using var ui = Open(window, calendar);
        var chosen = new List<DateOnly>();
        using var watch = calendar.SelectedDateChanged.SubscribeSafe(chosen.Add);
        ui.Host.Focus(calendar);

        Press(window, Key.Right, KeyModifiers.None);
        Press(window, Key.Down, KeyModifiers.None);
        Press(window, Key.PageDown, KeyModifiers.None);
        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(chosen).IsEquivalentTo([Start.AddDays(1 + CalendarView.DaysInWeek).AddMonths(1)]);
        await Assert.That(calendar.Month).IsEqualTo(new(Year, March + 1, 1));
    }

    /// <summary>Verifies that a calendar's week starts on the culture's first day, and its page-turn button and day cells work by pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_PointerTurnsAndChooses()
    {
        using var window = new FakeWindow(Width, Height);
        var calendar = new CalendarView(British);
        calendar.MoveTo(Start);
        using var ui = Open(window, calendar);
        var look = ui.Host.Look;

        Click(window, CalendarPainter.NextBounds(look, calendar.Bounds));
        Draw(window);
        var turned = calendar.Month;
        Click(window, CalendarPainter.CellBounds(look, calendar.Bounds, 0));

        await Assert.That(calendar.Initials[0]).IsEqualTo(British.DateTimeFormat.ShortestDayNames[1]);
        await Assert.That(turned).IsEqualTo(new(Year, March + 1, 1));
        await Assert.That(calendar.SelectedDate).IsEqualTo(new DateOnly(Year, March, Thirtieth));
    }

    /// <summary>Verifies that a date picker opens its calendar under itself, takes the chosen day, closes and gives the keyboard back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_OpensChoosesAndCloses()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Date = Start };
        using var ui = Open(window, picker);
        var chosen = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(chosen.Add);

        Click(window, picker.Bounds);
        Draw(window);
        var opened = ui.Host.Popup;
        var below = picker.Picker.Bounds.Y >= picker.Bounds.Bottom;
        Press(window, Key.Right, KeyModifiers.None);
        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(opened).IsEqualTo(picker.Picker);
        await Assert.That(below).IsTrue();
        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(ui.Host.Focused).IsEqualTo(picker);
        await Assert.That(chosen).IsEquivalentTo([Start.AddDays(1)]);
        await Assert.That(picker.Date).IsEqualTo(Start.AddDays(1));
    }

    /// <summary>Verifies that Escape and a click outside close a picker's calendar and leave its date alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_EscapeAndOutsideClose()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Date = Start };
        using var ui = Open(window, picker);
        ui.Host.Focus(picker);

        Press(window, Key.Down, KeyModifiers.Alt);
        var openedByKey = ui.Host.Popup is not null;
        Press(window, Key.Escape, KeyModifiers.None);
        var closedByEscape = ui.Host.Popup is null;
        Click(window, picker.Bounds);
        Draw(window);
        Click(window, new(Width - 1 - 1, Height - 1 - 1, 1, 1));

        await Assert.That(openedByKey).IsTrue();
        await Assert.That(closedByEscape).IsTrue();
        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(picker.Date).IsEqualTo(Start);
    }

    /// <summary>Draws a calendar beside a date picker with its calendar open, today stopped on a fixed day.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsDates(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        var calendar = new CalendarView(British) { SelectedDate = Start.AddDays(1 + 1) };
        calendar.MoveTo(Start);
        var picker = new DatePicker(British) { Date = Start };
        var row = new Row { Padding = Ides + 1, Spacing = Ides + 1 };
        row.Add(calendar);
        row.Add(picker);
        var root = new Column();
        root.Add(row);
        using var host = await ElementsGallery.DrawAsync(
            frame,
            Theming.SoftPalettes.Light,
            "elements-dates.png",
            root,
            static host =>
            {
                host.Time = new FixedTime(new(Year, March, Ides, 0, 0, 0, TimeSpan.Zero));
                var open = (DatePicker)((Row)((Column)host.Content).Children[0]).Children[1];
                ElementDates.Open(host, open);
            },
            cancellationToken);

        await Assert.That(host.Popup).IsEqualTo(picker.Picker);
        await Assert.That(picker.Picker.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Verifies that two clicks on days choose a run, the second ending it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_RangeClicks_ChooseARun()
    {
        var calendar = RangeCalendar();
        using var driver = Drive(calendar);
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);

        ClickCell(driver, calendar, SecondCell);
        var pending = calendar.IsPending;
        ClickCell(driver, calendar, FirstCell);

        await Assert.That(pending).IsTrue();
        await Assert.That(spans).IsEquivalentTo([new DateSpan(DayAt(calendar, FirstCell), DayAt(calendar, SecondCell))]);
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that Shift with the arrows previews a run from the keyboard's day and Enter ends it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_ShiftArrows_ExtendARunAndEnterEndsIt()
    {
        var calendar = RangeCalendar();
        using var driver = Drive(calendar);
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);
        driver.Host.Focus(calendar);

        var right = driver.Key(Key.Right, KeyModifiers.Shift);
        var down = driver.Key(Key.Down, KeyModifiers.Shift);
        var previewed = calendar.Range;
        var enter = driver.Key(Key.Enter);

        await Assert.That(right && down && enter).IsTrue();
        await Assert.That(previewed).IsEqualTo(new DateSpan(Start, Start.AddDays(1 + CalendarView.DaysInWeek)));
        await Assert.That(spans).IsEquivalentTo([new DateSpan(Start, Start.AddDays(1 + CalendarView.DaysInWeek))]);
    }

    /// <summary>Verifies that Shift with an arrow on a calendar that is not a range only moves the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_ShiftArrows_NotInRange_OnlyMove()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(Start);
        using var driver = Drive(calendar);
        driver.Host.Focus(calendar);

        var used = driver.Key(Key.Right, KeyModifiers.Shift);

        await Assert.That(used).IsTrue();
        await Assert.That(calendar.Current).IsEqualTo(Start.AddDays(1));
        await Assert.That(calendar.Range).IsNull();
    }

    /// <summary>Verifies that a click on a blocked day and Enter on one choose nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_BlockedDay_CannotBeChosen()
    {
        var calendar = RangeCalendar();
        calendar.BlockedDates = [Start];
        using var driver = Drive(calendar);
        driver.Host.Focus(calendar);

        ClickCell(driver, calendar, CellOf(calendar, Start));
        var enter = driver.Key(Key.Enter);

        await Assert.That(enter).IsTrue();
        await Assert.That(calendar.SelectedDate).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that a picker's calendar stays open for the end of a run, then closes and gives the picker the run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_Range_StaysOpenUntilTheEndIsChosen()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        using var ui = Open(window, picker);
        var spans = new List<DateSpan>();
        using var watch = picker.RangeChanged.SubscribeSafe(spans.Add);
        var look = ui.Host.Look;

        Click(window, picker.Bounds);
        Draw(window);
        var calendar = picker.Picker;
        Click(window, CalendarPainter.CellBounds(look, calendar.Bounds, FirstCell));
        var stillOpen = ui.Host.Popup == calendar;
        Click(window, CalendarPainter.CellBounds(look, calendar.Bounds, SecondCell));

        await Assert.That(stillOpen).IsTrue();
        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(picker.Date).IsEqualTo(DayAt(calendar, FirstCell));
        await Assert.That(picker.EndDate).IsEqualTo(DayAt(calendar, SecondCell));
        await Assert.That(spans.Count).IsEqualTo(1);
        await Assert.That(picker.Shown).Contains(" to ");
    }

    /// <summary>Verifies that closing a picker's calendar in the middle of a run leaves the picker unchanged and the calendar shows its date when it opens again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_Range_EscapeMidRunLeavesThePickerAlone()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        using var ui = Open(window, picker);
        var look = ui.Host.Look;

        Click(window, picker.Bounds);
        Draw(window);
        Click(window, CalendarPainter.CellBounds(look, picker.Picker.Bounds, FirstCell));
        Press(window, Key.Escape, KeyModifiers.None);
        Click(window, picker.Bounds);
        Draw(window);

        await Assert.That(picker.Date).IsNull();
        await Assert.That(picker.Picker.SelectedDate).IsNull();
        await Assert.That(picker.Picker.IsPending).IsFalse();
    }

    /// <summary>Verifies that a click on a blocked day in a picker's calendar leaves it open and the picker unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_BlockedDay_KeepsTheCalendarOpen()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture);
        using var ui = Open(window, picker);
        var look = ui.Host.Look;

        Click(window, picker.Bounds);
        Draw(window);
        picker.BlockedDates = [DayAt(picker.Picker, FirstCell)];
        Click(window, CalendarPainter.CellBounds(look, picker.Picker.Bounds, FirstCell));

        await Assert.That(ui.Host.Popup).IsEqualTo(picker.Picker);
        await Assert.That(picker.Date).IsNull();
    }

    /// <summary>Verifies that a range picker is measured wide enough for two dates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_RangePicker_IsWiderThanASingleDatePicker()
    {
        var single = new DatePicker(CultureInfo.InvariantCulture);
        var range = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        var column = new Column();
        column.Add(single);
        column.Add(range);
        using var driver = new ElementDriver(column);

        await Assert.That(ElementDates.Measure(driver.Host.Look, range).Width).IsGreaterThan(ElementDates.Measure(driver.Host.Look, single).Width);
    }

    /// <summary>Verifies that a day inside a run gets a band over the whole cell, and the first and last days only on their inner half.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Range_BandsTheDaysBetweenTheEnds()
    {
        var calendar = RangeCalendar();
        calendar.SelectedDate = DayAt(calendar, FirstCell);
        calendar.RangeEnd = DayAt(calendar, SecondCell);
        using var driver = Drive(calendar);
        driver.Paint();
        var background = Background(driver, calendar);

        await Assert.That(EdgeAt(driver, calendar, FirstCell + 1, left: true)).IsNotEqualTo(background);
        await Assert.That(EdgeAt(driver, calendar, FirstCell + 1, left: false)).IsNotEqualTo(background);
        await Assert.That(EdgeAt(driver, calendar, FirstCell, left: true)).IsEqualTo(background);
        await Assert.That(EdgeAt(driver, calendar, FirstCell, left: false)).IsNotEqualTo(background);
        await Assert.That(EdgeAt(driver, calendar, SecondCell, left: true)).IsNotEqualTo(background);
        await Assert.That(EdgeAt(driver, calendar, SecondCell, left: false)).IsEqualTo(background);
    }

    /// <summary>Verifies that the band across a week of days in a run has no seam at a calendar width that does not divide into whole cells.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_Range_HasNoSeamAtAFractionalCellWidth()
    {
        var calendar = RangeCalendar();
        calendar.Width = StretchedWidth;
        using var driver = Drive(calendar);
        driver.Paint();
        var background = CalendarSeams.BandRow(driver, calendar, 1)[0];
        calendar.SelectedDate = DayAt(calendar, 0);
        calendar.RangeEnd = DayAt(calendar, (CalendarView.DaysInWeek * CalendarPainter.Weeks) - 1);
        driver.Paint();
        var grid = (calendar.Bounds.Width - (driver.Host.Look.Metrics.Spacing * (1 + 1))) / CalendarView.DaysInWeek;

        await Assert.That(calendar.Bounds.Width).IsEqualTo(StretchedWidth);
        await Assert.That(grid % 1).IsNotEqualTo(0);
        for (var row = 1; row < CalendarPainter.Weeks - 1; row++)
        {
            await Assert.That(CalendarSeams.SeamAt(CalendarSeams.BandRow(driver, calendar, row), background)).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that the keys that move a month, a page, or to the month's ends extend a run with Shift held.</summary>
    /// <param name="key">The movement key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.PageUp)]
    [Arguments(Key.PageDown)]
    [Arguments(Key.Home)]
    [Arguments(Key.End)]
    public async Task Calendar_ShiftWithAMovementKey_PreviewsARun(Key key)
    {
        var calendar = RangeCalendar();
        using var driver = Drive(calendar);
        driver.Host.Focus(calendar);

        var used = driver.Key(key, KeyModifiers.Shift);

        await Assert.That(used).IsTrue();
        await Assert.That(calendar.IsPending).IsTrue();
        await Assert.That(calendar.SelectedDate).IsEqualTo(Start);
        await Assert.That(calendar.RangeEnd).IsEqualTo(calendar.Current);
        await Assert.That(calendar.Current).IsNotEqualTo(Start);
    }

    /// <summary>Verifies that the key form with no modifiers acts as the form with none held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_WithoutModifiers_ActsAsWithNoneHeld()
    {
        var calendar = RangeCalendar();
        using var driver = Drive(calendar);

        var used = ElementDates.Key(driver.Host, calendar, Key.Right);

        await Assert.That(used).IsTrue();
        await Assert.That(calendar.Current).IsEqualTo(Start.AddDays(1));
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that a run of one day has no band.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_RangeOfOneDay_HasNoBand()
    {
        var calendar = RangeCalendar();
        calendar.SelectedDate = DayAt(calendar, FirstCell);
        calendar.RangeEnd = DayAt(calendar, FirstCell);
        using var driver = Drive(calendar);
        driver.Paint();

        await Assert.That(EdgeAt(driver, calendar, FirstCell, left: false)).IsEqualTo(Background(driver, calendar));
    }

    /// <summary>Verifies that a marked day and a blocked day draw differently from an ordinary one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_MarkedAndBlockedDays_DifferFromOrdinaryDays()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        using var driver = Drive(calendar);
        driver.Paint();
        var ordinary = CellPixels(driver, calendar, FirstCell);

        calendar.MarkedDates = [DayAt(calendar, FirstCell)];
        driver.Paint();
        var marked = CellPixels(driver, calendar, FirstCell);
        calendar.MarkedDates = [];
        calendar.BlockedDates = [DayAt(calendar, FirstCell)];
        driver.Paint();
        var blocked = CellPixels(driver, calendar, FirstCell);

        await Assert.That(marked.SequenceEqual(ordinary)).IsFalse();
        await Assert.That(blocked.SequenceEqual(ordinary)).IsFalse();
        await Assert.That(blocked.SequenceEqual(marked)).IsFalse();
    }

    /// <summary>Verifies that the pointer lights an ordinary day but not a blocked one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hover_BlockedDay_IsNotLit()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        using var driver = Drive(calendar);
        driver.Paint();
        var before = CellPixels(driver, calendar, FirstCell);
        var cell = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, FirstCell);

        _ = driver.Move(cell.X + 1, cell.Y + 1);
        driver.Paint();
        var lit = CellPixels(driver, calendar, FirstCell);
        calendar.BlockedDates = [DayAt(calendar, FirstCell)];
        driver.Paint();
        var blockedLit = CellPixels(driver, calendar, FirstCell);
        _ = driver.Leave();
        driver.Paint();
        var blocked = CellPixels(driver, calendar, FirstCell);

        await Assert.That(lit.SequenceEqual(before)).IsFalse();
        await Assert.That(blockedLit.SequenceEqual(blocked)).IsTrue();
    }

    /// <summary>Verifies that a reader is told the chosen run, and that the day the keyboard is in a run is selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_RangeCalendar_ReportsTheRunAndSelectedState()
    {
        var calendar = RangeCalendar();
        calendar.SelectedDate = Start;
        calendar.RangeEnd = Start.AddDays(SecondCell - FirstCell);
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var inside = tree.Get(tree.IdOf(calendar))!.States;
        calendar.MoveTo(Start.AddDays(CalendarView.DaysInWeek));
        driver.Paint();
        var outside = tree.Get(tree.IdOf(calendar))!.States;
        var value = (string)ElementKinds.ValueOf(calendar)!;

        await Assert.That(tree.Get(tree.IdOf(calendar))!.Role).IsEqualTo(AccessibleRole.Calendar);
        await Assert.That(inside & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
        await Assert.That(outside & AccessibleStates.Selected).IsEqualTo(AccessibleStates.None);
        await Assert.That(value).Contains(" to ");
        await Assert.That(ElementKinds.ValueOf(new CalendarView(CultureInfo.InvariantCulture))).IsTypeOf<string>();
    }

    /// <summary>Makes a calendar that chooses a run, on the month the tests are set in.</summary>
    /// <returns>The calendar.</returns>
    private static CalendarView RangeCalendar()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true };
        calendar.MoveTo(Start);
        return calendar;
    }

    /// <summary>Puts a calendar in a driven window with the clock stopped.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Drive(CalendarView calendar)
    {
        var column = new Column();
        column.Add(calendar);
        var driver = new ElementDriver(column, Side, Side);
        driver.Host.Time = new FixedTime(new(Year, March, Ides, 0, 0, 0, TimeSpan.Zero));
        return driver;
    }

    /// <summary>Gets the day in a cell of a calendar's grid.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="cell">The cell.</param>
    /// <returns>The day.</returns>
    private static DateOnly DayAt(CalendarView calendar, int cell) => calendar.GridStart.AddDays(cell);

    /// <summary>Gets the cell a day is in.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="day">The day.</param>
    /// <returns>The cell.</returns>
    private static int CellOf(CalendarView calendar, DateOnly day) => day.DayNumber - calendar.GridStart.DayNumber;

    /// <summary>Clicks the middle of a day's cell.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="cell">The cell.</param>
    private static void ClickCell(ElementDriver driver, CalendarView calendar, int cell)
    {
        var box = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, cell);
        driver.ClickAt(box.X + (box.Width * Half), EdgeY(box));
    }

    /// <summary>Gets the row halfway down a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The row.</returns>
    private static int EdgeY(in Core.Layout.LayoutRect cell) => (int)(cell.Y + (cell.Height * Half));

    /// <summary>Reads the left edge of a cell nothing marks, which is the calendar's own background.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The pixel.</returns>
    private static uint Background(ElementDriver driver, CalendarView calendar) => EdgeAt(driver, calendar, PlainCell, left: true);

    /// <summary>Reads the pixel just inside the left or right edge of a day's cell, halfway down.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="left">Whether to read the left edge rather than the right.</param>
    /// <returns>The pixel.</returns>
    private static uint EdgeAt(ElementDriver driver, CalendarView calendar, int cell, bool left)
    {
        var box = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, cell);
        return driver.Frame.Pixel(left ? (int)box.X + 1 : (int)(box.X + box.Width) - Inset, EdgeY(box));
    }

    /// <summary>Reads every pixel of a day's cell.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="cell">The cell.</param>
    /// <returns>The pixels.</returns>
    private static uint[] CellPixels(ElementDriver driver, CalendarView calendar, int cell)
    {
        var box = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, cell);
        var pixels = new List<uint>();
        for (var y = (int)box.Y; y < (int)(box.Y + box.Height); y++)
        {
            for (var x = (int)box.X; x < (int)(box.X + box.Width); x++)
            {
                pixels.Add(driver.Frame.Pixel(x, y));
            }
        }

        return [.. pixels];
    }
}
