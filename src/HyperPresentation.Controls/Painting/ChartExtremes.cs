// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>The places of the lowest and highest finite values in a run of a series.</summary>
/// <param name="Lowest">The place of the lowest, or -1 when no value is finite.</param>
/// <param name="Highest">The place of the highest, or -1 when no value is finite.</param>
[DebuggerDisplay("ChartExtremes: lowest {Lowest}, highest {Highest}")]
public readonly record struct ChartExtremes(int Lowest, int Highest);
