// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>Date arithmetic for calendars that stops at the ends of the calendar instead of failing.</summary>
internal static class CalendarDates
{
    /// <summary>The months in a year.</summary>
    private const int MonthsInYear = 12;

    /// <summary>
    /// Gets the earliest month a calendar shows: its six-week grid can start up to six days before the month,
    /// so January of year 1 would need days before the first day there is.
    /// </summary>
    internal static DateOnly FirstMonth { get; } = AddMonths(DateOnly.MinValue, 1);

    /// <summary>Gets the latest month a calendar shows: its six-week grid runs up to 41 days past the month's first day.</summary>
    internal static DateOnly LastMonth { get; } = AddMonths(new(DateOnly.MaxValue.Year, DateOnly.MaxValue.Month, 1), -1);

    /// <summary>Gets the first day of a date's month, kept to the months a calendar can show whole.</summary>
    /// <param name="date">Any day in the month.</param>
    /// <returns>The first day of the month shown.</returns>
    internal static DateOnly ShownMonth(DateOnly date)
    {
        var first = new DateOnly(date.Year, date.Month, 1);
        if (first < FirstMonth)
        {
            return FirstMonth;
        }

        return first > LastMonth ? LastMonth : first;
    }

    /// <summary>Moves a date by days, stopping at the first and last days there are.</summary>
    /// <param name="date">The date.</param>
    /// <param name="days">The days to move, negative for earlier.</param>
    /// <returns>The moved date.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DateOnly AddDays(DateOnly date, int days) =>
        DateOnly.FromDayNumber((int)Math.Clamp((long)date.DayNumber + days, DateOnly.MinValue.DayNumber, DateOnly.MaxValue.DayNumber));

    /// <summary>Moves a date by months, keeping its day where the new month has it and stopping at the first and last months there are.</summary>
    /// <param name="date">The date.</param>
    /// <param name="months">The months to move, negative for earlier.</param>
    /// <returns>The moved date.</returns>
    internal static DateOnly AddMonths(DateOnly date, int months)
    {
        var index = Math.Clamp(((date.Year - 1L) * MonthsInYear) + date.Month - 1 + months, 0, (DateOnly.MaxValue.Year * (long)MonthsInYear) - 1);
        var year = (int)(index / MonthsInYear) + 1;
        var month = (int)(index % MonthsInYear) + 1;
        return new(year, month, Math.Min(date.Day, DateTime.DaysInMonth(year, month)));
    }
}
