// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a chart holds only the points its series have, signals the points the user chooses, and keeps its version moving with its data.</summary>
public sealed class ChartMemberTests
{
    /// <summary>The most series the fuzz test makes.</summary>
    private const int MostSeries = 3;

    /// <summary>The most values in a series in the fuzz test.</summary>
    private const int MostValues = 5;

    /// <summary>The most choices in one fuzz case.</summary>
    private const int MostChoices = 12;

    /// <summary>The largest size of a value in the fuzz test.</summary>
    private const double ValueReach = 1_000;

    /// <summary>The place of the second series.</summary>
    private const int SecondSeries = 1;

    /// <summary>The place of the third value.</summary>
    private const int ThirdValue = 2;

    /// <summary>The name of the first example series.</summary>
    private const string Sales = "Sales";

    /// <summary>The name of the second example series.</summary>
    private const string Costs = "Costs";

    /// <summary>Verifies that a new chart has no series and so no points.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoSeriesAndNoPoints()
    {
        using var chart = new Chart();

        using (Assert.Multiple())
        {
            await Assert.That(chart.Series.Count).IsEqualTo(0);
            await Assert.That(chart.PointCount).IsEqualTo(0);
            await Assert.That(chart.Selected).IsEqualTo(ChartPoint.None);
            await Assert.That(chart.Holds(new(0, 0))).IsFalse();
        }
    }

    /// <summary>Verifies that the chart's places run along its longest series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointCount_IsTheLengthOfTheLongestSeries()
    {
        using var chart = new Chart { Series = [new(Sales, Pair()), new(Costs, Triple())] };

        await Assert.That(chart.PointCount).IsEqualTo(Triple().Length);
    }

    /// <summary>Verifies that choosing a point it holds selects it and signals once, and a point it does not hold is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsAHeldPointAndSignalsOnce()
    {
        using var chart = new Chart { Series = [new(Sales, Triple()), new(Costs, Triple())] };
        var seen = new List<ChartPoint>();
        using var watch = chart.PointChosen.SubscribeSafe(seen.Add);

        chart.Choose(SecondSeries, ThirdValue);
        chart.Choose(SecondSeries, ThirdValue);
        chart.Choose(SecondSeries + 1, 0);
        chart.Choose(0, ThirdValue + 1);
        chart.Choose(-1, 0);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([new ChartPoint(SecondSeries, ThirdValue)]);
            await Assert.That(chart.Selected).IsEqualTo(seen[0]);
        }
    }

    /// <summary>Verifies that changing the data moves the version, and a refresh after values change in place does too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Version_MovesWhenTheDataChanges()
    {
        using var chart = new Chart();
        var empty = chart.Version;

        chart.Series = [new(Sales, Pair())];
        var withData = chart.Version;
        chart.Refresh();

        using (Assert.Multiple())
        {
            await Assert.That(withData).IsGreaterThan(empty);
            await Assert.That(chart.Version).IsGreaterThan(withData);
        }
    }

    /// <summary>Verifies that for any series and any choices, the selected point is the last held point chosen, and the chart signals each new one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_SelectOnlyHeldPoints()
    {
        var values = Gen.Double[-ValueReach, ValueReach].Array[0, MostValues];
        var point = Gen.Select(PropertyValues.Int, PropertyValues.Int, static (series, index) => new ChartPoint(series, index));
        var cases = 0;
        Gen.Select(values.Array[0, MostSeries], point.Array[0, MostChoices]).Sample(
            (series, choices) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var chart = new Chart { Series = series.Select(static (list, place) => new ChartSeries($"Series {place}", list)).ToArray() };
                var signals = 0;
                using var watch = chart.PointChosen.SubscribeSafe(_ => signals++);
                var longest = series.Length == 0 ? 0 : series.Max(static list => list.Length);
                var expected = ChartPoint.None;
                var expectedSignals = 0;
                foreach (var choice in choices)
                {
                    chart.Choose(choice.Series, choice.Index);
                    var held = choice.Series >= 0 && choice.Series < series.Length && choice.Index >= 0 && choice.Index < longest;
                    if (!held || choice == expected)
                    {
                        continue;
                    }

                    expected = choice;
                    expectedSignals++;
                }

                return chart.Selected == expected && signals == expectedSignals;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the selected point on a point the chart holds, or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSelectedPointOnAHeldPointOrNone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Chart { Series = [new(Sales, Triple()), new(Costs, Triple())] },
            static chart => chart.Selected == ChartPoint.None || chart.Holds(chart.Selected))).IsTrue();

    /// <summary>Makes a short run of values.</summary>
    /// <returns>The values.</returns>
    private static double[] Pair() => [1, -1];

    /// <summary>Makes a longer run of values.</summary>
    /// <returns>The values.</returns>
    private static double[] Triple() => [1, 0, -1];
}
