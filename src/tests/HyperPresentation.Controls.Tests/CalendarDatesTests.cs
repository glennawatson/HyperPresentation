// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the calendar's date arithmetic at the ends of the calendar.</summary>
public sealed class CalendarDatesTests
{
    /// <summary>A month in the middle of the calendar.</summary>
    private static readonly DateOnly Ordinary = new(2024, 1, 31);

    /// <summary>The last day of the month after <see cref="Ordinary"/>, a leap year's February.</summary>
    private static readonly DateOnly LeapDay = new(2024, 2, 29);

    /// <summary>Verifies that the shown month is the month's first day, kept away from the first and last months.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShownMonth_KeepsTheGridInsideTheCalendar()
    {
        await Assert.That(CalendarDates.ShownMonth(DateOnly.MinValue)).IsEqualTo(CalendarDates.FirstMonth);
        await Assert.That(CalendarDates.ShownMonth(DateOnly.MaxValue)).IsEqualTo(CalendarDates.LastMonth);
        await Assert.That(CalendarDates.ShownMonth(Ordinary)).IsEqualTo(Ordinary.AddDays(1 - Ordinary.Day));
    }

    /// <summary>Verifies that moving by days stops at the first and last days.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddDays_StopsAtTheEnds()
    {
        await Assert.That(CalendarDates.AddDays(DateOnly.MinValue, -1)).IsEqualTo(DateOnly.MinValue);
        await Assert.That(CalendarDates.AddDays(DateOnly.MaxValue, int.MaxValue)).IsEqualTo(DateOnly.MaxValue);
        await Assert.That(CalendarDates.AddDays(Ordinary, 1)).IsEqualTo(Ordinary.AddDays(1));
    }

    /// <summary>Verifies that moving by months keeps the day where it can and stops at the first and last months.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddMonths_KeepsTheDayAndStopsAtTheEnds()
    {
        await Assert.That(CalendarDates.AddMonths(Ordinary, 1)).IsEqualTo(LeapDay);
        await Assert.That(CalendarDates.AddMonths(DateOnly.MaxValue, 1)).IsEqualTo(DateOnly.MaxValue);
        await Assert.That(CalendarDates.AddMonths(DateOnly.MinValue, int.MinValue)).IsEqualTo(DateOnly.MinValue);
    }

    /// <summary>Verifies that a calendar on the last day there is draws and moves by keyboard without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_OnTheLastDay_ShowsTheLastWholeMonth()
    {
        // The element fuzz tests found that a calendar showing December 9999 drew days past the end of the calendar.
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { Month = DateOnly.MaxValue };

        calendar.MoveTo(CalendarDates.AddMonths(DateOnly.MaxValue, 1));

        await Assert.That(calendar.Month).IsEqualTo(CalendarDates.LastMonth);
        await Assert.That(calendar.GridStart.AddDays((Painting.CalendarPainter.Weeks * CalendarView.DaysInWeek) - 1)).IsLessThanOrEqualTo(DateOnly.MaxValue);
    }
}
