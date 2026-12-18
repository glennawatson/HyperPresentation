// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks a chart against any data, settings and input: it draws, and what it chose and lit always names a value it holds.</summary>
public sealed class ChartFuzzTests
{
    /// <summary>The window's width.</summary>
    private const int Wide = 500;

    /// <summary>The window's height.</summary>
    private const int Tall = 300;

    /// <summary>The most series in a case.</summary>
    private const int MostSeries = 4;

    /// <summary>The most values in a series.</summary>
    private const int MostValues = 40;

    /// <summary>The most values in a range case, enough for several vectors and a tail.</summary>
    private const int MostRange = 70;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 12;

    /// <summary>The range of values.</summary>
    private const double Range = 1e6;

    /// <summary>The weight of a value that is not finite against a value that is.</summary>
    private const int Odd = 1;

    /// <summary>The kinds of step a case takes.</summary>
    private enum StepKind
    {
        /// <summary>Press a key.</summary>
        Key = 0,

        /// <summary>Move the pointer.</summary>
        Move = 1,

        /// <summary>Press at a point.</summary>
        Click = 2,

        /// <summary>Choose a value by number.</summary>
        Choose = 3,

        /// <summary>Change the data.</summary>
        Data = 4,

        /// <summary>Draw again.</summary>
        Paint = 5,
    }

    /// <summary>Gets a number that may be any kind of number.</summary>
    private static Gen<double> Numbers { get; } = Gen.Frequency(
        (Odd, Gen.Const(double.NaN)),
        (Odd, Gen.Const(double.PositiveInfinity)),
        (Odd, Gen.Const(double.NegativeInfinity)),
        (FuzzCounts.Common, Gen.Double[-Range, Range]));

    /// <summary>Gets any series.</summary>
    private static Gen<ChartSeries> AnySeries { get; } = Gen.Select(Gen.String[0, MostSeries], Numbers.Array[0, MostValues], static (name, values) => new ChartSeries(name, values));

    /// <summary>Gets one step.</summary>
    private static Gen<ChartStep> Steps { get; } = Gen.Select(
        Gen.Enum<StepKind>(),
        Gen.OneOf(Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.Tab),
        Gen.Int[-MostValues, MostValues],
        Gen.Int[-Wide, Wide + Wide],
        AnySeries.Array[0, MostSeries],
        static (kind, key, number, at, series) => new ChartStep(kind, key, number, at, series));

    /// <summary>Verifies any series and steps keep what a chart chose and lit within its data, and its summary and read-outs never fail.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDataAndInput_KeepTheChosenValueWithinTheData()
    {
        var cases = 0;
        Gen.Select(AnySeries.Array[0, MostSeries], Gen.Enum<ChartKind>(), Numbers, Numbers, Steps.Array[0, MostSteps]).Sample(
            (series, kind, minimum, maximum, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                return Holds(series, kind, minimum, maximum, steps);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the range of any values, however many, is the least and most of their finite values, whichever way they are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_WidenToTheirFiniteLeastAndMost()
    {
        var cases = 0;
        Numbers.Array[0, MostRange].Sample(
            values =>
            {
                _ = Interlocked.Increment(ref cases);
                var low = double.PositiveInfinity;
                var high = double.NegativeInfinity;
                foreach (var value in values.Where(double.IsFinite))
                {
                    low = Math.Min(low, value);
                    high = Math.Max(high, value);
                }

                var wide = ChartGeometry.RangeOf([new(string.Empty, values)]);
                var listed = ChartGeometry.RangeOf([new(string.Empty, new ReadOnlyCollection<double>(values))]);
                return low <= high ? wide == new ChartRange(low, high) && listed == wide : double.IsNaN(wide.Low) && double.IsNaN(listed.High);
            },
            iter: FuzzCounts.Common);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Runs one case.</summary>
    /// <param name="series">The series.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="minimum">The bottom limit.</param>
    /// <param name="maximum">The top limit.</param>
    /// <param name="steps">The steps.</param>
    /// <returns>Whether the chart stayed within its data.</returns>
    private static bool Holds(ChartSeries[] series, ChartKind kind, double minimum, double maximum, ChartStep[] steps)
    {
        using var chart = new Chart { Series = series, Kind = kind, Minimum = minimum, Maximum = maximum, Width = Wide, Height = Tall };
        using var root = new Column();
        root.Add(chart);
        using var driver = new ElementDriver(root, Wide, Tall);
        driver.Host.Focus(chart);
        foreach (var step in steps)
        {
            Take(driver, chart, step);
            if (!Within(chart, chart.Selected) || !Within(chart, chart.HoverPoint) || chart.Summary.Length == 0)
            {
                return false;
            }
        }

        driver.Paint();
        return Within(chart, chart.Selected);
    }

    /// <summary>Takes one step.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="step">The step.</param>
    private static void Take(ElementDriver driver, Chart chart, ChartStep step)
    {
        switch (step.Kind)
        {
            case StepKind.Key:
            {
                _ = driver.Key(step.Key);
                break;
            }

            case StepKind.Move:
            {
                _ = driver.Move(step.At, step.Number + Tall);
                break;
            }

            case StepKind.Click:
            {
                driver.ClickAt(step.At, step.Number + Tall);
                break;
            }

            case StepKind.Choose:
            {
                chart.Choose(step.Number, step.At % MostValues);
                break;
            }

            case StepKind.Data:
            {
                chart.Series = step.Series;
                break;
            }

            default:
            {
                driver.Paint();
                break;
            }
        }
    }

    /// <summary>Gets whether a point is none, or a value the chart holds.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when it is none or held.</returns>
    private static bool Within(Chart chart, ChartPoint point) => !point.IsSet || ((uint)point.Series < (uint)chart.Series.Count && (uint)point.Index < (uint)chart.PointCount);

    /// <summary>One step of a case.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Key">The key for a key step.</param>
    /// <param name="Number">A number the step uses.</param>
    /// <param name="At">A place the step uses.</param>
    /// <param name="Series">The data for a data step.</param>
    private sealed record ChartStep(StepKind Kind, Key Key, int Number, int At, ChartSeries[] Series);
}
