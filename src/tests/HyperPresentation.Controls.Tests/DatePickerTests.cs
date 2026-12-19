// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a date picker's date, text and signals.</summary>
public sealed class DatePickerTests
{
    /// <summary>The date the tests choose.</summary>
    private static readonly DateOnly Chosen = new(2026, 3, 15);

    /// <summary>The first day of the runs the tests choose.</summary>
    private static readonly DateOnly Begin = new(2026, 3, 9);

    /// <summary>The last day of the runs the tests choose.</summary>
    private static readonly DateOnly Finish = new(2026, 3, 17);

    /// <summary>Verifies that choosing signals once, the same date and a disabled picker do not, and the shown text and calendar follow the date.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsChangesOnly()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Placeholder = null! };
        var dates = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(dates.Add);

        picker.Choose(Chosen);
        picker.Choose(Chosen);
        var shown = picker.Shown;
        var inCalendar = picker.Picker.SelectedDate;
        picker.Date = null;
        var cleared = picker.Shown;
        picker.Date = null;
        picker.IsEnabled = false;
        picker.Choose(Chosen);

        await Assert.That(dates.Count).IsEqualTo(1);
        await Assert.That(shown).IsNotEmpty();
        await Assert.That(inCalendar).IsEqualTo(Chosen);
        await Assert.That(cleared).IsEmpty();
        await Assert.That(picker.Placeholder).IsEmpty();
    }

    /// <summary>Verifies that a range picker shows "start to end" and the calendar follows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shown_InRange_ReadsStartToEnd()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true, Date = Begin, EndDate = Finish };
        var expected = $"{Begin.ToString("d", CultureInfo.InvariantCulture)} to {Finish.ToString("d", CultureInfo.InvariantCulture)}";

        await Assert.That(picker.Shown).IsEqualTo(expected);
        await Assert.That(picker.Picker.IsRange).IsTrue();
        await Assert.That(picker.Picker.Range).IsEqualTo(new DateSpan(Begin, Finish));
    }

    /// <summary>Verifies that the end is left out of the text until the picker is a range, and when there is no start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shown_WithoutRangeOrStart_LeavesTheEndOut()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { EndDate = Finish, Date = Begin };
        var single = picker.Shown;
        picker.IsRange = true;
        var both = picker.Shown;
        picker.Date = null;
        var noStart = picker.Shown;

        await Assert.That(single).IsEqualTo(Begin.ToString("d", CultureInfo.InvariantCulture));
        await Assert.That(both).Contains(" to ");
        await Assert.That(noStart).IsEmpty();
        await Assert.That(picker.Picker.RangeEnd).IsEqualTo(Finish);
    }

    /// <summary>Verifies that turning range off takes the end out of the calendar but keeps it on the picker.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsRange_TurnedOff_ClearsTheCalendarEnd()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true, Date = Begin, EndDate = Finish };

        picker.IsRange = false;

        await Assert.That(picker.Picker.RangeEnd).IsNull();
        await Assert.That(picker.EndDate).IsEqualTo(Finish);
        await Assert.That(picker.Shown).IsEqualTo(Begin.ToString("d", CultureInfo.InvariantCulture));
    }

    /// <summary>Verifies that choosing a run signals the run once, and the start only when it changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRange_SignalsTheRunAndAChangedStart()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        var dates = new List<DateOnly>();
        var spans = new List<DateSpan>();
        using var dateWatch = picker.DateChanged.SubscribeSafe(dates.Add);
        using var spanWatch = picker.RangeChanged.SubscribeSafe(spans.Add);

        picker.ChooseRange(new(Begin, Finish));
        picker.ChooseRange(new(Begin, Finish));
        picker.ChooseRange(new(Begin, Finish.AddDays(1)));

        await Assert.That(dates).IsEquivalentTo([Begin]);
        await Assert.That(spans).IsEquivalentTo([new DateSpan(Begin, Finish), new DateSpan(Begin, Finish.AddDays(1))]);
        await Assert.That(picker.Date).IsEqualTo(Begin);
        await Assert.That(picker.EndDate).IsEqualTo(Finish.AddDays(1));
    }

    /// <summary>Verifies that a picker with a start and no end takes a run that starts on the same day, signalling the run but not the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRange_OnTheSameStartWithNoEnd_SignalsTheRunOnly()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Date = Begin, IsRange = true };
        var dates = new List<DateOnly>();
        var spans = new List<DateSpan>();
        using var dateWatch = picker.DateChanged.SubscribeSafe(dates.Add);
        using var spanWatch = picker.RangeChanged.SubscribeSafe(spans.Add);

        picker.ChooseRange(new(Begin, Finish));

        await Assert.That(dates).IsEmpty();
        await Assert.That(spans).IsEquivalentTo([new DateSpan(Begin, Finish)]);
        await Assert.That(picker.EndDate).IsEqualTo(Finish);
    }

    /// <summary>Verifies that a picker that is disabled, not a range, or given a blocked end refuses a run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRange_WhenRefused_ChangesNothing()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { BlockedDates = [Begin, Finish] };
        var spans = new List<DateSpan>();
        using var watch = picker.RangeChanged.SubscribeSafe(spans.Add);

        picker.ChooseRange(new(Begin.AddDays(1), Finish.AddDays(-1)));
        picker.IsRange = true;
        picker.ChooseRange(new(Begin, Finish.AddDays(-1)));
        picker.ChooseRange(new(Begin.AddDays(1), Finish));
        picker.IsEnabled = false;
        picker.ChooseRange(new(Begin.AddDays(1), Finish.AddDays(-1)));

        await Assert.That(spans).IsEmpty();
        await Assert.That(picker.Date).IsNull();
    }

    /// <summary>Verifies that a range picker takes a single choice as a run of one day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_InRange_IsARunOfOneDay()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        var spans = new List<DateSpan>();
        using var watch = picker.RangeChanged.SubscribeSafe(spans.Add);

        picker.Choose(Begin);

        await Assert.That(spans).IsEquivalentTo([new DateSpan(Begin, Begin)]);
        await Assert.That(picker.EndDate).IsEqualTo(Begin);
    }

    /// <summary>Verifies that a picker ignores a blocked day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_BlockedDay_IsIgnored()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { BlockedDates = [Begin] };
        var dates = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(dates.Add);

        picker.Choose(Begin);

        await Assert.That(dates).IsEmpty();
        await Assert.That(picker.Date).IsNull();
    }

    /// <summary>Verifies that the picker's lists are its calendar's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_AreTheCalendarsLists()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { MarkedDates = [Begin], BlockedDates = [Finish] };

        await Assert.That(picker.Picker.IsMarked(Begin)).IsTrue();
        await Assert.That(picker.Picker.IsBlocked(Finish)).IsTrue();
        await Assert.That(picker.MarkedDates).IsSameReferenceAs(picker.Picker.MarkedDates);
        await Assert.That(picker.BlockedDates).IsSameReferenceAs(picker.Picker.BlockedDates);
    }
}
