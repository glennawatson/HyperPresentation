// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Runs posted work on the thread that pumps a window, so view model work, awaits and schedulers built on the context come back to
/// the elements' thread. A post wakes the window's wait for events, so the loop never polls for work. Windows that one thread pumps
/// together, as a <see cref="UiWindowGroup"/> does, share one context, and a post wakes each of them. Derives from
/// <see cref="SynchronizationContext"/>, which .NET requires of a context.
/// </summary>
[DebuggerDisplay("WindowSynchronizationContext: {Waiting} waiting")]
public sealed class WindowSynchronizationContext : SynchronizationContext
{
    /// <summary>The work waiting to run.</summary>
    private readonly ConcurrentQueue<PostedWork> _queue = new();

    /// <summary>Makes joining and leaving one change at a time.</summary>
    private readonly Lock _gate = new();

    /// <summary>The windows whose wait a post ends, replaced whole when one joins or leaves so a post from any thread reads a fixed list.</summary>
    private IPlatformWindow[] _windows;

    /// <summary>Initializes a new instance of the <see cref="WindowSynchronizationContext"/> class on the thread that pumps the window.</summary>
    /// <param name="window">The window.</param>
    public WindowSynchronizationContext(IPlatformWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _windows = [window];
        Thread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Gets the sequencer that runs work on the thread, for <c>ObserveOn</c> and the other operators that take one.</summary>
    public ContextSequencer Sequencer => field ??= new(this);

    /// <summary>Gets the managed id of the thread that pumps the window.</summary>
    public int Thread { get; }

    /// <summary>Gets the number of callbacks waiting to run.</summary>
    public int Waiting => _queue.Count;

    /// <summary>Gets the number of windows a post wakes.</summary>
    public int WindowCount => Volatile.Read(ref _windows).Length;

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        _queue.Enqueue(new(d, state));
        foreach (var window in Volatile.Read(ref _windows))
        {
            window.Wake();
        }
    }

    /// <inheritdoc/>
    public override void Send(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (Environment.CurrentManagedThreadId != Thread)
        {
            throw new NotSupportedException("The window thread takes no blocking calls from other threads. Post the work instead.");
        }

        d(state);
    }

    /// <inheritdoc/>
    public override SynchronizationContext CreateCopy() => this;

    /// <summary>Runs the work waiting now. Work posted while it runs waits for the next call, so drawing is never starved.</summary>
    /// <returns>The number of callbacks run.</returns>
    public int Drain()
    {
        var ran = 0;
        for (var remaining = _queue.Count; remaining > 0 && _queue.TryDequeue(out var work); remaining--)
        {
            work.Callback(work.State);
            ran++;
        }

        return ran;
    }

    /// <summary>Adds a window the same thread pumps, so posts wake it too. A window already woken is not added again.</summary>
    /// <param name="window">The window.</param>
    public void Join(IPlatformWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        lock (_gate)
        {
            var windows = _windows;
            if (Array.IndexOf(windows, window) < 0)
            {
                Volatile.Write(ref _windows, [.. windows, window]);
            }
        }
    }

    /// <summary>Stops waking a window, as when it closes. The last window stays, so posts still reach the thread.</summary>
    /// <param name="window">The window.</param>
    public void Leave(IPlatformWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        lock (_gate)
        {
            var windows = _windows;
            var place = Array.IndexOf(windows, window);
            if (place < 0 || windows.Length == 1)
            {
                return;
            }

            var kept = new IPlatformWindow[windows.Length - 1];
            Array.Copy(windows, kept, place);
            Array.Copy(windows, place + 1, kept, place, kept.Length - place);
            Volatile.Write(ref _windows, kept);
        }
    }
}
