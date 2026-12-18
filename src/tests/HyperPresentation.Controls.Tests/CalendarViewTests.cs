// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks choosing on a calendar.</summary>
public sealed partial class CalendarViewTests
{
    /// <summary>A short way on from a day, in days.</summary>
    private const int ShortReach = 2;

    /// <summary>A longer way on from a day, in days.</summary>
    private const int LongReach = 3;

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

    /// <summary>Makes a calendar that chooses a run of days.</summary>
    /// <returns>The calendar.</returns>
    private static CalendarView RangeCalendar() => new(CultureInfo.InvariantCulture) { IsRange = true };
}
