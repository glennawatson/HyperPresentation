// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Keeps the events a window reports so a step can look at them.</summary>
internal sealed class WindowEventLog : IObserver<WindowEvent>
{
    /// <summary>Gets the events reported, oldest first.</summary>
    internal List<WindowEvent> Events { get; } = [];

    /// <inheritdoc/>
    public void OnNext(WindowEvent value) => Events.Add(value);

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
        // The window does not fail its events.
    }

    /// <inheritdoc/>
    public void OnCompleted()
    {
        // The log keeps what it has when the window ends.
    }

    /// <summary>Counts the events of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>How many were reported.</returns>
    internal int Count(WindowEventKind kind) => Events.Count(e => e.Kind == kind);

    /// <summary>Finds the first event of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The event, or the default when there is none.</returns>
    internal WindowEvent First(WindowEventKind kind) => Events.Find(e => e.Kind == kind);
}
