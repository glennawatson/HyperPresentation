// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>Picks round numbers for the steps of a chart's scale.</summary>
internal static class ChartSteps
{
    /// <summary>The largest mantissa that rounds down to 1 when choosing a gap.</summary>
    private const double UpToOne = 1.5;

    /// <summary>The largest mantissa that rounds to 2.</summary>
    private const double UpToTwo = 3;

    /// <summary>The largest mantissa that rounds to 5.</summary>
    private const double UpToFive = 7;

    /// <summary>The mantissa that rounds to 1.</summary>
    private const double One = 1;

    /// <summary>The mantissa that rounds to 2.</summary>
    private const double Two = 2;

    /// <summary>The mantissa that rounds to 5.</summary>
    private const double Five = 5;

    /// <summary>The mantissa that rounds to 10, and the base of the powers a gap is a multiple of.</summary>
    private const double Ten = 10;

    /// <summary>Gets the nearest of 1, 2, 5 and 10 times a power of ten to a gap.</summary>
    /// <param name="gap">The gap wanted; above zero and finite.</param>
    /// <returns>The round gap.</returns>
    internal static double NiceStep(double gap)
    {
        var magnitude = Math.Pow(Ten, Math.Floor(Math.Log10(gap)));
        var round = (gap / magnitude) switch
        {
            <= UpToOne => One,
            <= UpToTwo => Two,
            <= UpToFive => Five,
            _ => Ten,
        };
        return round * magnitude;
    }

    /// <summary>Gets the biggest multiple of a gap that is no bigger than a value, allowing for rounding in the multiplication.</summary>
    /// <param name="value">The value.</param>
    /// <param name="step">The gap.</param>
    /// <returns>The multiple.</returns>
    internal static double RoundDown(double value, double step)
    {
        var rounded = Math.Floor(value / step) * step;
        return rounded > value ? rounded - step : rounded;
    }

    /// <summary>Gets the smallest multiple of a gap that is no smaller than a value, allowing for rounding in the multiplication.</summary>
    /// <param name="value">The value.</param>
    /// <param name="step">The gap.</param>
    /// <returns>The multiple.</returns>
    internal static double RoundUp(double value, double step)
    {
        var rounded = Math.Ceiling(value / step) * step;
        return rounded < value ? rounded + step : rounded;
    }

    /// <summary>Gets a number, or a stand-in when it is not finite.</summary>
    /// <param name="value">The number.</param>
    /// <param name="otherwise">The stand-in.</param>
    /// <returns>The number or the stand-in.</returns>
    internal static double FiniteOr(double value, double otherwise) => double.IsFinite(value) ? value : otherwise;
}
