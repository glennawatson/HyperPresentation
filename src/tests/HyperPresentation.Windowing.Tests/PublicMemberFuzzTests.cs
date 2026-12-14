// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Calls every public static method of the windowing and CPU rendering libraries' helper classes, and every public member of their
/// values, with any arguments, and checks each one returns or refuses an argument outside its contract. It also checks every public
/// member and type is fuzzed, here or by the test each entry names. The test generator writes the calls, so nothing is found or
/// called by reflection.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Verifies that any windowing member called with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingCall_ReturnsOrRefuses() =>
        await Assert.That(FuzzCalls.Sample(WindowingApi.Calls)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that any CPU rendering member called with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCpuCall_ReturnsOrRefuses() =>
        await Assert.That(FuzzCalls.Sample(CpuApi.Calls)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that every windowing member and type is fuzzed here or by a test its entry names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryWindowingMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(WindowingApi.Unfuzzed).IsEmpty();
            await Assert.That(WindowingApi.Stale).IsEmpty();
            await Assert.That(WindowingApi.UnfuzzedTypes).IsEmpty();
            await Assert.That(WindowingApi.StaleTypes).IsEmpty();
        }
    }

    /// <summary>Verifies that every CPU rendering member and type is fuzzed here or by a test its entry names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryCpuMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(CpuApi.Unfuzzed).IsEmpty();
            await Assert.That(CpuApi.Stale).IsEmpty();
            await Assert.That(CpuApi.UnfuzzedTypes).IsEmpty();
            await Assert.That(CpuApi.StaleTypes).IsEmpty();
        }
    }
}
