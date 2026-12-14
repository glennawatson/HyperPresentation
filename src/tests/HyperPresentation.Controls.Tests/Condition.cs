// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>Waits for something another thread does, looking at it on a short beat up to a limit.</summary>
internal static class Condition
{
    /// <summary>The milliseconds between looks.</summary>
    private const int BeatMilliseconds = 5;

    /// <summary>The seconds a wait lasts at most, long enough for a render thread starved by the rest of a loaded run.</summary>
    private const int LimitSeconds = 60;

    /// <summary>The longest a wait lasts.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(LimitSeconds);

    /// <summary>The time between looks.</summary>
    private static readonly TimeSpan Beat = TimeSpan.FromMilliseconds(BeatMilliseconds);

    /// <summary>Waits until a condition holds, or the limit passes.</summary>
    /// <param name="holds">The condition.</param>
    /// <returns>Whether it held in time.</returns>
    internal static async Task<bool> MetAsync(Func<bool> holds)
    {
        ArgumentNullException.ThrowIfNull(holds);
        using var timer = new PeriodicTimer(Beat);
        using var limit = new CancellationTokenSource(Limit);
        try
        {
            while (!holds())
            {
                _ = await timer.WaitForNextTickAsync(limit.Token);
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return holds();
        }
    }

    /// <summary>Watches for a fixed number of beats for a condition that should stay false, as when work that should not happen had its chance to.</summary>
    /// <param name="holds">The condition.</param>
    /// <param name="beats">The beats to watch for.</param>
    /// <returns>Whether the condition held at any beat.</returns>
    internal static async Task<bool> HeldWithinAsync(Func<bool> holds, int beats)
    {
        ArgumentNullException.ThrowIfNull(holds);
        using var timer = new PeriodicTimer(Beat);
        for (var beat = 0; beat < beats; beat++)
        {
            if (holds())
            {
                return true;
            }

            _ = await timer.WaitForNextTickAsync();
        }

        return holds();
    }
}
