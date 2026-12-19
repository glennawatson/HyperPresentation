// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks choosing on a calendar.</summary>
public sealed class CalendarViewTests
{
    /// <summary>A short way on from a day, in days.</summary>
    private const int ShortReach = 2;

    /// <summary>A longer way on from a day, in days.</summary>
    private const int LongReach = 3;

    /// <summary>A cell far outside the calendar's grid.</summary>
    private const int FarCell = 100;

    /// <summary>The first day the range tests use.</summary>
    private static readonly DateOnly First = new(2026, 3, 9);

    /// <summary>The second day the range tests use.</summary>
    private static readonly DateOnly Second = new(2026, 3, 17);

    /// <summary>Verifies that a disabled calendar ignores a choice and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WhenDisabled_DoesNothing()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsEnabled = false };
        var chosen = new List<DateOnly>();
        using var watch = calendar.SelectedDateChanged.SubscribeSafe(chosen.Add);

        calendar.Choose(DateOnly.MinValue);

        await Assert.That(chosen).IsEmpty();
        await Assert.That(calendar.SelectedDate).IsNull();
    }

    /// <summary>Verifies that a calendar with no lists marks and blocks nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_WhenEmpty_MarkAndBlockNothing()
    {
        using var calendar = new CalendarView();

        await Assert.That(calendar.IsMarked(First)).IsFalse();
        await Assert.That(calendar.IsBlocked(First)).IsFalse();
        await Assert.That(calendar.MarkedDates).IsEmpty();
        await Assert.That(calendar.BlockedDates).IsEmpty();
    }

    /// <summary>Verifies that a listed day is marked or blocked and the days beside it are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_MarkAndBlockOnlyTheListedDays()
    {
        using var calendar = new CalendarView { MarkedDates = [First], BlockedDates = [Second] };

        await Assert.That(calendar.IsMarked(First)).IsTrue();
        await Assert.That(calendar.IsMarked(Second)).IsFalse();
        await Assert.That(calendar.IsBlocked(Second)).IsTrue();
        await Assert.That(calendar.IsBlocked(First)).IsFalse();
        await Assert.That(calendar.IsBlocked(Second.AddDays(1))).IsFalse();
    }

    /// <summary>Verifies that a new list replaces the old one and a null list clears it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_WhenReplaced_FollowTheNewList()
    {
        using var calendar = new CalendarView { MarkedDates = [First], BlockedDates = [First] };

        calendar.MarkedDates = [Second];
        calendar.BlockedDates = null!;

        await Assert.That(calendar.IsMarked(First)).IsFalse();
        await Assert.That(calendar.IsMarked(Second)).IsTrue();
        await Assert.That(calendar.IsBlocked(First)).IsFalse();
        await Assert.That(calendar.BlockedDates).IsEmpty();
    }

    /// <summary>Verifies that setting the same list again keeps what it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_SetToTheSameList_KeepTheirDays()
    {
        DateOnly[] days = [First, First, Second];
        using var calendar = new CalendarView { MarkedDates = days };

        calendar.MarkedDates = days;

        await Assert.That(calendar.IsMarked(First)).IsTrue();
        await Assert.That(calendar.IsMarked(Second)).IsTrue();
    }

    /// <summary>Verifies that the calendar has a part for each cell of its grid, each a table cell.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parts_AreTheGridsCells()
    {
        IAccessibleParts parts = new CalendarView(CultureInfo.InvariantCulture);

        await Assert.That(parts.PartCount).IsEqualTo(Painting.CalendarPainter.Weeks * CalendarView.DaysInWeek);
        await Assert.That(parts.PartRole).IsEqualTo(AccessibleRole.TableCell);
    }

    /// <summary>Verifies that the focused part follows the keyboard's day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusedPart_FollowsTheKeyboardDay()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(First);

        await Assert.That(((IAccessibleParts)calendar).FocusedPart).IsEqualTo(First.DayNumber - calendar.GridStart.DayNumber);
    }

    /// <summary>Verifies that the keyboard can be moved to a part, and not to one that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusPart_MovesTheKeyboardToTheCell()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(First);
        IAccessibleParts parts = calendar;

        var moved = parts.FocusPart(0);
        var before = parts.FocusPart(-1);
        var after = parts.FocusPart(FarCell);

        await Assert.That(moved).IsTrue();
        await Assert.That(before).IsFalse();
        await Assert.That(after).IsFalse();
        await Assert.That(parts.FocusedPart).IsEqualTo(0);
    }

    /// <summary>Verifies that choosing a part that is not there is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChoosePart_OutsideTheGrid_IsRefused()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        var column = new Column();
        column.Add(calendar);
        using var driver = new ElementDriver(column);
        IAccessibleParts parts = calendar;

        await Assert.That(parts.ChoosePart(driver.Host, -1)).IsFalse();
        await Assert.That(parts.ChoosePart(driver.Host, FarCell)).IsFalse();
        await Assert.That(calendar.SelectedDate).IsNull();
    }

    /// <summary>Verifies that a part names its day in the culture's long form and says when it is marked, chosen or blocked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescribePart_NamesTheDayAndItsState()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture) { SelectedDate = First, MarkedDates = [Second], BlockedDates = [First.AddDays(1)] };
        var column = new Column();
        column.Add(calendar);
        using var driver = new ElementDriver(column);
        calendar.MoveTo(First);
        var start = calendar.GridStart;
        IAccessibleParts parts = calendar;

        var chosen = parts.DescribePart(driver.Host.Look, First.DayNumber - start.DayNumber);
        var blocked = parts.DescribePart(driver.Host.Look, First.DayNumber - start.DayNumber + 1);
        var marked = parts.DescribePart(driver.Host.Look, Second.DayNumber - start.DayNumber);

        await Assert.That(chosen.Name).IsEqualTo(First.ToString("D", CultureInfo.InvariantCulture));
        await Assert.That(chosen.IsSelected).IsTrue();
        await Assert.That(blocked.IsDisabled).IsTrue();
        await Assert.That(blocked.IsSelected).IsFalse();
        await Assert.That(marked.Description).IsEqualTo(CalendarView.MarkedDescription);
        await Assert.That(marked.IsDisabled).IsFalse();
    }

    /// <summary>Verifies that the first choice starts a run and the next ends it, each signalling the date and the finished run once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_FirstStartsAndSecondEnds()
    {
        using var calendar = RangeCalendar();
        var dates = new List<DateOnly>();
        var spans = new List<DateSpan>();
        using var dateWatch = calendar.SelectedDateChanged.SubscribeSafe(dates.Add);
        using var spanWatch = calendar.RangeChanged.SubscribeSafe(spans.Add);

        calendar.Choose(First);
        var pending = calendar.IsPending;
        var openRange = calendar.Range;
        calendar.Choose(Second);

        await Assert.That(pending).IsTrue();
        await Assert.That(openRange).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
        await Assert.That(dates).IsEquivalentTo([First, Second]);
        await Assert.That(spans).IsEquivalentTo([new DateSpan(First, Second)]);
        await Assert.That(calendar.SelectedDate).IsEqualTo(First);
        await Assert.That(calendar.RangeEnd).IsEqualTo(Second);
        await Assert.That(calendar.Range).IsEqualTo(new DateSpan(First, Second));
    }

    /// <summary>Verifies that an end chosen before the start swaps them, so the run reads earlier day first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_EndBeforeStartSwapsThem()
    {
        using var calendar = RangeCalendar();
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);

        calendar.Choose(Second);
        calendar.Choose(First);

        await Assert.That(spans).IsEquivalentTo([new DateSpan(First, Second)]);
        await Assert.That(calendar.SelectedDate).IsEqualTo(First);
        await Assert.That(calendar.RangeEnd).IsEqualTo(Second);
    }

    /// <summary>Verifies that a choice after a finished run starts a new one and drops the old end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_AfterAFinishedRunStartsANewOne()
    {
        using var calendar = RangeCalendar();
        calendar.Choose(First);
        calendar.Choose(Second);

        calendar.Choose(Second.AddDays(1));

        await Assert.That(calendar.IsPending).IsTrue();
        await Assert.That(calendar.SelectedDate).IsEqualTo(Second.AddDays(1));
        await Assert.That(calendar.RangeEnd).IsNull();
    }

    /// <summary>Verifies that a run waiting for its end starts again when its start was cleared from code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_PendingWithNoStartStartsAgain()
    {
        using var calendar = RangeCalendar();
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);
        calendar.Choose(First);
        calendar.SelectedDate = null;

        calendar.Choose(Second);

        await Assert.That(spans).IsEmpty();
        await Assert.That(calendar.SelectedDate).IsEqualTo(Second);
        await Assert.That(calendar.IsPending).IsTrue();
    }

    /// <summary>Verifies that a calendar that is not a range never reports a run or waits for an end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_NotInRange_ChoosesOneDay()
    {
        using var calendar = new CalendarView { RangeEnd = Second };
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);

        calendar.Choose(First);
        calendar.Choose(Second);

        await Assert.That(spans).IsEmpty();
        await Assert.That(calendar.IsPending).IsFalse();
        await Assert.That(calendar.SelectedDate).IsEqualTo(Second);
        await Assert.That(calendar.Range).IsNull();
    }

    /// <summary>Verifies that a blocked day starts nothing and ends nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_BlockedDaysAreIgnored()
    {
        using var calendar = RangeCalendar();
        calendar.BlockedDates = [First, Second];
        var dates = new List<DateOnly>();
        using var watch = calendar.SelectedDateChanged.SubscribeSafe(dates.Add);

        calendar.Choose(First);
        calendar.Choose(Second.AddDays(1));
        calendar.Choose(Second);

        await Assert.That(dates).IsEquivalentTo([Second.AddDays(1)]);
        await Assert.That(calendar.IsPending).IsTrue();
        await Assert.That(calendar.RangeEnd).IsNull();
    }

    /// <summary>Verifies that turning range off clears the end and any run waiting for one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsRange_TurnedOff_ClearsTheEndAndWaiting()
    {
        using var calendar = RangeCalendar();
        calendar.Choose(First);
        calendar.Choose(Second);
        calendar.Choose(First);

        calendar.IsRange = false;
        calendar.IsRange = true;

        await Assert.That(calendar.RangeEnd).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
        await Assert.That(calendar.Range).IsNull();
    }

    /// <summary>Verifies that turning range on keeps the end already set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsRange_TurnedOn_KeepsTheEnd()
    {
        using var calendar = new CalendarView { SelectedDate = First, RangeEnd = Second };

        calendar.IsRange = true;

        await Assert.That(calendar.Range).IsEqualTo(new DateSpan(First, Second));
    }

    /// <summary>Verifies that a start set after the end from code still reads as an ordered run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Range_EndsSetOutOfOrder_AreOrdered()
    {
        using var calendar = new CalendarView { IsRange = true, SelectedDate = Second, RangeEnd = First };

        await Assert.That(calendar.Range).IsEqualTo(new DateSpan(First, Second));
    }

    /// <summary>Verifies that moving the keyboard on a run waiting for its end drops the previewed end, and moving on a finished run keeps it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveTo_DropsOnlyAPreviewedEnd()
    {
        using var calendar = RangeCalendar();
        calendar.Choose(First);
        calendar.Extend(First.AddDays(ShortReach));
        var previewed = calendar.RangeEnd;
        calendar.MoveTo(First.AddDays(1));
        var dropped = calendar.RangeEnd;
        calendar.Choose(Second);
        calendar.MoveTo(First);

        await Assert.That(previewed).IsEqualTo(First.AddDays(ShortReach));
        await Assert.That(dropped).IsNull();
        await Assert.That(calendar.RangeEnd).IsEqualTo(Second);
    }

    /// <summary>Verifies that extending previews the run from the chosen day to the day moved to, and waits for its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extend_PreviewsFromTheChosenDay()
    {
        using var calendar = RangeCalendar();
        calendar.Choose(First);

        calendar.Extend(First.AddDays(LongReach));

        await Assert.That(calendar.SelectedDate).IsEqualTo(First);
        await Assert.That(calendar.RangeEnd).IsEqualTo(First.AddDays(LongReach));
        await Assert.That(calendar.Current).IsEqualTo(First.AddDays(LongReach));
        await Assert.That(calendar.IsPending).IsTrue();
    }

    /// <summary>Verifies that extending with no day chosen starts the run on the day the keyboard was on, and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extend_WithNoChosenDay_StartsWhereTheKeyboardWas()
    {
        using var calendar = RangeCalendar();
        calendar.MoveTo(First);
        var dates = new List<DateOnly>();
        using var watch = calendar.SelectedDateChanged.SubscribeSafe(dates.Add);

        calendar.Extend(First.AddDays(1));

        await Assert.That(calendar.SelectedDate).IsEqualTo(First);
        await Assert.That(calendar.RangeEnd).IsEqualTo(First.AddDays(1));
        await Assert.That(dates).IsEmpty();
    }

    /// <summary>Verifies that extending on a calendar that is not a range only moves the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extend_NotInRange_OnlyMoves()
    {
        using var calendar = new CalendarView();
        calendar.MoveTo(First);

        calendar.Extend(First.AddDays(1));

        await Assert.That(calendar.Current).IsEqualTo(First.AddDays(1));
        await Assert.That(calendar.SelectedDate).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that extending from a blocked day only moves the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extend_FromABlockedDay_OnlyMoves()
    {
        using var calendar = RangeCalendar();
        calendar.BlockedDates = [First];
        calendar.MoveTo(First);

        calendar.Extend(First.AddDays(1));

        await Assert.That(calendar.Current).IsEqualTo(First.AddDays(1));
        await Assert.That(calendar.SelectedDate).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that ending a previewed run at the keyboard's day signals the ordered run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_AfterExtending_EndsTheRunAtTheKeyboardDay()
    {
        using var calendar = RangeCalendar();
        var spans = new List<DateSpan>();
        using var watch = calendar.RangeChanged.SubscribeSafe(spans.Add);
        calendar.Choose(Second);

        calendar.Extend(First);
        calendar.Choose(calendar.Current);

        await Assert.That(spans).IsEquivalentTo([new DateSpan(First, Second)]);
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Verifies that restoring shows a run as chosen and stops waiting for an end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_ShowsTheRunAndStopsWaiting()
    {
        using var calendar = RangeCalendar();
        calendar.Choose(First);

        calendar.Restore(Second, null);

        await Assert.That(calendar.SelectedDate).IsEqualTo(Second);
        await Assert.That(calendar.RangeEnd).IsNull();
        await Assert.That(calendar.IsPending).IsFalse();
    }

    /// <summary>Makes a calendar that chooses a run of days.</summary>
    /// <returns>The calendar.</returns>
    private static CalendarView RangeCalendar() => new(CultureInfo.InvariantCulture) { IsRange = true };
}
