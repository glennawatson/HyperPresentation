// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>
/// Serves the app's elements to screen readers over AT-SPI2, on the accessibility bus. It works under X11 and Wayland, because
/// AT-SPI is carried by D-Bus and does not depend on the display server. The server connects, attaches itself to the registry,
/// answers requests about elements and sends events when the tree changes.
/// </summary>
[DebuggerDisplay("AtSpiServer: {_bus.UniqueName}")]
public sealed class AtSpiServer : IDisposable
{
    /// <summary>The connection to the accessibility bus.</summary>
    private readonly DBusConnection _bus;

    /// <summary>The subscription to changes of the tree.</summary>
    private readonly IDisposable _changes;

    /// <summary>Holds the attempts to attach to the registry, so disposing the server stops them.</summary>
    private readonly MultipleDisposable _embedding = new();

    /// <summary>1 once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="AtSpiServer"/> class.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state.</param>
    private AtSpiServer(DBusConnection bus, AtSpiSession session)
    {
        _bus = bus;
        var emitter = new AtSpiEmitter(bus, session);

        // The step reads the tree and emitter held here; Primitives has no state-passing SubscribeSafe yet.
        _changes = session.Tree.Changes.SubscribeSafe(change => AtSpiChanges.Apply(change, session.Tree, emitter), LogMessages.SignalFailures(session.Logger));
    }

    /// <summary>Connects to the accessibility bus, answers requests and attaches to the registry, trying again if the registry is not there yet.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the server, or <see langword="null"/> when there is no accessibility bus.</returns>
    public static IObservable<AtSpiServer?> TryStart(IAccessibleTree tree, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(logger);
        return new SwitchMapSignal<string?, AtSpiServer?>(
            AtSpiRegistration.GetBusAddress(logger),
            address => string.IsNullOrEmpty(address) ? new ImmediateReturnSignal<AtSpiServer?>(null) : Connect(address, tree, logger));
    }

    /// <summary>Turns a connection to the accessibility bus that fails into no server, closing the connection.</summary>
    /// <param name="connecting">The signal that connects and gives the server.</param>
    /// <param name="bus">The connection to close when it fails.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>The server, or <see langword="null"/> when the bus could not be reached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<AtSpiServer?> CarryOnUnconnected(IObservable<AtSpiServer?> connecting, DBusConnection bus, ILogger logger) =>
        new RecoverSignal<AtSpiServer?, IOException>(connecting, ex => ConnectFailed(ex, bus, logger));

    /// <summary>Turns an attempt to attach to the registry that is refused, times out or loses the bus into a refusal to try again.</summary>
    /// <param name="attempt">The attempt.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>Whether the registry accepted the application.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<bool> CarryOnRefused(IObservable<bool> attempt, ILogger logger) =>
        new RecoverSignal<bool, IOException>(
            new RecoverSignal<bool, TimeoutException>(
                new RecoverSignal<bool, DBusErrorException>(attempt, ex => AtSpiRegistration.NotAcceptedYet(ex, logger)),
                ex => AtSpiRegistration.NotAcceptedYet(ex, logger)),
            ex => AtSpiRegistration.NotAcceptedYet(ex, logger));

    /// <summary>
    /// Runs attempts to attach to the registry, and the waits between them, one after another until one is accepted. A failure the
    /// attempts do not carry on from ends them and is reported.
    /// </summary>
    /// <param name="attempts">The attempts and waits, each giving whether the registry accepted the application.</param>
    /// <param name="logger">The logger a failure is reported to.</param>
    /// <returns>The subscription, which stops the attempts when disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable Attach(IEnumerable<IObservable<bool>> attempts, ILogger logger) =>
        new TakeWhileSignal<bool>(new MaxConcurrentEnumerableBlendSignal<bool>(attempts, 1), static accepted => !accepted)
            .SubscribeSafe(static _ => { }, error => LogMessages.Failed(logger, error, "Attaching to the AT-SPI registry"));

    /// <summary>Makes an attempt to attach to the registry, then a wait, for as long as the sequence is read.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>Signals giving whether the registry accepted the application; the waits give <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static IEnumerable<IObservable<bool>> Attempts(DBusConnection bus, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(logger);
        return AtSpiRegistration.AttemptsForever(bus, null, logger);
    }

    /// <summary>
    /// Makes an attempt to attach to the registry, then a wait, for as long as the sequence is read, and keeps the desktop the
    /// registry names as the application's parent.
    /// </summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state, which takes the desktop.</param>
    /// <returns>Signals giving whether the registry accepted the application; the waits give <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static IEnumerable<IObservable<bool>> AttemptsFor(DBusConnection bus, AtSpiSession session)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(session);
        return AtSpiRegistration.AttemptsForever(bus, session, session.Logger);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _embedding.Dispose();
        _changes.Dispose();
        _bus.Dispose();
    }

    /// <summary>Connects to the accessibility bus and starts serving the tree on it.</summary>
    /// <param name="address">The accessibility bus address.</param>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the server, or <see langword="null"/> when the bus could not be reached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static DeferSignal<AtSpiServer?> Connect(string address, IAccessibleTree tree, ILogger logger) =>
        new(() =>
        {
            var bus = new DBusConnection(address);
            return CarryOnUnconnected(
                new FromAsyncSignal<AtSpiServer?>(async token =>
                {
                    await bus.ConnectAsync(token).ConfigureAwait(false);
                    return Serve(bus, tree, logger);
                }),
                bus,
                logger);
        });

    /// <summary>Records that the accessibility bus could not be reached.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="bus">The connection to close.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>A signal giving <see langword="null"/>.</returns>
    private static ImmediateReturnSignal<AtSpiServer?> ConnectFailed(Exception exception, DBusConnection bus, ILogger logger)
    {
        LogMessages.CarriedOn(logger, exception, "Could not connect to the accessibility bus.");
        bus.Dispose();
        return new(null);
    }

    /// <summary>Answers requests on a connected bus and starts attaching to the registry.</summary>
    /// <param name="bus">The connected bus.</param>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>The server.</returns>
    private static AtSpiServer Serve(DBusConnection bus, IAccessibleTree tree, ILogger logger)
    {
        // A connected bus always has the unique name the bus gave it in its reply to Hello.
        ArgumentNullException.ThrowIfNull(bus.UniqueName);
        var session = new AtSpiSession(tree, bus.UniqueName, logger);
        AtSpiObjectHandler.Serve(bus, session);
        var server = new AtSpiServer(bus, session);

        // Disposing the server ends the attempts.
        server._embedding.Add(Attach(AttemptsFor(bus, session), logger));
        return server;
    }
}
