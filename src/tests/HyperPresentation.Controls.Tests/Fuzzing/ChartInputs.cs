// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Generators of chart data shared by the chart fuzz tests.</summary>
internal static class ChartInputs
{
    /// <summary>The most series in a generated chart.</summary>
    internal const int MostSeries = 10;

    /// <summary>The most values in a series.</summary>
    internal const int MostValues = 6;

    /// <summary>The most labels in a chart, and the most characters in a name.</summary>
    internal const int MostLabels = 4;

    /// <summary>Gets a short name or label.</summary>
    internal static Gen<string> Names { get; } = Gen.String[Gen.Char['a', 'z'], 0, MostLabels];

    /// <summary>Gets one series, with values that are sometimes missing, infinite or huge.</summary>
    internal static Gen<ChartSeries> SeriesOf { get; } = Gen.Select(
        Names,
        FuzzValues.Double.Array[0, MostValues],
        static (name, values) => new ChartSeries(name, values));

    /// <summary>Gets a point that may or may not be a value of a chart, including points before the first.</summary>
    internal static Gen<ChartPoint> Points { get; } = Gen.Select(Gen.Int[-1, MostSeries], Gen.Int[-1, MostValues], static (series, index) => new ChartPoint(series, index));
}
