// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Asks Direct3D for devices and swap chains it cannot make, so every attempt fails and is cleaned up. Skips off Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DFallbackFuzzTests
{
    /// <summary>The lowest of the feature levels no adapter has.</summary>
    private const uint NoSuchFeatureLevel = 0xF000;

    /// <summary>The first driver kind Direct3D does not have.</summary>
    private const int UnknownDriver = 6;

    /// <summary>The largest window number tried, none of which names a window.</summary>
    private const int NoSuchWindow = 0x0BAD;

    /// <summary>Verifies that a feature level no adapter has is refused on the hardware and the software adapter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFeatureLevelNoAdapterHas_GetsNoDirect3D12Device()
    {
        var checkedCases = 0;
        Gen.UInt[NoSuchFeatureLevel, uint.MaxValue].Sample(
            level =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    using var device = new Direct3D12Device(0, level);
                    return false;
                }
                catch (InvalidOperationException ex)
                {
                    return ex.Message.Contains("make the device", StringComparison.Ordinal);
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a swap chain that cannot be made is given up with both swap effects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySwapChainThatCannotBeMade_IsRefused()
    {
        using var device = new Direct3DDevice(0);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, NoSuchWindow], Gen.Int[UnknownDriver, int.MaxValue]).Sample(
            (window, driver) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !device.TryCreate(window, (uint)driver) && !device.HasWindow;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
