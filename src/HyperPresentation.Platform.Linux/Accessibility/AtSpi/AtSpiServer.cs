// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Reactive;
using HyperPresentation.Platform.Linux.DBus;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>
/// Serves the app's elements to screen readers over AT-SPI2, on the accessibility bus. It works under X11 and Wayland, because
/// AT-SPI is carried by D-Bus and does not depend on the display server. The server connects, attaches itself to the registry,
/// answers requests about elements and sends events when the tree changes.
/// </summary>
[DebuggerDisplay("AtSpiServer: {_bus.UniqueName}")]
public sealed class AtSpiServer : IDisposable
{
    /// <summary>How long the registry may take to accept the application.</summary>
    private static readonly TimeSpan EmbedTimeout = TimeSpan.FromSeconds(5);

    /// <summary>How often attaching to the registry is tried again while the registry is not there.</summary>
    private static readonly TimeSpan EmbedRetryPeriod = TimeSpan.FromSeconds(3);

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
        return GetBusAddress(logger)
            .SwitchMap(address => string.IsNullOrEmpty(address)
                ? Signal.Return<AtSpiServer?>(null)
                : Connect(address, tree, logger));
    }

    /// <summary>Turns a connection to the accessibility bus that fails into no server, closing the connection.</summary>
    /// <param name="connecting">The signal that connects and gives the server.</param>
    /// <param name="bus">The connection to close when it fails.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>The server, or <see langword="null"/> when the bus could not be reached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<AtSpiServer?> CarryOnUnconnected(IObservable<AtSpiServer?> connecting, DBusConnection bus, ILogger logger) =>
        connecting.Catch<AtSpiServer?, IOException>(ex => ConnectFailed(ex, bus, logger));

    /// <summary>Turns an attempt to attach to the registry that is refused, times out or loses the bus into a refusal to try again.</summary>
    /// <param name="attempt">The attempt.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>Whether the registry accepted the application.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<bool> CarryOnRefused(IObservable<bool> attempt, ILogger logger) =>
        attempt
            .Catch<bool, DBusErrorException>(ex => NotAcceptedYet(ex, logger))
            .Catch<bool, TimeoutException>(ex => NotAcceptedYet(ex, logger))
            .Catch<bool, IOException>(ex => NotAcceptedYet(ex, logger));

    /// <summary>
    /// Runs attempts to attach to the registry, and the waits between them, one after another until one is accepted. A failure the
    /// attempts do not carry on from ends them and is reported.
    /// </summary>
    /// <param name="attempts">The attempts and waits, each giving whether the registry accepted the application.</param>
    /// <param name="logger">The logger a failure is reported to.</param>
    /// <returns>The subscription, which stops the attempts when disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable Attach(IEnumerable<IObservable<bool>> attempts, ILogger logger) =>
        LazySequence.Concat(attempts)
            .TakeWhile(static accepted => !accepted)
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
        return AttemptsForever(bus, null, logger);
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
        return AttemptsForever(bus, session, session.Logger);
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

    /// <summary>Makes an attempt, then a wait, for as long as the sequence is read.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state, which takes the desktop, or <see langword="null"/> to drop it.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>The attempts and the waits between them.</returns>
    private static IEnumerable<IObservable<bool>> AttemptsForever(DBusConnection bus, AtSpiSession? session, ILogger logger)
    {
        while (true)
        {
            yield return TryEmbed(bus, session, logger);
            yield return Signal.Timer(EmbedRetryPeriod, TaskPoolSequencer.Default).Select(static _ => false);
        }
    }

    /// <summary>Asks the session bus for the address of the accessibility bus.</summary>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the address, or <see langword="null"/> when the session has no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<string?> GetBusAddress(ILogger logger) =>
        SessionBus.TryConnect()
            .SwitchMap(session => session is null
                ? Signal.Return<string?>(null)
                : Signal.Using(() => session, open => ReadBusAddress(open, logger)));

    /// <summary>Reads the accessibility bus address from the session bus.</summary>
    /// <param name="session">The open session bus.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the address, or <see langword="null"/> when the session has no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<string?> ReadBusAddress(DBusConnection session, ILogger logger) =>
        Signal.FromAsync(async token => (string?)await session.CallAsync(GetAddressCall(), static reply => reply.GetBodyReader().ReadString(), token).ConfigureAwait(false))
            .Catch<string?, DBusErrorException>(ex =>
            {
                LogMessages.CarriedOn(logger, ex, "The session has no accessibility bus.");
                return Signal.Return<string?>(null);
            });

    /// <summary>Writes the call that asks the session bus's accessibility service for the accessibility bus's address.</summary>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage GetAddressCall()
    {
        using var writer = DBusMessageWriter.MethodCall(AtSpiNames.BusService, AtSpiNames.BusPath, AtSpiNames.BusInterface, AtSpiNames.GetAddressMethod, null);
        return writer.CreateMessage();
    }

    /// <summary>Writes the call that attaches the application to the registry.</summary>
    /// <param name="busName">The application's unique name on the accessibility bus.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage EmbedCall(string busName)
    {
        using var writer = DBusMessageWriter.MethodCall(AtSpiNames.RegistryService, AtSpiNames.RootPath, AtSpiNames.SocketInterface, AtSpiNames.EmbedMethod, "(so)");
        writer.WriteStructureStart();
        writer.WriteString(busName);
        writer.WriteObjectPath(AtSpiNames.RootPath);
        return writer.CreateMessage();
    }

    /// <summary>Connects to the accessibility bus and starts serving the tree on it.</summary>
    /// <param name="address">The accessibility bus address.</param>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the server, or <see langword="null"/> when the bus could not be reached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<AtSpiServer?> Connect(string address, IAccessibleTree tree, ILogger logger) =>
        Signal.Defer(() =>
            {
                var bus = new DBusConnection(address);
                return CarryOnUnconnected(
                    Signal.FromAsync(async token =>
                    {
                        await bus.ConnectAsync(token).ConfigureAwait(false);
                        return (AtSpiServer?)Serve(bus, tree, logger);
                    }),
                    bus,
                    logger);
            });

    /// <summary>Records that the accessibility bus could not be reached.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="bus">The connection to close.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>A signal giving <see langword="null"/>.</returns>
    private static IObservable<AtSpiServer?> ConnectFailed(Exception exception, DBusConnection bus, ILogger logger)
    {
        LogMessages.CarriedOn(logger, exception, "Could not connect to the accessibility bus.");
        bus.Dispose();
        return Signal.Return<AtSpiServer?>(null);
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

    /// <summary>Makes one attempt to attach to the registry, which is what makes screen readers see the application.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state, which takes the desktop, or <see langword="null"/> to drop it.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>A cold signal giving once whether the registry accepted the application.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<bool> TryEmbed(DBusConnection bus, AtSpiSession? session, ILogger logger) =>
        CarryOnRefused(
            Signal.FromAsync(async token =>
            {
                // Unsubscribing, as the timeout does, cancels the token, which forgets the call so a late answer is dropped.
                ArgumentNullException.ThrowIfNull(bus.UniqueName);
                using var reply = await bus.CallAsync(EmbedCall(bus.UniqueName), token).ConfigureAwait(false);
                session?.SitOn(ReadDesktop(reply));
                return true;
            })
            .Timeout(EmbedTimeout),
            logger);

    /// <summary>Reads the desktop object the registry answers an attach with.</summary>
    /// <param name="reply">The registry's answer.</param>
    /// <returns>The desktop, or <see langword="null"/> when the answer names none.</returns>
    private static AtSpiReference? ReadDesktop(DBusMessage reply)
    {
        var reader = reply.GetBodyReader();
        reader.AlignStruct();
        var name = reader.ReadString();
        var path = reader.ReadObjectPath();
        return name.Length > 0 ? new(name, path) : null;
    }

    /// <summary>Records that the registry did not accept the application yet.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>A signal giving <see langword="false"/>.</returns>
    private static IObservable<bool> NotAcceptedYet(Exception exception, ILogger logger)
    {
        LogMessages.CarriedOn(logger, exception, "The AT-SPI registry did not accept the application yet.");
        return Signal.Return(false);
    }
}
