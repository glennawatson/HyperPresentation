// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks choosing a run of days on a calendar.</summary>
public sealed partial class CalendarViewTests
{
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
}
