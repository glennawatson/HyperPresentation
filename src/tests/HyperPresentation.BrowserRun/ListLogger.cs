// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace HyperPresentation.BrowserRun;

/// <summary>Keeps what a window logs, so a check fails with the error a window would otherwise only log.</summary>
internal sealed class ListLogger : ILogger
{
    /// <summary>Gets the warnings and errors logged so far.</summary>
    internal List<string> Problems { get; } = [];

    /// <inheritdoc/>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

    /// <inheritdoc/>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel))
        {
            Problems.Add($"{logLevel}: {formatter(state, exception)} {exception}".ReplaceLineEndings(" "));
        }
    }

    /// <summary>Throws when anything was logged.</summary>
    internal void ExpectNone() => Expect.That(Problems.Count == 0, $"The window logged: {string.Join(" | ", Problems)}");
}
