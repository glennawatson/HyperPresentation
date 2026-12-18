// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a grow weight that is not a number, is infinite or is huge never gives a child NaN, infinite or negative room.</summary>
public sealed class GrowWeightTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 200;

    /// <summary>A weight too big to add to itself without overflowing.</summary>
    private const double HugeWeight = double.MaxValue;

    /// <summary>Verifies that a weight that is not finite is set as no weight.</summary>
    /// <param name="value">The weight set.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(-1.0)]
    public async Task Grow_NotAFiniteWeight_IsNoWeight(double value)
    {
        using var label = new Label { Grow = value };

        await Assert.That(label.Grow).IsEqualTo(0);
    }

    /// <summary>Verifies that a huge finite weight is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grow_HugeFiniteWeight_IsKept()
    {
        using var label = new Label { Grow = HugeWeight };

        await Assert.That(label.Grow).IsEqualTo(HugeWeight);
    }

    /// <summary>Verifies that two children whose weights add up past the largest double get sizes that are finite and not negative.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_WeightsThatOverflowWhenAdded_GiveFiniteSizes()
    {
        using var frame = new CpuFrame(Side, Side);
        using var column = new Column();
        var first = new Label { Text = "a", Grow = HugeWeight };
        var second = new Label { Text = "b", Grow = HugeWeight };
        column.Add(first);
        column.Add(second);
        using var host = ElementHost.Attach(column, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Side, Side));

        await Assert.That(double.IsFinite(first.Bounds.Height) && first.Bounds.Height >= 0).IsTrue();
        await Assert.That(double.IsFinite(second.Bounds.Height) && second.Bounds.Height >= 0).IsTrue();
    }
}
