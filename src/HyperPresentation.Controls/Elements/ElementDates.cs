// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and drives calendars and date pickers.</summary>
public static class ElementDates
{
    /// <summary>The cells a calendar shows: six weeks.</summary>
    private const int Cells = CalendarPainter.Weeks * CalendarView.DaysInWeek;

    /// <summary>A date whose short form is about as wide as any, to size a picker by.</summary>
    private static readonly DateOnly WideDate = new(2000, 12, 28);

    /// <summary>Measures a date picker: as wide as a long date or its placeholder, with room for its chevron.</summary>
    /// <param name="look">The look.</param>
    /// <param name="picker">The picker.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, DatePicker picker)
    {
        var wide = WideDate.ToString("d", picker.Picker.Culture);
        var sample = Labels.Width(look, picker.IsRange ? $"{wide}{DatePicker.RangeSeparator}{wide}" : wide, look.Body);
        return ComboBoxPainter.Measure(look, Math.Max(sample, Labels.Width(look, picker.Placeholder, look.Body)));
    }

    /// <summary>Gets what a screen reader follows on a calendar: the day the keyboard is on, then the chosen run when it has one.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The text.</returns>
    public static string ValueOf(CalendarView calendar)
    {
        var current = calendar.Current.ToString("D", calendar.Culture);
        return calendar.Range is { } span
            ? $"{current}, {span.Start.ToString("d", calendar.Culture)}{DatePicker.RangeSeparator}{span.End.ToString("d", calendar.Culture)}"
            : current;
    }

    /// <summary>Draws a date picker as a closed list showing its date.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, DatePicker picker, ControlState state)
    {
        var text = picker.Shown.Length > 0 ? picker.Shown : picker.Placeholder;
        ComboBoxPainter.Draw(pass, host.Look, picker.Bounds, text, host.Popup == picker.Picker ? state | ControlState.Checked : state);
    }

    /// <summary>Draws a calendar: in a frame of its own when it stands in a window, bare inside a picker's popup.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, CalendarView calendar, ControlState state)
    {
        var look = host.Look;
        var bounds = calendar.Bounds;
        if (calendar.Parent is not DatePicker)
        {
            var colors = Shades.View(look, state);
            Frames.Draw(pass, look, bounds, colors);
        }

        CalendarPainter.DrawHeading(pass, look, bounds, calendar.Title, calendar.Initials, state);
        var start = calendar.GridStart;
        var today = DateOnly.FromDateTime(host.Time.GetLocalNow().DateTime);
        var keyboard = host.Focused == calendar && host.FocusVisible;
        var range = calendar.Range;
        for (var i = 0; i < Cells; i++)
        {
            var day = start.AddDays(i);
            CalendarPainter.DrawDay(pass, look, CalendarPainter.CellBounds(look, bounds, i), day.Day, Marks(calendar, day, i, today, keyboard, range));
        }
    }

    /// <summary>Acts on a click in a calendar: the page-turn buttons turn the month, a day is chosen.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    public static void Click(ElementHost host, CalendarView calendar, double x, double y)
    {
        var look = host.Look;
        var bounds = calendar.Bounds;
        if (CalendarPainter.PreviousBounds(look, bounds).Contains(x, y) || CalendarPainter.NextBounds(look, bounds).Contains(x, y))
        {
            var by = CalendarPainter.PreviousBounds(look, bounds).Contains(x, y) ? -1 : 1;
            calendar.MoveTo(CalendarDates.AddMonths(calendar.Current, by));
            return;
        }

        var cell = CalendarPainter.CellAt(look, bounds, x, y);
        if (cell >= 0)
        {
            Choose(host, calendar, calendar.GridStart.AddDays(cell));
        }
    }

    /// <summary>Lets a calendar use a key with no modifier held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Key(ElementHost host, CalendarView calendar, Key key) =>Key(host, calendar, key, KeyModifiers.None);

    /// <summary>
    /// Lets a calendar use a key: the arrows move a day or a week, the page keys a month, Home and End to the month's ends, Enter and Space choose.
    /// With Shift held, a range calendar previews the run from its start to the day moved to with any of the movement keys; Enter then ends it.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, CalendarView calendar, Key key, KeyModifiers held)
    {
        if (key is Core.Input.Key.Enter or Core.Input.Key.Space)
        {
            Choose(host, calendar, calendar.Current);
            return true;
        }

        var current = calendar.Current;
        DateOnly? to = key switch
        {
            Core.Input.Key.Left => CalendarDates.AddDays(current, -1),
            Core.Input.Key.Right => CalendarDates.AddDays(current, 1),
            Core.Input.Key.Up => CalendarDates.AddDays(current, -CalendarView.DaysInWeek),
            Core.Input.Key.Down => CalendarDates.AddDays(current, CalendarView.DaysInWeek),
            Core.Input.Key.PageUp => CalendarDates.AddMonths(current, -1),
            Core.Input.Key.PageDown => CalendarDates.AddMonths(current, 1),
            Core.Input.Key.Home => new(current.Year, current.Month, 1),
            Core.Input.Key.End => new(current.Year, current.Month, DateTime.DaysInMonth(current.Year, current.Month)),
            _ => null,
        };

        if (to is not { } date)
        {
            return false;
        }

        if ((held & KeyModifiers.Shift) != 0)
        {
            calendar.Extend(date);
        }
        else
        {
            calendar.MoveTo(date);
        }

        return true;
    }

    /// <summary>Lets a date picker use a key: Space, Enter and Alt+Down open its calendar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, DatePicker picker, Key key, KeyModifiers held)
    {
        var opens = key is Core.Input.Key.Space or Core.Input.Key.Enter || (key == Core.Input.Key.Down && (held & KeyModifiers.Alt) != 0);
        if (opens)
        {
            Open(host, picker);
        }

        return opens;
    }

    /// <summary>Opens a picker's calendar under it, on the picker's date or today.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    public static void Open(ElementHost host, DatePicker picker)
    {
        if (!picker.IsEnabled)
        {
            return;
        }

        var calendar = picker.Picker;
        calendar.Restore(picker.Date, picker.IsRange ? picker.EndDate : null);
        calendar.MoveTo(picker.Date ?? DateOnly.FromDateTime(host.Time.GetLocalNow().DateTime));
        host.OpenPopup(calendar);
    }

    /// <summary>Lights the day under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit day changed.</returns>
    public static bool Hover(ElementHost host, CalendarView calendar, double x, double y)
    {
        var cell = CalendarPainter.CellAt(host.Look, calendar.Bounds, x, y);
        if (cell == calendar.HoverCell)
        {
            return false;
        }

        calendar.HoverCell = cell;
        calendar.Invalidate(false);
        return true;
    }

    /// <summary>
    /// Chooses a day: a picker's calendar gives it to the picker and closes, except while a run waits for its end.
    /// A blocked day does nothing.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="date">The day.</param>
    public static void Choose(ElementHost host, CalendarView calendar, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(calendar);
        if (calendar.IsBlocked(date))
        {
            return;
        }

        calendar.Choose(date);
        if (calendar.Parent is not DatePicker picker || calendar.IsPending)
        {
            return;
        }

        if (calendar.Range is { } span)
        {
            picker.ChooseRange(span);
        }
        else
        {
            picker.Choose(date);
        }

        host.ClosePopup();
    }

    /// <summary>Gets how a day is marked.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="day">The day.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="today">Today.</param>
    /// <param name="keyboard">Whether the calendar shows where the keyboard is.</param>
    /// <param name="range">The run of days chosen, or <see langword="null"/>.</param>
    /// <returns>The marks.</returns>
    private static DayMarks Marks(CalendarView calendar, DateOnly day, int cell, DateOnly today, bool keyboard, DateSpan? range)
    {
        var listed = ListMarks(calendar, day);
        var marks = listed | RangeMarks(day, range);
        marks |= day == calendar.SelectedDate || (range is { } chosen && day == chosen.End) ? DayMarks.Chosen : DayMarks.None;
        marks |= day == today ? DayMarks.Today : DayMarks.None;
        marks |= day.Month != calendar.Month.Month ? DayMarks.Outside : DayMarks.None;
        marks |= cell == calendar.HoverCell && (listed & DayMarks.Blocked) == 0 ? DayMarks.Hovered : DayMarks.None;
        return marks | (keyboard && day == calendar.Current ? DayMarks.Keyboard : DayMarks.None);
    }

    /// <summary>Gets the marks an app gives a day by listing it: marked and blocked.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="day">The day.</param>
    /// <returns>The marks.</returns>
    private static DayMarks ListMarks(CalendarView calendar, DateOnly day) =>
        (calendar.IsMarked(day) ? DayMarks.Marked : DayMarks.None) | (calendar.IsBlocked(day) ? DayMarks.Blocked : DayMarks.None);

    /// <summary>Gets the band marks of a day: a run of one day has none; its first and last days are banded on the inside only.</summary>
    /// <param name="day">The day.</param>
    /// <param name="range">The run of days chosen, or <see langword="null"/>.</param>
    /// <returns>The marks.</returns>
    private static DayMarks RangeMarks(DateOnly day, DateSpan? range)
    {
        if (range is not { } span || span.Start == span.End || !span.Contains(day))
        {
            return DayMarks.None;
        }

        if (day == span.Start)
        {
            return DayMarks.RangeStart;
        }

        return day == span.End ? DayMarks.RangeEnd : DayMarks.InRange;
    }
}
