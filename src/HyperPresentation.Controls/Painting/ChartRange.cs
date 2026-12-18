// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>The least and most of a chart's values.</summary>
/// <param name="Low">The least, or NaN when there are no values.</param>
/// <param name="High">The most, or NaN when there are no values.</param>
[DebuggerDisplay("ChartRange: {Low} to {High}")]
public readonly record struct ChartRange(double Low, double High);
