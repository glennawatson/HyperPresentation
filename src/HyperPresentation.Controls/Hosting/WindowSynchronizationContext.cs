// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Runs posted work on the thread that pumps a window, so view model work, awaits and schedulers built on the context come back to
/// the elements' thread. A post wakes the window's wait for events, so the loop never polls for work. Derives from
/// <see cref="SynchronizationContext"/>, which .NET requires of a context.
/// </summary>
[DebuggerDisplay("WindowSynchronizationContext: {Waiting} waiting")]
public sealed class WindowSynchronizationContext : SynchronizationContext
{
    /// <summary>The work waiting to run.</summary>
    private readonly ConcurrentQueue<PostedWork> _queue = new();

    /// <summary>The window whose wait a post ends.</summary>
    private readonly IPlatformWindow _window;

    /// <summary>Initializes a new instance of the <see cref="WindowSynchronizationContext"/> class on the thread that pumps the window.</summary>
    /// <param name="window">The window.</param>
    public WindowSynchronizationContext(IPlatformWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
        Thread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Gets the managed id of the thread that pumps the window.</summary>
    public int Thread { get; }

    /// <summary>Gets the number of callbacks waiting to run.</summary>
    public int Waiting => _queue.Count;

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        _queue.Enqueue(new(d, state));
        _window.Wake();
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
}
