// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a time picker's clock, stepping, typing and signals on a 24 hour and a 12 hour clock.</summary>
public sealed class TimePickerTests
{
    /// <summary>The hour of the time the tests start from.</summary>
    private const int Hour = 9;

    /// <summary>The minute of the time the tests start from.</summary>
    private const int Minute = 30;

    /// <summary>The morning hour typed as two ones.</summary>
    private const int Eleven = 11;

    /// <summary>The hour of a time just before midnight.</summary>
    private const int LateHour = 23;

    /// <summary>The minute of a time just before midnight.</summary>
    private const int LateMinute = 58;

    /// <summary>Verifies that choosing signals once, the same time and a disabled picker do not, and the shown text follows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsChangesOnly()
    {
        var picker = new TimePicker(CultureInfo.InvariantCulture);
        var times = new List<TimeOnly>();
        using var watch = picker.TimeChanged.SubscribeSafe(times.Add);
        var none = picker.Shown;

        picker.Choose(new(Hour, Minute));
        picker.Choose(new(Hour, Minute));
        var shown = picker.Shown;
        picker.Time = null;
        var cleared = picker.Shown;
        picker.IsEnabled = false;
        picker.Choose(new(Hour, 0));
        picker.MinuteStep = AtRunTime.Value(int.MaxValue);
        var step = picker.MinuteStep;
        picker.MinuteStep = AtRunTime.Value(0);

        await Assert.That(times.Count).IsEqualTo(1);
        await Assert.That(none).IsEqualTo("--:--");
        await Assert.That(shown).IsEqualTo("09:30");
        await Assert.That(cleared).IsEqualTo("--:--");
        await Assert.That(step).IsEqualTo(Minute);
        await Assert.That(picker.MinuteStep).IsEqualTo(1);
    }

    /// <summary>Verifies stepping the hours and minutes round the clock, from nothing and from a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_WrapsRoundTheClock()
    {
        var picker = new TimePicker(CultureInfo.InvariantCulture);
        var start = new TimeOnly(Hour, Minute);

        picker.Step(start, 1);
        var fromNothing = picker.Time;
        picker.Part = 1;
        picker.Step(start, -1);
        picker.Time = new TimeOnly(LateHour, LateMinute);
        picker.Part = 0;
        picker.Step(start, 1);
        var wrapped = picker.Time;

        await Assert.That(fromNothing).IsEqualTo(new TimeOnly(Hour + 1, Minute));
        await Assert.That(wrapped).IsEqualTo(new TimeOnly(0, LateMinute));
    }

    /// <summary>Verifies typing digits on a 24 hour clock: two digits finish the hours, a high first digit finishes them at once, and the minutes follow.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypeDigit_FillsTheHoursThenTheMinutes()
    {
        var picker = new TimePicker(CultureInfo.InvariantCulture);
        var start = TimeOnly.MinValue;

        picker.TypeDigit(start, 1);
        picker.TypeDigit(start, Hour);
        var hours = picker.Time;
        var part = picker.Part;
        picker.TypeDigit(start, Minute / Hour);
        picker.TypeDigit(start, Hour);
        var minutes = picker.Time;
        picker.Part = 0;
        picker.TypeDigit(start, Hour);
        var quick = picker.Time;

        await Assert.That(hours!.Value.Hour).IsEqualTo(Hour + Hour + 1);
        await Assert.That(part).IsEqualTo(1);
        await Assert.That(minutes!.Value.Minute).IsEqualTo(Minute + Hour);
        await Assert.That(quick!.Value.Hour).IsEqualTo(Hour);
    }

    /// <summary>Verifies the 12 hour clock shows morning and afternoon marks, and typed hours keep their half of the day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwelveHourClock_ShowsMarksAndKeepsTheHalfDay()
    {
        var picker = new TimePicker(new CultureInfo("en-US"));

        picker.Time = new TimeOnly(0, Minute);
        var midnight = picker.Shown;
        picker.Time = new TimeOnly(Hour + Hour, Minute);
        var afternoon = picker.Shown;
        picker.Part = 0;
        picker.TypeDigit(new(Hour + Hour, Minute), 1);
        picker.TypeDigit(new(Hour + Hour, Minute), 1);
        var typed = picker.Time;
        picker.Part = 0;
        picker.TypeDigit(new(Hour + Hour, Minute), Hour);

        await Assert.That(picker.TwelveHours).IsTrue();
        await Assert.That(midnight).StartsWith("12:30");
        await Assert.That(midnight).Contains(picker.Morning);
        await Assert.That(afternoon).Contains(picker.Afternoon);
        await Assert.That(typed!.Value.Hour).IsGreaterThanOrEqualTo(Hour + Hour);
    }

    /// <summary>Verifies that an hour typed into a morning time on the 12 hour clock stays in the morning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwelveHourClock_TypedHourStaysInTheMorning()
    {
        var picker = new TimePicker(new CultureInfo("en-US")) { Time = new TimeOnly(Hour, Minute), Part = 0 };

        picker.TypeDigit(new(Hour, Minute), 1);
        picker.TypeDigit(new(Hour, Minute), 1);

        await Assert.That(picker.Time!.Value.Hour).IsEqualTo(Eleven);
    }
}
