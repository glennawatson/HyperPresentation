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

/// <summary>Checks a date picker signals the days the user chooses, ignores blocked days, and keeps a chosen run in order.</summary>
public sealed class DatePickerMemberTests
{
    /// <summary>The first day number the fuzz test uses, well inside the calendar.</summary>
    private const int FirstDayNumber = 1_000;

    /// <summary>The last day number the fuzz test uses, well inside the calendar.</summary>
    private const int LastDayNumber = 3_000_000;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 12;

    /// <summary>The most days a case blocks.</summary>
    private const int MostBlocked = 6;

    /// <summary>A date in the example tests.</summary>
    private static readonly DateOnly Birthday = new(1990, 6, 21);

    /// <summary>A later date in the example tests.</summary>
    private static readonly DateOnly Holiday = new(1990, 7, 4);

    /// <summary>Verifies that a new picker has no date and shows its placeholder text, which reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoDate_AndThePlaceholderReadsBack()
    {
        using var picker = new DatePicker(CultureInfo.InvariantCulture) { Placeholder = "Pick a day" };

        using (Assert.Multiple())
        {
            await Assert.That(picker.Date).IsNull();
            await Assert.That(picker.Placeholder).IsEqualTo("Pick a day");
        }
    }

    /// <summary>Verifies that choosing a day sets it and signals once, and choosing it again signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SetsTheDayAndSignalsOnce()
    {
        using var picker = new DatePicker(CultureInfo.InvariantCulture);
        var seen = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(seen.Add);

        picker.Choose(Birthday);
        picker.Choose(Birthday);

        using (Assert.Multiple())
        {
            await Assert.That(picker.Date).IsEqualTo(Birthday);
            await Assert.That(seen).IsEquivalentTo([Birthday]);
        }
    }

    /// <summary>Verifies that date set from code signals nothing, and a blocked day cannot be chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Date_SetFromCodeSignalsNothing_AndABlockedDayIsIgnored()
    {
        using var picker = new DatePicker(CultureInfo.InvariantCulture) { BlockedDates = [Holiday] };
        var signals = 0;
        using var watch = picker.DateChanged.SubscribeSafe(_ => signals++);

        picker.Date = Birthday;
        picker.Choose(Holiday);

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(picker.Date).IsEqualTo(Birthday);
        }
    }

    /// <summary>Verifies that a range picker takes a run with its earlier day first, and a single choice as a run of one day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRange_TakesTheRunEarlierDayFirst()
    {
        using var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = true };
        var spans = new List<DateSpan>();
        using var watch = picker.RangeChanged.SubscribeSafe(spans.Add);

        picker.ChooseRange(DateSpan.Between(Holiday, Birthday));
        picker.Choose(Birthday);

        using (Assert.Multiple())
        {
            await Assert.That(spans).IsEquivalentTo([new DateSpan(Birthday, Holiday), new DateSpan(Birthday, Birthday)]);
            await Assert.That(picker.EndDate).IsEqualTo(Birthday);
        }
    }

    /// <summary>Verifies that a picker that is not a range ignores a run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRange_WhenNotARange_IsIgnored()
    {
        using var picker = new DatePicker(CultureInfo.InvariantCulture);

        picker.ChooseRange(new(Birthday, Holiday));

        await Assert.That(picker.Date).IsNull();
    }

    /// <summary>Verifies that after any run of choices, runs, and range settings, a picker holding a run has its start no later than its end, and never lands on a blocked day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_KeepTheRunInOrderAndOffBlockedDays()
    {
        var day = Gen.Int[FirstDayNumber, LastDayNumber].Select(DateOnly.FromDayNumber);
        var step = Gen.Select(Gen.Bool, day, day, static (isRun, first, second) => new Step(isRun, first, second));
        var cases = 0;
        Gen.Select(Gen.Bool, day.Array[0, MostBlocked], step.Array[0, MostSteps]).Sample(
            (isRange, blocked, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var picker = new DatePicker(CultureInfo.InvariantCulture) { IsRange = isRange, BlockedDates = blocked };
                foreach (var step in steps)
                {
                    if (step.IsRun)
                    {
                        picker.ChooseRange(DateSpan.Between(step.First, step.Second));
                    }
                    else
                    {
                        picker.Choose(step.First);
                    }

                    var ordered = !isRange || picker.Date is not { } start || picker.EndDate is not { } end || start <= end;
                    if (!ordered || (picker.Date is { } chosen && blocked.Contains(chosen)))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep a chosen run in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheRunInOrder() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new DatePicker(CultureInfo.InvariantCulture) { IsRange = true, Date = Birthday, EndDate = Holiday },
            static picker => picker.Date is not { } start || picker.EndDate is not { } end || start <= end)).IsTrue();

    /// <summary>One step: a single choice, or a run between two days.</summary>
    /// <param name="IsRun">Whether the step chooses a run.</param>
    /// <param name="First">The day chosen, or one end of the run.</param>
    /// <param name="Second">The other end of the run.</param>
    private sealed record Step(bool IsRun, DateOnly First, DateOnly Second);
}
