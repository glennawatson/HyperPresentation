// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Turns a calendar's pages by clicking it and walks breadcrumbs with any keys.</summary>
public sealed class CalendarAndCrumbFuzzTests
{
    /// <summary>The most clicks or keys in one run.</summary>
    private const int MostSteps = 12;

    /// <summary>The most crumbs.</summary>
    private const int MostCrumbs = 4;

    /// <summary>The places clicked: the two page-turn buttons and somewhere off the calendar.</summary>
    private const int Places = 3;

    /// <summary>The month the calendar starts on.</summary>
    private const string Start = "2026-06-15";

    /// <summary>The keys pressed.</summary>
    private static readonly Key[] Keys = [Key.Enter, Key.Space, Key.Left, Key.Right, Key.Home, Key.End, Key.A];

    /// <summary>Verifies clicking the page-turn buttons moves a month back or on, and clicking off the calendar moves nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPageTurns_MoveAMonthAtATime()
    {
        var checkedCases = 0;
        Gen.Int[0, Places - 1].Array[1, MostSteps].Sample(
            clicks =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var calendar = new CalendarView(CultureInfo.InvariantCulture);
                calendar.MoveTo(DateOnly.ParseExact(Start, "O", CultureInfo.InvariantCulture));
                var column = new Column();
                column.Add(calendar);
                using var driver = new ElementDriver(column);
                var bounds = calendar.Bounds;
                var previous = CalendarPainter.PreviousBounds(driver.Host.Look, bounds);
                var next = CalendarPainter.NextBounds(driver.Host.Look, bounds);
                var expected = calendar.Current;
                foreach (var place in (int[])[0, 1, .. clicks])
                {
                    var (x, y) = place switch
                    {
                        0 => (previous.X + 1, previous.Y + 1),
                        1 => (next.X + 1, next.Y + 1),
                        _ => (bounds.X - 1, bounds.Y - 1),
                    };
                    ElementDates.Click(driver.Host, calendar, x, y);
                    var by = place switch
                    {
                        0 => -1,
                        1 => 1,
                        _ => 0,
                    };
                    expected = expected.AddMonths(by);
                    if (calendar.Current != expected)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies keys on breadcrumbs are used only when there is somewhere to go, and Enter and Space go there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeysOnCrumbs_AreUsedOnlyWithSomewhereToGo()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostCrumbs], Gen.Int[0, Keys.Length - 1].Array[1, MostSteps]).Sample(
            (count, pressed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var crumbs = new Breadcrumb { Items = [.. Enumerable.Range(0, count).Select(static item => item.ToString(CultureInfo.InvariantCulture))] };
                foreach (var key in (int[])[0, 1, .. pressed])
                {
                    var used = ElementBreadcrumbs.Key(crumbs, Keys[key]);
                    if (used != (count > 1 && Keys[key] != Key.A))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
