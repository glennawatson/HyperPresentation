// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>An observer of one of a window's observables that throws the next of its failures every time, as app code can.</summary>
/// <typeparam name="T">What the observable gives.</typeparam>
/// <param name="failures">The exceptions to throw, one each time, in order. The last one is thrown again once they run out.</param>
internal sealed class FailingWindowObserver<T>(params Exception[] failures) : IObserver<T>
{
    /// <summary>How many times the observer was told.</summary>
    private int _seen;

    /// <summary>Gets how many times the observer was told.</summary>
    internal int Seen => Volatile.Read(ref _seen);

    /// <inheritdoc/>
    public void OnNext(T value)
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
