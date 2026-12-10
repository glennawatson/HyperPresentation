// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Testing;

/// <summary>A logger that keeps what is written to it, so a test can check what was reported. Safe to write from any thread.</summary>
internal sealed class RecordingLogger : ILogger
{
    /// <summary>The entries written, in order.</summary>
    private readonly ConcurrentQueue<LoggedEntry> _entries = new();

    /// <summary>Gets the entries written so far, in order.</summary>
    internal LoggedEntry[] Entries => [.. _entries];

    /// <inheritdoc/>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc/>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _entries.Enqueue(new(logLevel, eventId.Id, formatter(state, exception), exception));
    }
}
