// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.App.Lifecycle;

/// <summary>
/// Signals the system asking the app to end: the termination, interrupt and hang up signals, which a session manager on Linux sends as
/// a person logs out. A Windows app with windows is told of a log out by a window message, and a macOS app by an Apple event, which this
/// does not read.
/// </summary>
[DebuggerDisplay("Termination")]
public sealed class Termination : IDisposable
{
    /// <summary>Signals each request.</summary>
    private readonly Signal<QuitRequest> _requested = new();

    /// <summary>The registrations.</summary>
    private readonly PosixSignalRegistration[] _registrations;

    /// <summary>Initializes a new instance of the <see cref="Termination"/> class, which watches until disposed.</summary>
    public Termination() => _registrations =
    [
        PosixSignalRegistration.Create(PosixSignal.SIGTERM, Handle),
        PosixSignalRegistration.Create(PosixSignal.SIGINT, Handle),
        PosixSignalRegistration.Create(PosixSignal.SIGHUP, Handle),
    ];

    /// <summary>
    /// Gets each request to end, on a thread of the pool. Set <see cref="QuitRequest.Cancel"/> to stay running, then end the app
    /// yourself: a system that ends a session does not wait for long.
    /// </summary>
    public IObservable<QuitRequest> Requested => _requested;

    /// <summary>Signals one request.</summary>
    /// <returns>The request, as the subscribers left it.</returns>
    public QuitRequest Ask()
    {
        var request = new QuitRequest();
        _requested.OnNext(request);
        return request;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var registration in _registrations)
        {
            registration.Dispose();
        }

        _requested.CompleteAndDispose();
    }

    /// <summary>Takes a signal of the system: it is signalled as a request, and the process stays when a subscriber refuses.</summary>
    /// <param name="context">The signal.</param>
    /// <exception cref="ArgumentNullException">The context is <see langword="null"/>.</exception>
    public void Handle(PosixSignalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Cancel = Ask().Cancel;
    }
}
