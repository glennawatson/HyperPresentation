// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="CalendarDates"/> with any date and any step.</summary>
public sealed class CalendarDatesFuzzTests
{
    /// <summary>How many days from each end of the calendar are weighted.</summary>
    private const int EdgeDays = 400;

    /// <summary>Gets any date, weighted toward the ends of the calendar.</summary>
    private static Gen<DateOnly> Dates { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, DateOnly.MaxValue.DayNumber].Select(DateOnly.FromDayNumber)),
        (FuzzCounts.Common, Gen.Int[0, EdgeDays].Select(static day => DateOnly.FromDayNumber(DateOnly.MaxValue.DayNumber - day))),
        (FuzzCounts.Common, Gen.Int[0, EdgeDays].Select(DateOnly.FromDayNumber)));

    /// <summary>Verifies that moving by days never fails, stays in the calendar, and equals plain arithmetic away from the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AddDays_NeverLeavesTheCalendar()
    {
        Gen.Select(Dates, PropertyValues.Int).Sample(
            static (date, days) =>
            {
                var moved = CalendarDates.AddDays(date, days);
                var exact = (long)date.DayNumber + days;
                return exact < DateOnly.MinValue.DayNumber || exact > DateOnly.MaxValue.DayNumber || moved.DayNumber == exact;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(CalendarDates.AddDays(DateOnly.MaxValue, 1)).IsEqualTo(DateOnly.MaxValue);
    }

    /// <summary>Verifies that moving by months never fails, lands in the expected month, and never keeps a day the month lacks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AddMonths_NeverLeavesTheCalendar()
    {
        Gen.Select(Dates, PropertyValues.Int).Sample(
            static (date, months) =>
            {
                var moved = CalendarDates.AddMonths(date, months);
                return moved.Day <= date.Day && (moved.Day == date.Day || moved.Day == DateTime.DaysInMonth(moved.Year, moved.Month));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(CalendarDates.AddMonths(DateOnly.MinValue, -1)).IsEqualTo(DateOnly.MinValue);
    }

    /// <summary>Verifies that every shown month is a first day whose six-week grid fits in the calendar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShownMonth_GridAlwaysFits()
    {
        Dates.Sample(
            static date =>
            {
                var month = CalendarDates.ShownMonth(date);
                return month.Day == 1
                    && month.DayNumber - (CalendarView.DaysInWeek - 1) >= DateOnly.MinValue.DayNumber
                    && month.DayNumber + (Painting.CalendarPainter.Weeks * CalendarView.DaysInWeek) <= DateOnly.MaxValue.DayNumber;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(CalendarDates.ShownMonth(DateOnly.MinValue)).IsEqualTo(CalendarDates.FirstMonth);
    }
}
