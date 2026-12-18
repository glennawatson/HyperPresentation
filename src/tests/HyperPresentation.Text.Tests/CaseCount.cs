// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Counts the cases a property ran on any thread, so a property that was never called cannot pass.</summary>
public sealed class CaseCount
{
    /// <summary>The number of cases counted.</summary>
    private int _count;

    /// <summary>Counts one case.</summary>
    /// <returns>Always <see langword="true"/>, so a property can start with the count.</returns>
    public bool Add()
    {
        _ = Interlocked.Increment(ref _count);
        return true;
    }

    /// <summary>Asserts that the property ran at least the usual number of cheap cases.</summary>
    /// <returns>A task representing the asynchronous check.</returns>
    public Task AssertRanAsync() => AssertRanAsync(FuzzCounts.Iterations);

    /// <summary>Asserts that the property ran at least a number of cases.</summary>
    /// <param name="least">The fewest cases.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    public async Task AssertRanAsync(int least) => await Assert.That(Volatile.Read(ref _count)).IsGreaterThanOrEqualTo(least);
}
