// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the chart layout against a layout made fresh, after any change of the chart, and that an unchanged chart is not laid out again.</summary>
public sealed class ChartLayoutFuzzTests
{
    /// <summary>The side of the frame the look is made on.</summary>
    private const int Side = 8;

    /// <summary>Gets a chart's settings: its series and labels, kind, and the least and most of its scale.</summary>
    private static Gen<ChartCase> Cases { get; } = Gen.Select(
        ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries],
        ChartInputs.Names.Array[0, ChartInputs.MostLabels],
        Gen.Enum<ChartKind>(),
        FuzzValues.Double,
        FuzzValues.Double,
        static (series, labels, kind, minimum, maximum) => new ChartCase(series, labels, kind, minimum, maximum));

    /// <summary>Verifies the layout lists a label and width for each tick, widest is the widest of them, and a layout kept across changes equals one made fresh.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Update_AnyChartAfterAnyChange_EqualsALayoutMadeFresh()
    {
        var checkedCases = 0;
        Gen.Select(Cases, Cases).Sample(
            (first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                var look = TestLook.For(frame.Shapes);
                var chart = Make(first);
                var kept = new ChartLayout();
                kept.Update(chart, look);
                var again = kept.YLabels;
                kept.Update(chart, look);
                var unchanged = ReferenceEquals(again, kept.YLabels) && kept.Version == chart.Version;
                Apply(chart, second);
                kept.Update(chart, look);
                var fresh = new ChartLayout();
                fresh.Update(chart, look);
                return unchanged && Agree(kept, fresh, chart) && Sound(kept);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a missing chart or look is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_MissingChartOrLook_IsRefused()
    {
        using var frame = new CpuFrame(Side, Side);
        var layout = new ChartLayout();

        using (Assert.Multiple())
        {
            await Assert.That(() => layout.Update(null!, TestLook.For(frame.Shapes))).Throws<ArgumentNullException>();
            await Assert.That(() => layout.Update(new(), null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Makes a chart from a case.</summary>
    /// <param name="chartCase">The case.</param>
    /// <returns>The chart.</returns>
    private static Chart Make(ChartCase chartCase)
    {
        var chart = new Chart();
        Apply(chart, chartCase);
        return chart;
    }

    /// <summary>Gives a chart the settings of a case.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="chartCase">The case.</param>
    private static void Apply(Chart chart, ChartCase chartCase)
    {
        chart.Series = chartCase.Series;
        chart.Labels = chartCase.Labels;
        chart.Kind = chartCase.Kind;
        chart.Minimum = chartCase.Minimum;
        chart.Maximum = chartCase.Maximum;
    }

    /// <summary>Checks two layouts hold the same labels, widths and scale, and are for the chart's version.</summary>
    /// <param name="kept">The layout that was updated step by step.</param>
    /// <param name="fresh">The layout made fresh.</param>
    /// <param name="chart">The chart.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Agree(ChartLayout kept, ChartLayout fresh, Chart chart) =>
        kept.Version == chart.Version
        && kept.Scale == fresh.Scale
        && kept.YLabels.AsSpan().SequenceEqual(fresh.YLabels)
        && kept.YWidths.AsSpan().SequenceEqual(fresh.YWidths)
        && FuzzNumbers.Near(kept.YWidest, fresh.YWidest)
        && FuzzNumbers.Near(kept.XWidest, fresh.XWidest);

    /// <summary>Checks the layout has a label and width for each tick of its scale, and its widest is the widest of the widths.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Sound(ChartLayout layout)
    {
        var widest = layout.YWidths.Length == 0 ? 0 : layout.YWidths.Max();
        return layout.YLabels.Length == layout.Scale.TickCount && layout.YWidths.Length == layout.YLabels.Length && FuzzNumbers.Near(layout.YWidest, widest);
    }

    /// <summary>The settings of a chart.</summary>
    /// <param name="Series">The series.</param>
    /// <param name="Labels">The labels.</param>
    /// <param name="Kind">The kind.</param>
    /// <param name="Minimum">The least of the scale.</param>
    /// <param name="Maximum">The most of the scale.</param>
    private sealed record ChartCase(ChartSeries[] Series, string[] Labels, ChartKind Kind, double Minimum, double Maximum);
}
