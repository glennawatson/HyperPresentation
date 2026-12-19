// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Painting;

/// <summary>The values a chart's height spans, and the gap between the grid lines drawn across it.</summary>
/// <param name="Low">The value at the bottom.</param>
/// <param name="High">The value at the top; always above <paramref name="Low"/>.</param>
/// <param name="Step">The gap between grid lines, from <paramref name="Low"/> up.</param>
[DebuggerDisplay("ChartScale: {Low} to {High} by {Step}")]
public readonly record struct ChartScale(double Low, double High, double Step)
{
    /// <summary>How many gaps between grid lines a chart aims for.</summary>
    private const double TargetGaps = 4;

    /// <summary>The most grid lines drawn.</summary>
    private const int MostTicks = 12;

    /// <summary>The range used when there is nothing to span.</summary>
    private const double EmptyHigh = 1;

    /// <summary>The share of the gap a grid line may fall short of the top and still be drawn, for rounding in the gap's multiples.</summary>
    private const double Slack = 1e-9;

    /// <summary>Gets how many grid lines fall within the scale.</summary>
    public int TickCount => (int)Math.Clamp(Math.Floor(((High - Low) / Step) + Slack) + 1, 1, MostTicks);

    /// <summary>Makes a scale that spans exactly the values it is given, as a sparkline does.</summary>
    /// <param name="low">The least value.</param>
    /// <param name="high">The most value.</param>
    /// <returns>The scale.</returns>
    public static ChartScale Exact(double low, double high)
    {
        if (!double.IsFinite(low) || !double.IsFinite(high))
        {
            return new(0, EmptyHigh, EmptyHigh);
        }

        var top = high > low ? high : low + EmptyHigh;
        return Sound(low, top, top - low);
    }

    /// <summary>
    /// Makes a scale for a chart: the limits the caller set, else the data's, widened to round grid lines. A bar or area chart
    /// always reaches zero, since its size shows the value.
    /// </summary>
    /// <param name="dataLow">The least value, or a number that is not finite when there is none.</param>
    /// <param name="dataHigh">The most value, or a number that is not finite when there is none.</param>
    /// <param name="minimum">The least the caller asked for, or NaN to follow the data.</param>
    /// <param name="maximum">The most the caller asked for, or NaN to follow the data.</param>
    /// <param name="fromZero">Whether the scale reaches zero when the data does not.</param>
    /// <returns>The scale.</returns>
    public static ChartScale Of(double dataLow, double dataHigh, double minimum, double maximum, bool fromZero)
    {
        var autoLow = !double.IsFinite(minimum);
        var autoHigh = !double.IsFinite(maximum);
        var low = autoLow ? ChartSteps.FiniteOr(dataLow, 0) : minimum;
        var high = autoHigh ? ChartSteps.FiniteOr(dataHigh, EmptyHigh) : maximum;
        if (fromZero)
        {
            low = autoLow ? Math.Min(low, 0) : low;
            high = autoHigh ? Math.Max(high, 0) : high;
        }

        if (!(high > low))
        {
            high = low + EmptyHigh;
        }

        var step = ChartSteps.NiceStep((high - low) / TargetGaps);
        var roundedLow = autoLow ? ChartSteps.RoundDown(low, step) : low;
        var roundedHigh = autoHigh ? ChartSteps.RoundUp(high, step) : high;
        return Sound(roundedLow, roundedHigh > roundedLow ? roundedHigh : roundedLow + step, step);
    }

    /// <summary>Gets the value of a grid line.</summary>
    /// <param name="tick">The grid line, from 0 at the bottom.</param>
    /// <returns>The value.</returns>
    public double ValueOfTick(int tick) => Low + (tick * Step);

    /// <summary>Gets where a value falls between the bottom and the top of the scale.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The share, from 0 at the bottom to 1 at the top, held to those ends.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double ShareOf(double value) => Math.Clamp((value - Low) / (High - Low), 0, 1);

    /// <summary>Gets a scale, or the unit scale when a limit or the gap overflowed or came out empty, so every later sum stays finite.</summary>
    /// <param name="low">The bottom.</param>
    /// <param name="high">The top.</param>
    /// <param name="step">The gap between grid lines.</param>
    /// <returns>The scale.</returns>
    private static ChartScale Sound(double low, double high, double step) =>
        double.IsFinite(high - low) && high > low && double.IsFinite(step) && step > 0 ? new(low, high, step) : new(0, EmptyHigh, EmptyHigh);
}
