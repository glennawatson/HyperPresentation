// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and drives calendars and date pickers.</summary>
internal static class ElementDates
{
    /// <summary>The cells a calendar shows: six weeks.</summary>
    private const int Cells = CalendarPainter.Weeks * CalendarView.DaysInWeek;

    /// <summary>A date whose short form is about as wide as any, to size a picker by.</summary>
    private static readonly DateOnly WideDate = new(2000, 12, 28);

    /// <summary>Measures a date picker: as wide as a long date or its placeholder, with room for its chevron.</summary>
    /// <param name="look">The look.</param>
    /// <param name="picker">The picker.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look, DatePicker picker)
    {
        var sample = Labels.Width(look, WideDate.ToString("d", picker.Picker.Culture), look.Body);
        return ComboBoxPainter.Measure(look, Math.Max(sample, Labels.Width(look, picker.Placeholder, look.Body)));
    }

    /// <summary>Draws a date picker as a closed list showing its date.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, DatePicker picker, ControlState state)
    {
        var text = picker.Shown.Length > 0 ? picker.Shown : picker.Placeholder;
        ComboBoxPainter.Draw(pass, host.Look, picker.Bounds, text, host.Popup == picker.Picker ? state | ControlState.Checked : state);
    }

    /// <summary>Draws a calendar: in a frame of its own when it stands in a window, bare inside a picker's popup.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, CalendarView calendar, ControlState state)
    {
        var look = host.Look;
        var bounds = calendar.Bounds;
        if (calendar.Parent is not DatePicker)
        {
            var colors = Shades.View(look, state);
            ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        }

        CalendarPainter.DrawHeading(pass, look, bounds, calendar.Title, calendar.Initials, state);
        var start = calendar.GridStart;
        var today = DateOnly.FromDateTime(host.Time.GetLocalNow().DateTime);
        var keyboard = host.Focused == calendar && host.FocusVisible;
        for (var i = 0; i < Cells; i++)
        {
            var day = start.AddDays(i);
            CalendarPainter.DrawDay(pass, look, CalendarPainter.CellBounds(look, bounds, i), day.Day, Marks(calendar, day, i, today, keyboard));
        }
    }

    /// <summary>Acts on a click in a calendar: the page-turn buttons turn the month, a day is chosen.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    internal static void Click(ElementHost host, CalendarView calendar, double x, double y)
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

    /// <summary>Lets a calendar use a key: the arrows move a day or a week, the page keys a month, Home and End to the month's ends, Enter and Space choose.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, CalendarView calendar, Key key)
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

        calendar.MoveTo(date);
        return true;
    }

    /// <summary>Lets a date picker use a key: Space, Enter and Alt+Down open its calendar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, DatePicker picker, Key key, KeyModifiers held)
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
    internal static void Open(ElementHost host, DatePicker picker)
    {
        if (!picker.IsEnabled)
        {
            return;
        }

        var calendar = picker.Picker;
        calendar.MoveTo(picker.Date ?? DateOnly.FromDateTime(host.Time.GetLocalNow().DateTime));
        host.OpenPopup(calendar);
    }

    /// <summary>Lights the day under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit day changed.</returns>
    internal static bool Hover(ElementHost host, CalendarView calendar, double x, double y)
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

    /// <summary>Chooses a day: a picker's calendar gives it to the picker and closes.</summary>
    /// <param name="host">The host.</param>
    /// <param name="calendar">The calendar.</param>
    /// <param name="date">The day.</param>
    private static void Choose(ElementHost host, CalendarView calendar, DateOnly date)
    {
        calendar.Choose(date);
        if (calendar.Parent is not DatePicker picker)
        {
            return;
        }

        picker.Choose(date);
        host.ClosePopup();
    }

    /// <summary>Gets how a day is marked.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="day">The day.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="today">Today.</param>
    /// <param name="keyboard">Whether the calendar shows where the keyboard is.</param>
    /// <returns>The marks.</returns>
    private static DayMarks Marks(CalendarView calendar, DateOnly day, int cell, DateOnly today, bool keyboard)
    {
        var marks = day == calendar.SelectedDate ? DayMarks.Chosen : DayMarks.None;
        marks |= day == today ? DayMarks.Today : DayMarks.None;
        marks |= day.Month != calendar.Month.Month ? DayMarks.Outside : DayMarks.None;
        marks |= cell == calendar.HoverCell ? DayMarks.Hovered : DayMarks.None;
        return marks | (keyboard && day == calendar.Current ? DayMarks.Keyboard : DayMarks.None);
    }
}
