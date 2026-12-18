// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a meter keeps its value between 0 and its maximum, so its fraction is a share from 0 to 1.</summary>
public sealed class MeterMemberTests
{
    /// <summary>The maximum in the example tests.</summary>
    private const double Capacity = 80;

    /// <summary>A reading in the example tests.</summary>
    private const double Reading = 20;

    /// <summary>A maximum below <see cref="Reading"/>.</summary>
    private const double LowerCapacity = 10;

    /// <summary>Verifies that a new meter runs from 0 to 1 with no warning or critical level.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_RunsFromZeroToOneWithNoLevels()
    {
        using var meter = new Meter();

        using (Assert.Multiple())
        {
            await Assert.That(meter.Value).IsEqualTo(0);
            await Assert.That(meter.Maximum).IsEqualTo(1);
            await Assert.That(double.IsNaN(meter.Warning)).IsTrue();
            await Assert.That(double.IsNaN(meter.Critical)).IsTrue();
        }
    }

    /// <summary>Verifies that the fraction is the reading as a share of the maximum.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fraction_IsTheReadingOverTheMaximum()
    {
        using var meter = new Meter { Maximum = Capacity, Value = Reading };

        await Assert.That(meter.Fraction).IsEqualTo(Reading / Capacity);
    }

    /// <summary>Verifies that a maximum that is not a positive number becomes one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Maximum_NotPositive_BecomesOne()
    {
        using var meter = new Meter { Maximum = Capacity };

        meter.Maximum = 0;
        var zero = meter.Maximum;
        meter.Maximum = double.NaN;

        using (Assert.Multiple())
        {
            await Assert.That(zero).IsEqualTo(1);
            await Assert.That(meter.Maximum).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that lowering the maximum below the reading pulls the reading down to it, so the fraction stays at most 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Maximum_LoweredBelowTheReading_PullsTheReadingDown()
    {
        using var meter = new Meter { Maximum = Capacity, Value = Reading };

        meter.Maximum = LowerCapacity;

        using (Assert.Multiple())
        {
            await Assert.That(meter.Value).IsEqualTo(LowerCapacity);
            await Assert.That(meter.Fraction).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a reading past the maximum is held to it, and one below 0 is held to 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_PastTheEnds_IsHeldToTheNearestEnd()
    {
        using var meter = new Meter { Maximum = Capacity };

        meter.Value = Capacity + Reading;
        var over = meter.Value;
        meter.Value = AtRunTime.Value(-Capacity);

        using (Assert.Multiple())
        {
            await Assert.That(over).IsEqualTo(Capacity);
            await Assert.That(meter.Value).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that whatever the maximum and then the reading are set to, the fraction is a share from 0 to 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMaximumAndValue_GiveAFractionFromZeroToOne()
    {
        var cases = 0;
        Gen.Select(PropertyValues.Double, PropertyValues.Double).Sample(
            (maximum, value) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var meter = new Meter { Maximum = maximum, Value = value };
                return meter.Maximum > 0 && meter.Fraction >= 0 && meter.Fraction <= 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the meter's reading alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheReadingAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Meter { Maximum = Capacity, Value = Reading },
            static meter => meter.Value.CompareTo(Reading) == 0 && meter.Maximum.CompareTo(Capacity) == 0)).IsTrue();
}
