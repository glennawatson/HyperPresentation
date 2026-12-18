// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Windowing.Accessibility;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Platform.Linux;

/// <summary>Serves the accessible tree to Orca and other screen readers over AT-SPI, whichever window system the window uses.</summary>
[DebuggerDisplay("AtSpiAccessibilityBridge: active {IsAssistiveTechnologyActive}")]
public sealed class AtSpiAccessibilityBridge : IAccessibilityBridge
{
    /// <summary>Holds the server once it has started, so disposing the bridge stops it; a server that arrives after disposal is stopped at once.</summary>
    private readonly MultipleDisposable _server = new();

    /// <summary>The logger problems are reported to.</summary>
    private readonly ILogger _logger;

    /// <summary>Completes once the attempt to start the server has ended, whether or not it found a server.</summary>
    private readonly TaskCompletionSource _settled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>One when the AT-SPI server is running.</summary>
    private int _running;

    /// <summary>One once the bridge has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="AtSpiAccessibilityBridge"/> class that reports nothing.</summary>
    public AtSpiAccessibilityBridge()
        : this(NullLogger.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AtSpiAccessibilityBridge"/> class.</summary>
    /// <param name="logger">The logger problems are reported to.</param>
    public AtSpiAccessibilityBridge(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive => Volatile.Read(ref _running) != 0;

    /// <summary>Gets a task that completes once the attempt to start the server has ended, with or without a server.</summary>
    public Task Settled => _settled.Task;

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);

        // The signal ends by itself once the server has started, so nothing needs to hold the subscription.
        _ = LinuxAccessibility.Start(tree, _logger).SubscribeSafe(Started, Failed);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Volatile.Write(ref _running, 0);
        _server.Dispose();
    }

    /// <summary>Records the started server, or stops it when the bridge has been disposed in the meantime.</summary>
    /// <param name="server">The running server, or <see langword="null"/> when the session has no accessibility bus.</param>
    public void Started(IDisposable? server)
    {
        Record(server);
        _ = _settled.TrySetResult();
    }

    /// <summary>Reports a server that failed to start.</summary>
    /// <param name="error">The failure.</param>
    private void Failed(Exception error)
    {
        LogMessages.Failed(_logger, error, "Starting the AT-SPI server");
        _ = _settled.TrySetResult();
    }

    /// <summary>Keeps a started server, or stops it when the bridge has been disposed in the meantime.</summary>
    /// <param name="server">The running server, or <see langword="null"/> when the session has no accessibility bus.</param>
    private void Record(IDisposable? server)
    {
        if (server is null)
        {
            return;
        }

        if (Volatile.Read(ref _disposed) != 0)
        {
            server.Dispose();
            return;
        }

        _server.Add(server);

        // Disposal that raced with the line above has already emptied the holder, which stops what was just added, so the bridge
        // runs only while it is not disposed.
        Volatile.Write(ref _running, Volatile.Read(ref _disposed) ^ 1);
    }
}
