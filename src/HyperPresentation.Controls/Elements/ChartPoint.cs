// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One value of a <see cref="Chart"/>.</summary>
/// <param name="Series">The place of the series, from 0.</param>
/// <param name="Index">The place of the value in the series, from 0.</param>
[DebuggerDisplay("ChartPoint: series {Series}, value {Index}")]
public readonly record struct ChartPoint(int Series, int Index)
{
    /// <summary>Gets the point that stands for no value.</summary>
    public static ChartPoint None => new(-1, -1);

    /// <summary>Gets a value indicating whether this is a value of a series rather than <see cref="None"/>.</summary>
    public bool IsSet => Series >= 0 && Index >= 0;
}
