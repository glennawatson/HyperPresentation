// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Edge-heavy generators of the numbers and dates the controls' fuzz tests share.</summary>
internal static class PropertyValues
{
    /// <summary>Gets edge doubles, including the values arithmetic gets wrong.</summary>
    internal static Gen<double> Double => FuzzValues.Double;

    /// <summary>Gets edge integers, including the extremes and negative indexes.</summary>
    internal static Gen<int> Int => FuzzValues.Int;

    /// <summary>Gets dates across the calendar, including its ends.</summary>
    internal static Gen<DateOnly> Dates { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, DateOnly.MaxValue.DayNumber].Select(DateOnly.FromDayNumber)),
        (FuzzCounts.Rare, Gen.OneOf(DateOnly.MinValue, DateOnly.MaxValue)));
}
