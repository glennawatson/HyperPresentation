// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a calendar keeps the shown month on a first of the month, ignores blocked days, and keeps a chosen run in order.</summary>
public sealed class CalendarViewMemberTests
{
    /// <summary>The most choices in one fuzz case.</summary>
    private const int MostChoices = 12;

    /// <summary>The first day number the fuzz test uses, well inside the calendar.</summary>
    private const int FirstDayNumber = 1_000;

    /// <summary>The last day number the fuzz test uses, well inside the calendar.</summary>
    private const int LastDayNumber = 3_000_000;

    /// <summary>The most days a case blocks.</summary>
    private const int MostBlocked = 6;

    /// <summary>A date in the example tests.</summary>
    private static readonly DateOnly March = new(2025, 3, 14);

    /// <summary>The first of the month of <see cref="March"/>.</summary>
    private static readonly DateOnly MarchFirst = new(2025, 3, 1);

    /// <summary>A date in the example tests after <see cref="March"/>.</summary>
    private static readonly DateOnly May = new(2025, 5, 2);

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Chooses a day.</summary>
        Choose = 0,

        /// <summary>Moves the keyboard's day.</summary>
        MoveTo = 1,

        /// <summary>Extends the run to a day.</summary>
        Extend = 2,
    }

    /// <summary>Verifies that the shown month is the first of the month of any day it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Month_IsTheFirstOfTheMonthOfAnyDayGiven()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { Month = March };

        await Assert.That(calendar.Month).IsEqualTo(MarchFirst);
    }

    /// <summary>Verifies that choosing a day selects it, shows its month and signals it once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheDayShowsItsMonthAndSignals()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture);
        var seen = new List<DateOnly>();
        using var watch = calendar.SelectedDateChanged.SubscribeSafe(seen.Add);

        calendar.Choose(March);

        using (Assert.Multiple())
        {
            await Assert.That(calendar.SelectedDate).IsEqualTo(March);
            await Assert.That(calendar.Month).IsEqualTo(MarchFirst);
            await Assert.That(seen).IsEquivalentTo([March]);
        }
    }

    /// <summary>Verifies that a blocked day cannot be chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_ABlockedDay_IsIgnored()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { BlockedDates = [March] };

        calendar.Choose(March);

        using (Assert.Multiple())
        {
            await Assert.That(calendar.IsBlocked(March)).IsTrue();
            await Assert.That(calendar.SelectedDate).IsNull();
        }
    }

    /// <summary>Verifies that in a range the second choice ends the run, whichever way round the days are chosen, and the run is signalled in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InARange_SecondChoiceEndsTheRunInOrder()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true };
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);

        calendar.Choose(May);
        var pending = calendar.IsPending;
        calendar.Choose(March);

        using (Assert.Multiple())
        {
            await Assert.That(pending).IsTrue();
            await Assert.That(calendar.SelectedDate).IsEqualTo(March);
            await Assert.That(calendar.RangeEnd).IsEqualTo(May);
            await Assert.That(spans).IsEquivalentTo([new DateSpan(March, May)]);
        }
    }

    /// <summary>Verifies that turning the range off clears its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsRange_TurnedOff_ClearsTheEnd()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = true };
        calendar.Choose(March);
        calendar.Choose(May);

        calendar.IsRange = false;

        await Assert.That(calendar.RangeEnd).IsNull();
    }

    /// <summary>Verifies that after any run of choices, moves and extensions, the month is a first of the month and a chosen run starts no later than it ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_KeepTheMonthAndTheRunInOrder()
    {
        var day = Gen.Int[FirstDayNumber, LastDayNumber].Select(DateOnly.FromDayNumber);
        var step = Gen.Select(Gen.Enum<Target>(), day, static (which, date) => new Step(which, date));
        var cases = 0;
        Gen.Select(Gen.Bool, day.Array[0, MostBlocked], step.Array[0, MostChoices]).Sample(
            (isRange, blocked, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsRange = isRange, BlockedDates = blocked };
                foreach (var step in steps)
                {
                    Apply(calendar, step);
                    if (!IsSound(calendar) || (calendar.SelectedDate is { } chosen && calendar.IsBlocked(chosen)))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the shown month on a first of the month and a chosen run in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheMonthAndTheRunInOrder() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new CalendarView(CultureInfo.InvariantCulture) { IsRange = true, Month = March },
            IsSound)).IsTrue();

    /// <summary>Checks the shown month is the first of a month and a chosen run starts no later than it ends.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>Whether it is sound.</returns>
    private static bool IsSound(CalendarView calendar) =>
        calendar.Month.Day == 1 && (calendar.Range is not { } range || range.Start <= range.End);

    /// <summary>Does one step to a calendar.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <param name="step">The step.</param>
    private static void Apply(CalendarView calendar, Step step)
    {
        switch (step.Which)
        {
            case Target.Choose:
            {
                calendar.Choose(step.Date);
                break;
            }

            case Target.MoveTo:
            {
                calendar.MoveTo(step.Date);
                break;
            }

            default:
            {
                calendar.Extend(step.Date);
                break;
            }
        }
    }

    /// <summary>One step: what it does and the day it does it to.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Date">The day.</param>
    private sealed record Step(Target Which, DateOnly Date);
}
