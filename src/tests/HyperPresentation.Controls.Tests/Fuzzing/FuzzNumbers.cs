// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Compares the numbers fuzz tests produce, where floating point rounding must not decide a verdict.</summary>
internal static class FuzzNumbers
{
    /// <summary>The distance below which two numbers count as the same.</summary>
    internal const double Tolerance = 1e-9;

    /// <summary>Gets whether two numbers are within a distance of each other.</summary>
    /// <param name="left">The first number.</param>
    /// <param name="right">The second number.</param>
    /// <param name="within">The largest distance that still counts as the same.</param>
    /// <returns><see langword="true"/> when they are no further apart than <paramref name="within"/>.</returns>
    internal static bool Near(double left, double right, double within) => Math.Abs(left - right) <= within;

    /// <summary>Gets whether two numbers are within <see cref="Tolerance"/> of each other.</summary>
    /// <param name="left">The first number.</param>
    /// <param name="right">The second number.</param>
    /// <returns><see langword="true"/> when they are the same to within rounding.</returns>
    internal static bool Near(double left, double right) => Near(left, right, Tolerance);

    /// <summary>Gets whether two single precision numbers are the same, treating any two NaNs as the same.</summary>
    /// <param name="left">The first number.</param>
    /// <param name="right">The second number.</param>
    /// <returns><see langword="true"/> when they hold the same value.</returns>
    internal static bool Same(float left, float right) => float.IsNaN(left) ? float.IsNaN(right) : left.CompareTo(right) == 0;
}
