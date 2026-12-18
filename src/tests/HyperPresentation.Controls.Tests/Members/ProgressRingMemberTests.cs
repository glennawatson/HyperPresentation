// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a progress ring keeps its value as a share from 0 to 1 and its text as given.</summary>
public sealed class ProgressRingMemberTests
{
    /// <summary>A share part of the way round.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>A value well past the end of the range.</summary>
    private const double Overshoot = 2;

    /// <summary>Verifies that a new ring is empty and has no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsEmptyWithNoText()
    {
        using var ring = new ProgressRing();

        using (Assert.Multiple())
        {
            await Assert.That(ring.Value).IsEqualTo(0);
            await Assert.That(ring.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that a value past either end is held to 0 or 1, and one that is not a number becomes 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_PastTheEnds_IsHeldToTheNearestEnd()
    {
        using var ring = new ProgressRing { Value = ThreeQuarters };
        var inside = ring.Value;

        ring.Value = AtRunTime.Value(Overshoot);
        var over = ring.Value;
        ring.Value = AtRunTime.Value(-Overshoot);
        var under = ring.Value;
        ring.Value = double.NaN;

        using (Assert.Multiple())
        {
            await Assert.That(inside).IsEqualTo(ThreeQuarters);
            await Assert.That(over).IsEqualTo(1);
            await Assert.That(under).IsEqualTo(0);
            await Assert.That(ring.Value).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the text reads back and a missing text becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_ReadsBack_AndNullBecomesEmpty()
    {
        using var ring = new ProgressRing { Text = "75%" };
        var set = ring.Text;

        ring.Text = null!;

        using (Assert.Multiple())
        {
            await Assert.That(set).IsEqualTo("75%");
            await Assert.That(ring.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that any value and any text are kept as the ring says: the value from 0 to 1, the text as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValueAndText_AreKeptInRange()
    {
        var cases = 0;
        Gen.Select(PropertyValues.Double, FuzzInputs.Text).Sample(
            (value, text) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var ring = new ProgressRing { Value = value, Text = text! };
                return ring.Value >= 0 && ring.Value <= 1 && ring.Text == (text ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the ring's value and text alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheValueAndTextAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ProgressRing { Value = ThreeQuarters, Text = "75%" },
            static ring => ring.Value.CompareTo(ThreeQuarters) == 0 && ring.Text == "75%")).IsTrue();
}
