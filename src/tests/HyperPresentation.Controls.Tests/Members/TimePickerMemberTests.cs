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

/// <summary>Checks a time picker steps round the clock, writes the time the way its culture does, and keeps typed digits in range.</summary>
public sealed class TimePickerMemberTests
{
    /// <summary>The minutes in an hour.</summary>
    private const int MinutesInHour = 60;

    /// <summary>The minutes in a day.</summary>
    private const int MinutesInDay = 1_440;

    /// <summary>The most minutes a step may be.</summary>
    private const int LargestStep = 30;

    /// <summary>The largest number of steps taken either way in the fuzz tests.</summary>
    private const int MostSteps = 100;

    /// <summary>The most digits typed in one fuzz case.</summary>
    private const int MostDigits = 8;

    /// <summary>The hours in half a day.</summary>
    private const int HoursInHalfDay = 12;

    /// <summary>The last hour of the day.</summary>
    private const int LastHour = 23;

    /// <summary>The hour of the time in the example tests.</summary>
    private const int Afternoon = 14;

    /// <summary>The minute of the time in the example tests.</summary>
    private const int HalfPast = 30;

    /// <summary>The number of minutes the example step is.</summary>
    private const int QuarterHour = 15;

    /// <summary>The German culture, which keeps a 24 hour clock.</summary>
    private const string German = "de-DE";

    /// <summary>The American culture, which keeps a 12 hour clock.</summary>
    private const string American = "en-US";

    /// <summary>Verifies that a new picker has no time and shows dashes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTimeAndShowsDashes()
    {
        using var picker = new TimePicker(CultureInfo.GetCultureInfo(German));

        using (Assert.Multiple())
        {
            await Assert.That(picker.Time).IsNull();
            await Assert.That(picker.Shown).IsEqualTo("--:--");
        }
    }

    /// <summary>Verifies that the time is written the way the culture's clock writes it.</summary>
    /// <param name="culture">The culture.</param>
    /// <param name="expected">The text expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(German, "14:30")]
    [Arguments(American, "2:30 PM")]
    public async Task Shown_IsWrittenTheWayTheCultureWritesIt(string culture, string expected)
    {
        using var picker = new TimePicker(CultureInfo.GetCultureInfo(culture)) { Time = new(Afternoon, HalfPast) };

        await Assert.That(picker.Shown).IsEqualTo(expected);
    }

    /// <summary>Verifies that a step of minutes is held from one to thirty.</summary>
    /// <param name="asked">The step asked for.</param>
    /// <param name="expected">The step kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, 1)]
    [Arguments(0, 1)]
    [Arguments(QuarterHour, QuarterHour)]
    [Arguments(LargestStep, LargestStep)]
    [Arguments(LargestStep + 1, LargestStep)]
    public async Task MinuteStep_IsHeldFromOneToThirty(int asked, int expected)
    {
        using var picker = new TimePicker(CultureInfo.InvariantCulture) { MinuteStep = asked };

        await Assert.That(picker.MinuteStep).IsEqualTo(expected);
    }

    /// <summary>Verifies that stepping the hours past midnight wraps round, and stepping signals each new time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_PastMidnight_WrapsRound()
    {
        using var picker = new TimePicker(CultureInfo.GetCultureInfo(German)) { Time = new(LastHour, 0) };
        var seen = new List<TimeOnly>();
        using var watch = picker.TimeChanged.SubscribeSafe(seen.Add);

        picker.Step(default, 1);

        await Assert.That(seen).IsEquivalentTo([new TimeOnly(0, 0)]);
    }

    /// <summary>Verifies that after any run of choices and steps on either part, the time is the minutes of the day moved by hours or by the minute step, wrapping round.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_MoveTheTimeRoundTheClock()
    {
        var cases = 0;
        Gen.Select(Gen.Int[0, MinutesInDay - 1], Gen.Int[1, LargestStep], Gen.Bool, Gen.Int[-MostSteps, MostSteps]).Sample(
            (start, minuteStep, hours, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var picker = new TimePicker(CultureInfo.InvariantCulture) { MinuteStep = minuteStep, Part = hours ? 0 : 1 };
                picker.Time = new(start / MinutesInHour, start % MinutesInHour);
                picker.Step(default, steps);
                var moved = ((((start + (steps * (hours ? MinutesInHour : minuteStep))) % MinutesInDay) + MinutesInDay) % MinutesInDay);
                return picker.Time == new TimeOnly(moved / MinutesInHour, moved % MinutesInHour);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any digits typed, in either culture, the picker is on the hours or the minutes and shows the time it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDigits_KeepThePartAndShownTextInStep()
    {
        var cases = 0;
        Gen.Select(Gen.Bool, Gen.Int[0, 9].Array[0, MostDigits]).Sample(
            (american, digits) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var picker = new TimePicker(CultureInfo.GetCultureInfo(american ? American : German));
                foreach (var digit in digits)
                {
                    picker.TypeDigit(new(Afternoon, HalfPast), digit);
                    if ((picker.Part != 0 && picker.Part != 1) || picker.Typed < 0 || picker.Time is not { } time || picker.Shown != Written(picker, time))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the picker on the hours or the minutes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsThePartOnTheHoursOrMinutes() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new TimePicker(CultureInfo.GetCultureInfo(German)) { Time = new(Afternoon, HalfPast) },
            static picker => picker.Part is 0 or 1 && picker.Typed >= 0)).IsTrue();

    /// <summary>Writes a time the way the picker's clock should: two digits each on a 24 hour clock, or 1 to 12 with a mark on a 12 hour one.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="time">The time.</param>
    /// <returns>The text.</returns>
    private static string Written(TimePicker picker, TimeOnly time)
    {
        if (!picker.TwelveHours)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{time.Hour:00}:{time.Minute:00}");
        }

        var hour = time.Hour % HoursInHalfDay == 0 ? HoursInHalfDay : time.Hour % HoursInHalfDay;
        return string.Create(CultureInfo.InvariantCulture, $"{hour}:{time.Minute:00} {(time.Hour < HoursInHalfDay ? picker.Morning : picker.Afternoon)}");
    }
}
