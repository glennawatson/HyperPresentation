// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks when a held clear is narrowed to the margin around a fill: not when the fill lies outside it.</summary>
public sealed class CoveredFillNarrowTests
{
    /// <summary>The side of the area the clear holds.</summary>
    private const int Side = 10;

    /// <summary>Where a fill outside the clear starts.</summary>
    private const int Far = 20;

    /// <summary>One past where a fill outside the clear ends.</summary>
    private const int FarEnd = 30;

    /// <summary>The clear's colour.</summary>
    private const uint Colour = 0xFF102030;

    /// <summary>Verifies that a fill that does not overlap the held clear leaves it held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AFillOutsideTheClear_LeavesItHeld()
    {
        using var backend = new CpuRenderBackend(static (_, _, _) => { });
        var covered = new CoveredFill();
        covered.BeginClear(new(0, 0, Side, Side), Colour);

        var narrowed = covered.TryNarrowClear(backend, new(Far, Far, FarEnd, FarEnd));

        await Assert.That(narrowed).IsFalse();
        await Assert.That(covered.IsWaiting).IsTrue();
    }
}
