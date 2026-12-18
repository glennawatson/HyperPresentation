// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>How a <see cref="Chart"/> or <see cref="Sparkline"/> draws its values.</summary>
public enum ChartKind
{
    /// <summary>A line through the values.</summary>
    Line = 0,

    /// <summary>A line through the values with the space below it filled.</summary>
    Area = 1,

    /// <summary>A bar for each value, up from zero.</summary>
    Bar = 2,
}
