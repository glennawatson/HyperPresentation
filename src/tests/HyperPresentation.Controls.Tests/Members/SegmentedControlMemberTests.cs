// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a segmented control selects one of its segments, and signals only the choices the user makes.</summary>
public sealed class SegmentedControlMemberTests
{
    /// <summary>The most segments the fuzz test makes.</summary>
    private const int MostSegments = 6;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The place of the week segment.</summary>
    private const int WeekPlace = 1;

    /// <summary>The place of the month segment.</summary>
    private const int MonthPlace = 2;

    /// <summary>The first segment's text.</summary>
    private const string Day = "Day";

    /// <summary>The second segment's text.</summary>
    private const string Week = "Week";

    /// <summary>The third segment's text.</summary>
    private const string Month = "Month";

    /// <summary>Verifies that a missing list of items becomes an empty one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_NullBecomesEmpty()
    {
        using var control = new SegmentedControl { Items = [Day, Week] };

        control.Items = null!;

        await Assert.That(control.Items.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that choosing a segment selects it and signals it once, and choosing it again signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheSegmentAndSignalsOnce()
    {
        using var control = new SegmentedControl { Items = [Day, Week, Month] };
        var seen = new List<int>();
        using var watch = control.SelectedIndexChanged.SubscribeSafe(seen.Add);

        control.Choose(WeekPlace);
        control.Choose(WeekPlace);
        control.Choose(MonthPlace);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([WeekPlace, MonthPlace]);
            await Assert.That(control.SelectedIndex).IsEqualTo(MonthPlace);
        }
    }

    /// <summary>Verifies that choosing a place with no segment, or choosing while disabled, changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_PastTheSegmentsOrWhenDisabled_ChangesNothing()
    {
        using var control = new SegmentedControl { Items = [Day, Week] };

        control.Choose(-1);
        control.Choose(MonthPlace);
        control.IsEnabled = false;
        control.Choose(WeekPlace);

        await Assert.That(control.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Verifies that a negative index set from code is held at the first segment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_Negative_IsHeldAtTheFirstSegment()
    {
        using var control = new SegmentedControl { Items = [Day, Week] };

        control.SelectedIndex = -1;

        await Assert.That(control.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Verifies that after any run of choices the selection is never negative and never leaves the segments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_KeepTheSelectionOnASegment()
    {
        var cases = 0;
        Gen.Select(Gen.Int[1, MostSegments], PropertyValues.Int.Array[0, MostSteps]).Sample(
            (count, picks) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var control = new SegmentedControl { Items = Enumerable.Range(0, count).Select(static index => $"Segment {index}").ToArray() };
                foreach (var pick in picks)
                {
                    control.Choose(pick);
                    if (control.SelectedIndex < 0 || control.SelectedIndex >= count)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the selection on a segment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectionOnASegment() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new SegmentedControl { Items = [Day, Week, Month] },
            static control => control.SelectedIndex >= 0 && control.SelectedIndex < control.Items.Count)).IsTrue();
}
