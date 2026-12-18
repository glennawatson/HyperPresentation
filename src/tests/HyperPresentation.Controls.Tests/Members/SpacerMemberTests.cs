// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a spacer takes spare room, and that no share it is given is ever negative.</summary>
public sealed class SpacerMemberTests
{
    /// <summary>A share other than the spacer's own.</summary>
    private const double ThreeShares = 3;

    /// <summary>How close two shares must be to count as the same.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>Verifies that a spacer asks for one share of spare room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_TakesOneShareOfSpareRoom()
    {
        using var spacer = new Spacer();

        await Assert.That(spacer.Grow).IsEqualTo(1);
    }

    /// <summary>Verifies that a share given to a spacer reads back, and a negative one becomes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grow_ReadsBackAndNegativeBecomesNone()
    {
        using var spacer = new Spacer { Grow = ThreeShares };
        var set = spacer.Grow;

        spacer.Grow = AtRunTime.Value(-ThreeShares);

        using (Assert.Multiple())
        {
            await Assert.That(set).IsEqualTo(ThreeShares);
            await Assert.That(spacer.Grow).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that any finite share is kept when it is zero or more, and is zero when it is below.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFiniteShare_IsNeverNegative()
    {
        var cases = 0;
        Gen.Double.Sample(
            share =>
            {
                _ = Interlocked.Increment(ref cases);
                using var spacer = new Spacer { Grow = share };
                return Math.Abs(spacer.Grow - Math.Max(0, share)) <= Tolerance;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input never gives a spacer a negative share.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheShareAtOne() =>
        await Assert.That(ElementInWindow.KeepsRule(static () => new Spacer(), static spacer => Math.Abs(spacer.Grow - 1) <= Tolerance)).IsTrue();
}
