// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a chart's scale spans its data with round grid lines, keeps what the caller set, and never yields an unusable range.</summary>
public sealed class ChartScaleTests
{
    /// <summary>A least data value.</summary>
    private const double DataLow = 3;

    /// <summary>A most data value.</summary>
    private const double DataHigh = 97;

    /// <summary>A scale's top for that data.</summary>
    private const double RoundTop = 100;

    /// <summary>The gap between grid lines for that data.</summary>
    private const double RoundStep = 20;

    /// <summary>The grid lines for that data: 0, 20, 40, 60, 80 and 100.</summary>
    private const int RoundTicks = 6;

    /// <summary>A value that overflows when two of them are subtracted.</summary>
    private const double Huge = 1.7e308;

    /// <summary>The most grid lines drawn.</summary>
    private const int MostTicks = 12;

    /// <summary>The widest finite values a sample uses.</summary>
    private const double Wide = 1e300;

    /// <summary>A bottom for the data that rounds to a tenth.</summary>
    private const double Half = 0.5;

    /// <summary>A top that is one unit of rounding above nine tenths.</summary>
    private const double JustOverNinetenths = 0.9000000000000001;

    /// <summary>A value that, divided into tenths and multiplied back, comes out a little above itself.</summary>
    private const double OneAndSeven = 1.7;

    /// <summary>A tenth, the gap between grid lines for data that spans four tenths.</summary>
    private const double Tenth = 0.1;

    /// <summary>The range of ordinary data in a sample.</summary>
    private const double Ordinary = 1e6;

    /// <summary>Checks automatic limits widen the data to round grid lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_FollowingTheData_WidensToRoundGridLines()
    {
        var scale = ChartScale.Of(DataLow, DataHigh, double.NaN, double.NaN, false);

        await Assert.That(scale.Low).IsEqualTo(0);
        await Assert.That(scale.High).IsEqualTo(RoundTop);
        await Assert.That(scale.Step).IsEqualTo(RoundStep);
        await Assert.That(scale.TickCount).IsEqualTo(RoundTicks);
        await Assert.That(scale.ValueOfTick(1)).IsEqualTo(RoundStep);
    }

    /// <summary>Checks limits the caller set are kept as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_WithLimitsSet_KeepsThem()
    {
        var scale = ChartScale.Of(DataLow, DataHigh, DataLow, DataHigh, false);

        await Assert.That(scale.Low).IsEqualTo(DataLow);
        await Assert.That(scale.High).IsEqualTo(DataHigh);
    }

    /// <summary>Checks a bar or area chart reaches zero when its data is all above it, but not when the caller set the bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_FromZero_ReachesZeroUnlessSet()
    {
        var reached = ChartScale.Of(DataLow, DataHigh, double.NaN, double.NaN, true);
        var below = ChartScale.Of(-DataHigh, -DataLow, double.NaN, double.NaN, true);
        var set = ChartScale.Of(DataLow, DataHigh, DataLow, double.NaN, true);

        await Assert.That(reached.Low).IsEqualTo(0);
        await Assert.That(below.High).IsEqualTo(0);
        await Assert.That(set.Low).IsEqualTo(DataLow);
    }

    /// <summary>Checks no data, equal data and a limit set below the other still give a usable range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_WithNothingToSpan_GivesARange()
    {
        var none = ChartScale.Of(double.NaN, double.NaN, double.NaN, double.NaN, false);
        var equal = ChartScale.Of(DataLow, DataLow, double.NaN, double.NaN, false);
        var inverted = ChartScale.Of(DataLow, DataHigh, DataHigh, DataLow, false);

        await Assert.That(none.High).IsGreaterThan(none.Low);
        await Assert.That(equal.High).IsGreaterThan(equal.Low);
        await Assert.That(equal.Low).IsLessThanOrEqualTo(DataLow);
        await Assert.That(inverted.High).IsGreaterThan(inverted.Low);
    }

    /// <summary>Checks values too big to subtract give the unit scale instead of an infinite one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_WithOverflowingLimits_GivesTheUnitScale()
    {
        var scale = ChartScale.Of(-Huge, Huge, double.NaN, double.NaN, false);

        await Assert.That(scale.Low).IsEqualTo(0);
        await Assert.That(scale.High).IsEqualTo(1);
        await Assert.That(scale.Step).IsEqualTo(1);
    }

    /// <summary>Checks a top that sits one step of rounding above a grid line, and a bottom that rounds up past itself, are still held by the scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_EdgesThatRoundBadly_AreStillHeld()
    {
        var top = ChartScale.Of(Half, JustOverNinetenths, double.NaN, double.NaN, false);
        var bottom = ChartScale.Of(OneAndSeven, OneAndSeven + Half, double.NaN, double.NaN, false);

        await Assert.That(top.High).IsGreaterThanOrEqualTo(JustOverNinetenths);
        await Assert.That(top.Step).IsEqualTo(Tenth);
        await Assert.That(bottom.Low).IsLessThanOrEqualTo(OneAndSeven);
    }

    /// <summary>Checks an exact scale spans just the values, and falls back for values that are not finite or equal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exact_SpansTheValues()
    {
        var exact = ChartScale.Exact(DataLow, DataHigh);
        var equal = ChartScale.Exact(DataLow, DataLow);
        var broken = ChartScale.Exact(double.NaN, DataHigh);

        await Assert.That(exact.Low).IsEqualTo(DataLow);
        await Assert.That(exact.High).IsEqualTo(DataHigh);
        await Assert.That(equal.High).IsEqualTo(DataLow + 1);
        await Assert.That(broken.Low).IsEqualTo(0);
        await Assert.That(broken.High).IsEqualTo(1);
    }

    /// <summary>Checks a value's share runs from the bottom to the top and is held to them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShareOf_RunsFromBottomToTopAndIsHeld()
    {
        var scale = ChartScale.Exact(0, RoundTop);

        await Assert.That(scale.ShareOf(0)).IsEqualTo(0);
        await Assert.That(scale.ShareOf(RoundTop)).IsEqualTo(1);
        await Assert.That(scale.ShareOf(RoundTop + RoundTop)).IsEqualTo(1);
        await Assert.That(scale.ShareOf(-RoundTop)).IsEqualTo(0);
    }

    /// <summary>Checks any limits and data give a finite, ordered scale with a few grid lines.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyInput_GivesAUsableScale()
    {
        var number = Gen.OneOf(Gen.Double[-Wide, Wide], Gen.Double[-RoundTop, RoundTop], Gen.Const(double.NaN), Gen.Const(double.PositiveInfinity), Gen.Const(Huge));
        Gen.Select(number, number, number, number, Gen.Bool).Sample(static (low, high, minimum, maximum, fromZero) =>
        {
            var scale = ChartScale.Of(low, high, minimum, maximum, fromZero);
            var sound = double.IsFinite(scale.Low) && double.IsFinite(scale.High - scale.Low) && scale.High > scale.Low && scale.Step > 0;
            return sound && scale.TickCount is >= 1 and <= MostTicks;
        });
    }

    /// <summary>Checks a scale that follows ordinary data holds all of it, and starts at zero for a bar or area chart.</summary>
    [Test]
    [Category("Fuzz")]
    public void OrdinaryData_IsHeldByTheScale()
    {
        var value = Gen.Double[-Ordinary, Ordinary];
        Gen.Select(value, value, Gen.Bool).Sample(static (first, second, fromZero) =>
        {
            var low = Math.Min(first, second);
            var high = Math.Max(first, second);
            var scale = ChartScale.Of(low, high, double.NaN, double.NaN, fromZero);
            var reachesZero = !fromZero || (scale.Low <= 0 && scale.High >= 0);
            return scale.Low <= low && scale.High >= high && reachesZero;
        });
    }
}
