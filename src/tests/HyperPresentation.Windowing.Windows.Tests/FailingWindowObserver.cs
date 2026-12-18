// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>An observer of a window's events that throws the next of its failures for every event, as app code can.</summary>
/// <param name="failures">The exceptions to throw, one for each event, in order. The last one is thrown again once they run out.</param>
internal sealed class FailingWindowObserver(params Exception[] failures) : IObserver<WindowEvent>
{
    /// <summary>The events seen so far.</summary>
    private int _seen;

    /// <summary>Gets the number of events the observer was given.</summary>
    internal int Seen => Volatile.Read(ref _seen);

    /// <inheritdoc/>
    public void OnNext(WindowEvent value)
    {
        var at = Interlocked.Increment(ref _seen) - 1;
        throw failures[Math.Min(at, failures.Length - 1)];
    }

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
    }

    /// <inheritdoc/>
    public void OnCompleted()
    {
    }
}
