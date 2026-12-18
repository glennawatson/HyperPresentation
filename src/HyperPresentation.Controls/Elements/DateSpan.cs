// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A run of days a user chose on a calendar, both ends included.</summary>
/// <param name="Start">The first day.</param>
/// <param name="End">The last day, never before <paramref name="Start"/> when a calendar made the span.</param>
[DebuggerDisplay("{Start} to {End}")]
public readonly record struct DateSpan(DateOnly Start, DateOnly End)
{
    /// <summary>Makes a span from two days given in either order.</summary>
    /// <param name="first">One end.</param>
    /// <param name="second">The other end.</param>
    /// <returns>The span, earlier day first.</returns>
    public static DateSpan Between(DateOnly first, DateOnly second) => first <= second ? new(first, second) : new(second, first);

    /// <summary>Gets whether a day is in the span, ends included.</summary>
    /// <param name="date">The day.</param>
    /// <returns><see langword="true"/> when the day is in the span.</returns>
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}
