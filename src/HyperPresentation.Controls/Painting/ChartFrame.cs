// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Numerics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Painting;

/// <summary>How a chart's values map onto the pixels of its plot.</summary>
/// <param name="Kind">How the chart draws.</param>
/// <param name="Plot">The plot's width and height in pixels.</param>
/// <param name="Scale">The values the plot spans.</param>
/// <param name="Count">How many places the series run along.</param>
/// <param name="Edge">The room kept at either end of a line for its width.</param>
[DebuggerDisplay("ChartFrame: {Kind}, {Plot}, {Count} places")]
public readonly record struct ChartFrame(ChartKind Kind, Vector2 Plot, ChartScale Scale, int Count, double Edge);
