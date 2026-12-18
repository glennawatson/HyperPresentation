// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the marked and blocked days of a calendar.</summary>
public sealed partial class CalendarViewTests
{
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
}
