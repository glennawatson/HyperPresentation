// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Waits for what a player's worker does, running the work it posts to the test's own thread.</summary>
internal static class MediaWaits
{
    /// <summary>How often the condition is looked at, in milliseconds.</summary>
    private const int TickMilliseconds = 5;

    /// <summary>Runs posted work until a condition holds, or fails when it does not hold within the patience of the tests.</summary>
    /// <param name="context">The context the worker posts to.</param>
    /// <param name="condition">What to wait for.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the condition holds.</returns>
    /// <exception cref="OperationCanceledException">The condition did not hold in time.</exception>
    internal static async Task UntilAsync(WindowSynchronizationContext context, Func<bool> condition, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(MediaRig.PatienceSeconds));
        using var tick = new PeriodicTimer(TimeSpan.FromMilliseconds(TickMilliseconds));
        _ = context.Drain();
        while (!condition())
        {
            _ = await tick.WaitForNextTickAsync(limit.Token);
            _ = context.Drain();
        }
    }
}
