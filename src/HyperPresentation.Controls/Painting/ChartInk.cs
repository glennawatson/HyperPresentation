// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a chart's picture is drawn from.</summary>
/// <param name="Series">The series.</param>
/// <param name="Kind">How they are drawn.</param>
/// <param name="Scale">The values the picture spans.</param>
/// <param name="PointCount">How many places the series run along.</param>
/// <param name="Look">The look the colours come from.</param>
/// <param name="HasGrid">Whether grid lines are drawn behind the values.</param>
/// <param name="Faded">Whether the colours fade, as a disabled chart's do.</param>
/// <param name="Path">The path to draw with, cleared before each use.</param>
[DebuggerDisplay("ChartInk: {Kind}, {Series.Count} series")]
public readonly record struct ChartInk(
    IReadOnlyList<ChartSeries> Series,
    ChartKind Kind,
    ChartScale Scale,
    int PointCount,
    ControlLook Look,
    bool HasGrid,
    bool Faded,
    ImagePath Path);
