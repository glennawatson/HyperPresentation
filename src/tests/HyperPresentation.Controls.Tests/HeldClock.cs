// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests;

/// <summary>A clock a test moves, whose first timer waits until the test moves it, so a wait ends only when the test says so.</summary>
internal sealed class HeldClock : TimeProvider
{
    /// <summary>Completes when something first waits on this clock.</summary>
    private readonly TaskCompletionSource _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The timers not yet fired.</summary>
    private readonly List<HeldTimer> _timers = [];

    /// <summary>Guards the timers and the time.</summary>
    private readonly Lock _gate = new();

    /// <summary>The time, in ticks.</summary>
    private long _ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Gets a task that completes when something first waits on this clock.</summary>
    internal Task Waiting => _waiting.Task;

    /// <inheritdoc/>
    public override long GetTimestamp()
    {
        lock (_gate)
        {
            return _ticks;
        }
    }

    /// <inheritdoc/>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new HeldTimer(callback, state);
        lock (_gate)
        {
            _timers.Add(timer);
        }

        _ = _waiting.TrySetResult();
        return timer;
    }

    /// <summary>Moves the clock on and fires every waiting timer.</summary>
    /// <param name="by">How far to move.</param>
    internal void Advance(TimeSpan by)
    {
        HeldTimer[] due;
        lock (_gate)
        {
            _ticks += by.Ticks;
            due = [.. _timers];
            _timers.Clear();
        }

        foreach (var timer in due)
        {
            timer.Fire();
        }
    }

    /// <summary>A timer that fires when the clock is moved.</summary>
    /// <param name="callback">What it calls.</param>
    /// <param name="state">What it passes.</param>
    private sealed class HeldTimer(TimerCallback callback, object? state) : ITimer
    {
        /// <summary>Nonzero once disposed.</summary>
        private int _disposed;

        /// <inheritdoc/>
        public bool Change(TimeSpan dueTime, TimeSpan period) => Volatile.Read(ref _disposed) == 0;

        /// <inheritdoc/>
        public void Dispose() => Volatile.Write(ref _disposed, 1);

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        /// <summary>Calls the callback unless the timer was disposed.</summary>
        internal void Fire()
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                callback(state);
            }
        }
    }
}
