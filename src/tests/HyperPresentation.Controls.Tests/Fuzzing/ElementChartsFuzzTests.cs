// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that measure, draw, key, hover, press and describe the charts and sparklines.</summary>
public sealed class ElementChartsFuzzTests
{
    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 12;

    /// <summary>The width of the window.</summary>
    private const int Width = 240;

    /// <summary>The height of the window.</summary>
    private const int Height = 160;

    /// <summary>The kinds of step in a session.</summary>
    private enum ChartAction
    {
        /// <summary>A key goes to the chart.</summary>
        Key = 0,

        /// <summary>The pointer moves over the chart.</summary>
        Hover = 1,

        /// <summary>The pointer is pressed on the chart.</summary>
        Click = 2,

        /// <summary>The pointer leaves.</summary>
        Leave = 3,

        /// <summary>The chart is drawn again.</summary>
        Draw = 4,

        /// <summary>The chart is switched on or off.</summary>
        Toggle = 5,
    }

    /// <summary>Gets one step with a place that is inside the window, outside it, or not a number.</summary>
    private static Gen<ChartStep> Steps { get; } = Gen.Select(
        Gen.Enum<ChartAction>(),
        FuzzInputs.Key,
        FuzzValues.Double,
        FuzzValues.Double,
        Gen.Double[0, Width],
        Gen.Double[0, Height],
        Gen.Bool,
        static (action, key, wildX, wildY, nearX, nearY, near) => new ChartStep(action, key, near ? nearX : wildX, near ? nearY : wildY));

    /// <summary>Verifies that after any keys, hovers, presses and draws, the chosen and hovered points are none or inside the chart, and the chart is always named and described.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_KeepsTheChosenAndHoveredPointsInsideTheChart()
    {
        var checkedCases = 0;
        Gen.Select(ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries], ChartInputs.Names.Array[0, ChartInputs.MostLabels], Gen.Enum<ChartKind>(), Steps.Array[1, MostSteps]).Sample(
            (series, labels, kind, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var chart = new Chart { Series = series, Labels = labels, Kind = kind, Title = "Chart" };
                using var driver = new ElementDriver(chart, Width, Height);
                driver.Paint();
                foreach (var step in steps)
                {
                    if (!Act(driver, chart, step) || !Sound(chart))
                    {
                        return false;
                    }
                }

                return ElementCharts.NameOf(chart) is { Length: > 0 } && ElementCharts.RoleOf(chart) == AccessibleRole.Image;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that only a chart that is on and holds points takes a navigation key, and that it then chooses a point inside the chart.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Key_AnyChartAndKey_IsTakenOnlyToMoveWithinTheChart()
    {
        var checkedCases = 0;
        Gen.Select(ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries], FuzzInputs.Key, Gen.Bool, ChartInputs.Points).Sample(
            (series, key, enabled, first) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var chart = new Chart { Series = series, IsEnabled = enabled };
                chart.Choose(first.Series, first.Index);
                var navigation = key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End;
                var taken = ElementCharts.Key(chart, key);
                var holds = chart.PointCount > 0 && series.Length > 0;
                return taken == (enabled && holds && navigation) && (!taken || chart.Holds(chart.Selected)) && !ElementCharts.Key(new Label(), key);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that sparklines and other elements are measured, drawn and described as they should, and that a sparkline of any numbers draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Sparkline_AnyValues_IsMeasuredDrawnAndDescribed()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double.Array[0, ChartInputs.MostValues], Gen.Enum<ChartKind>(), Gen.Bool).Sample(
            (values, kind, disabled) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var spark = new Sparkline { Values = values, Kind = kind };
                using var driver = new ElementDriver(spark, Width, Height);
                var look = driver.Host.Look;
                var size = ElementCharts.Measure(look, spark);
                using var pass = driver.Frame.Backend.BeginFrame();
                var drawn = ElementCharts.Draw(pass, look, spark, disabled ? ControlState.Disabled : ControlState.None);
                var label = new Label();
                return drawn
                    && size is { Width: >= 0, Height: >= 0 }
                    && ElementCharts.RoleOf(spark) == AccessibleRole.Image
                    && ElementCharts.NameOf(spark) == spark.Summary
                    && ElementCharts.ValueOf(spark) is null
                    && ElementCharts.Measure(look, label) is null
                    && !ElementCharts.Draw(pass, look, label, ControlState.None)
                    && ElementCharts.RoleOf(label) is null
                    && ElementCharts.NameOf(label) is null
                    && ElementCharts.ValueOf(label) is null
                    && !ElementCharts.Hover(label, 0, 0)
                    && !ElementCharts.Click(label, 0, 0);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step to the chart.</summary>
    /// <param name="driver">The driver of the chart's window.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="false"/> when a rule of the step broke.</returns>
    private static bool Act(ElementDriver driver, Chart chart, ChartStep step)
    {
        switch (step.Action)
        {
            case ChartAction.Key:
            {
                _ = ElementCharts.Key(chart, step.Key);
                return true;
            }

            case ChartAction.Hover:
            {
                var changed = ElementCharts.Hover(chart, step.X, step.Y);
                return changed || !ElementCharts.Hover(chart, step.X, step.Y);
            }

            case ChartAction.Click:
            {
                return ElementCharts.Click(chart, step.X, step.Y);
            }

            case ChartAction.Leave:
            {
                ElementCharts.Leave(chart);
                return !chart.HoverPoint.IsSet;
            }

            case ChartAction.Draw:
            {
                driver.Paint();
                return true;
            }

            default:
            {
                chart.IsEnabled = !chart.IsEnabled;
                return true;
            }
        }
    }

    /// <summary>Checks the chosen and hovered points are none or inside the chart.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Sound(Chart chart) =>
        (!chart.Selected.IsSet || chart.Holds(chart.Selected)) && (!chart.HoverPoint.IsSet || chart.Holds(chart.HoverPoint));

    /// <summary>One step of a session.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Key">The key, for a key step.</param>
    /// <param name="X">The pointer's x.</param>
    /// <param name="Y">The pointer's y.</param>
    private sealed record ChartStep(ChartAction Action, Key Key, double X, double Y);
}
