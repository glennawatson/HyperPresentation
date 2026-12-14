// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Calls every public static method of the library's helper classes, the painters, colour helpers, tile and tab helpers, and every
/// public member of the values that can be built from their constructors, with any arguments, drawing into a real CPU frame, and
/// checks each one returns or refuses an argument outside its contract. It also checks every public member and type is fuzzed. The
/// test generator writes the calls, so nothing is found or called by reflection.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Verifies that any member called on any value with any arguments, drawing into a frame, returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCall_ReturnsOrRefuses() =>
        await Assert.That(FuzzCalls.Sample(ControlsApi.Calls)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>
    /// Verifies that every member and type is fuzzed here, through the elements, or by a test its entry names, so none is left out by
    /// accident, and that the calls reach more members than there are types.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(ControlsApi.Unfuzzed).IsEmpty();
            await Assert.That(ControlsApi.Stale).IsEmpty();
            await Assert.That(ControlsApi.UnfuzzedTypes).IsEmpty();
            await Assert.That(ControlsApi.StaleTypes).IsEmpty();
            await Assert.That(ControlsApi.FuzzedCount).IsGreaterThan(ControlsApi.TypeCount);
        }
    }
}
