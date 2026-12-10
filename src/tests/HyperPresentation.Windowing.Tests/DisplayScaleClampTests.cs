// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a detected scale that is not a usable number is replaced, and one that is too small is raised.</summary>
public sealed class DisplayScaleClampTests
{
    /// <summary>A scale too small to use.</summary>
    private const double TooSmall = 0.1;

    /// <summary>The smallest scale used.</summary>
    private const double Smallest = 0.5;

    /// <summary>Verifies that a detected scale that is not finite is replaced with one, and a tiny one is raised, unless the environment overrides the scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resolve_RepairsScalesThatCannotBeUsed()
    {
        if (Environment.GetEnvironmentVariable(DisplayScale.OverrideVariable) is not null)
        {
            return;
        }

        await Assert.That(DisplayScale.Resolve(double.NaN)).IsEqualTo(1);
        await Assert.That(DisplayScale.Resolve(double.PositiveInfinity)).IsEqualTo(1);
        await Assert.That(DisplayScale.Resolve(TooSmall)).IsEqualTo(Smallest);
    }

    /// <summary>
    /// Verifies that a scale the user wrote replaces the one the system reports, kept within what can be read, and that a setting that
    /// is not a usable number leaves the system's scale.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resolve_UsesTheUsersSetting()
    {
        const double detected = 2;
        const double asked = 1.5;
        using (Assert.Multiple())
        {
            await Assert.That(DisplayScale.Resolve(detected, "1.5")).IsEqualTo(asked);
            await Assert.That(DisplayScale.Resolve(detected, "0.1")).IsEqualTo(Smallest);
            await Assert.That(DisplayScale.Resolve(detected, "large")).IsEqualTo(detected);
            await Assert.That(DisplayScale.Resolve(detected, null)).IsEqualTo(detected);
        }
    }

    /// <summary>Verifies that a text that is not finite is not a scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryParse_RefusesInfinity() =>
        await Assert.That(DisplayScale.TryParse("Infinity", out _)).IsFalse();
}
