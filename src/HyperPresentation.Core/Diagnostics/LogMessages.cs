// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace HyperPresentation.Core.Diagnostics;

/// <summary>
/// The messages the UI layers write to the <see cref="ILogger"/> an app gives them. The methods keep no state: each takes the
/// logger to write to.
/// </summary>
public static partial class LogMessages
{
    /// <summary>Makes the handler that reports a failure ending a subscription, for <c>SubscribeSafe</c>.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <returns>The handler.</returns>
    public static Action<Exception> SignalFailures(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        return error => SignalFailed(logger, error);
    }

    /// <summary>Reports that something failed.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure.</param>
    /// <param name="action">What was being done.</param>
    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "{Action} failed.")]
    public static partial void Failed(ILogger logger, Exception exception, string action);

    /// <summary>Reports a failure that ended a subscription, which has nobody else to tell.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The failure.</param>
    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "A signal ended with a failure.")]
    public static partial void SignalFailed(ILogger logger, Exception exception);

    /// <summary>Reports a problem the UI carried on from.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The problem, or <see langword="null"/> when there is none to show.</param>
    /// <param name="problem">What happened.</param>
    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "{Problem}")]
    public static partial void CarriedOn(ILogger logger, Exception? exception, string problem);
}
