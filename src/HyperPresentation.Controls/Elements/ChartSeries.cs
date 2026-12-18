// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One run of values on a <see cref="Chart"/>. The chart reads the values where they are, so a caller keeps them in an array it owns.</summary>
/// <param name="Name">What the values are, spoken by screen readers and shown in a point's read-out.</param>
/// <param name="Values">The values, one for each place along the chart. A value that is not a finite number is skipped.</param>
[DebuggerDisplay("ChartSeries: {Name}, {Values.Count} values")]
public sealed record ChartSeries(string Name, IReadOnlyList<double> Values);
