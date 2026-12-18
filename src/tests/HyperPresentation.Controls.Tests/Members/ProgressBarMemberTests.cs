// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a progress bar keeps its value as a share from 0 to 1.</summary>
public sealed class ProgressBarMemberTests
{
    /// <summary>A share part of the way along.</summary>
    private const double Quarter = 0.25;

    /// <summary>Verifies that a share inside 0 to 1 is kept as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_InsideTheRange_IsKept()
    {
        using var bar = new ProgressBar { Value = Quarter };

        await Assert.That(bar.Value).IsEqualTo(Quarter);
    }

    /// <summary>Verifies that values past either end, and values that are not numbers, are held to 0 or 1.</summary>
    /// <param name="asked">The value asked for.</param>
    /// <param name="expected">The value kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0, 0.0)]
    [Arguments(double.NegativeInfinity, 0.0)]
    [Arguments(double.NaN, 0.0)]
    [Arguments(double.PositiveInfinity, 0.0)]
    [Arguments(1.5, 1.0)]
    [Arguments(double.MaxValue, 1.0)]
    public async Task Value_PastTheEnds_IsHeldToTheNearestEnd(double asked, double expected)
    {
        using var bar = new ProgressBar { Value = asked };

        await Assert.That(bar.Value).IsEqualTo(expected);
    }

    /// <summary>Verifies that the indeterminate setting reads back and leaves the value alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsIndeterminate_ReadsBack_AndKeepsTheValue()
    {
        using var bar = new ProgressBar { Value = Quarter };

        bar.IsIndeterminate = true;

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsIndeterminate).IsTrue();
            await Assert.That(bar.Value).IsEqualTo(Quarter);
        }
    }

    /// <summary>Verifies that any value set is kept from 0 to 1, and a value already in that range is kept exactly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValue_IsKeptFromZeroToOne()
    {
        var cases = 0;
        PropertyValues.Double.Sample(
            asked =>
            {
                _ = Interlocked.Increment(ref cases);
                using var bar = new ProgressBar { Value = asked };
                return bar.Value >= 0 && bar.Value <= 1 && (!(asked >= 0 && asked <= 1) || bar.Value.CompareTo(asked) == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves a progress bar's value alone, as the user cannot change it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheValueAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ProgressBar { Value = Quarter },
            static bar => bar.Value.CompareTo(Quarter) == 0)).IsTrue();
}
