// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Calls every public static method of the text library's helper classes, and every public member of its values, with any arguments,
/// and checks each one returns or refuses an argument outside its contract. It also checks every public member and type is fuzzed,
/// here or by the test each entry names. The calls are written by the test generator, so no member is found or called by reflection.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Verifies that any member called on any value with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCall_ReturnsOrRefuses() =>
        await Assert.That(FuzzCalls.Sample(TextApi.Calls)).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

    /// <summary>Verifies that every member and type is fuzzed here or by a test its entry names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(TextApi.Unfuzzed).IsEmpty();
            await Assert.That(TextApi.Stale).IsEmpty();
            await Assert.That(TextApi.UnfuzzedTypes).IsEmpty();
            await Assert.That(TextApi.StaleTypes).IsEmpty();
        }
    }
}
