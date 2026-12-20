// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;

namespace HyperPresentation.Testing;

/// <summary>A window's thread for a test: work posted to it waits until the test runs it.</summary>
[DebuggerDisplay("QueuedContext: {Waiting} waiting")]
internal sealed class QueuedContext : SynchronizationContext
{
    /// <summary>The work waiting, oldest first.</summary>
    private readonly ConcurrentQueue<Action> _waiting = new();

    /// <summary>Gets how much work is waiting.</summary>
    internal int Waiting => _waiting.Count;

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state) => _waiting.Enqueue(() => d(state));

    /// <inheritdoc/>
    public override SynchronizationContext CreateCopy() => this;

    /// <summary>Does something as the window's thread would, then everything it and the work before it left waiting.</summary>
    /// <param name="work">What to do.</param>
    internal void Run(Action work)
    {
        RunOnly(work);
        Run();
    }

    /// <summary>Does everything that is waiting, and what that leaves waiting in turn.</summary>
    internal void Run()
    {
        while (_waiting.TryDequeue(out var work))
        {
            RunOnly(work);
        }
    }

    /// <summary>Does something as the window's thread would, and leaves what it posts waiting.</summary>
    /// <param name="work">What to do.</param>
    internal void RunOnly(Action work)
    {
        var before = Current;
        SetSynchronizationContext(this);
        try
        {
            work();
        }
        finally
        {
            SetSynchronizationContext(before);
        }
    }
}
