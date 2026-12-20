// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Linux;

/// <summary>
/// Hears the system on Linux over D-Bus: the desktop portals for preferences, power saving and the end of the session, and logind for
/// sleep. A part that is not there is left out, and the rest goes on. Notices arrive on the bus's reading thread.
/// </summary>
[DebuggerDisplay("LinuxSystemMonitor: {Preferences}")]
public sealed class LinuxSystemMonitor : ISystemMonitor
{
    /// <summary>The desktop portal's bus name.</summary>
    internal const string PortalName = "org.freedesktop.portal.Desktop";

    /// <summary>The desktop portal's object.</summary>
    internal const string PortalPath = "/org/freedesktop/portal/desktop";

    /// <summary>The settings portal.</summary>
    internal const string SettingsInterface = "org.freedesktop.portal.Settings";

    /// <summary>The inhibit portal.</summary>
    internal const string InhibitInterface = "org.freedesktop.portal.Inhibit";

    /// <summary>The properties interface.</summary>
    internal const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>The end of the path of the request that refuses a log out.</summary>
    internal const string InhibitToken = "hyperpresentation_inhibit";

    /// <summary>The login manager's bus name.</summary>
    private const string LoginName = "org.freedesktop.login1";

    /// <summary>The login manager's object.</summary>
    private const string LoginPath = "/org/freedesktop/login1";

    /// <summary>The login manager's interface.</summary>
    private const string LoginInterface = "org.freedesktop.login1.Manager";

    /// <summary>The session state of a session that carries on.</summary>
    private const uint Running = 1;

    /// <summary>The session state of a session asking apps whether it may end.</summary>
    private const uint QueryEnd = 2;

    /// <summary>Holds the preferences and sends the notices.</summary>
    private readonly SystemNotices _notices;

    /// <summary>Stops the connecting when the monitor is closed.</summary>
    private readonly CancellationTokenSource _cancel = new();

    /// <summary>Guards the settings and the connections.</summary>
    private readonly Lock _gate = new();

    /// <summary>The language and region, which Linux fixes when the app starts.</summary>
    private readonly string _locale = CultureInfo.CurrentUICulture.Name;

    /// <summary>The bus connections in use.</summary>
    private readonly List<IDisposable> _connections = [];

    /// <summary>What the portals have said.</summary>
    private LinuxSettings _settings = LinuxSettings.Unknown;

    /// <summary>The request refusing a log out, while there is one.</summary>
    private string? _inhibit;

    /// <summary>Whether the monitor is closed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="LinuxSystemMonitor"/> class, which connects without holding up the caller.</summary>
    /// <param name="sessionAddress">The session bus, or <see langword="null"/> when there is none.</param>
    /// <param name="systemAddress">The system bus, or <see langword="null"/> when there is none.</param>
    public LinuxSystemMonitor(string? sessionAddress, string? systemAddress)
    {
        _notices = new(_settings.ToPreferences(_locale));
        Started = Task.WhenAll(
            ConnectAsync(sessionAddress, WatchSessionAsync, _cancel.Token),
            ConnectAsync(systemAddress, WatchSystemAsync, _cancel.Token));
    }

    /// <summary>Gets the task that ends once both buses have been asked, or given up on.</summary>
    public Task Started { get; }

    /// <inheritdoc/>
    public SystemPreferences Preferences => _notices.Preferences;

    /// <inheritdoc/>
    public IObservable<SystemPreferences> PreferencesChanged => _notices.PreferencesChanged;

    /// <inheritdoc/>
    public IObservable<SystemNotice> Suspending => _notices.Suspending;

    /// <inheritdoc/>
    public IObservable<RxVoid> Resumed => _notices.Resumed;

    /// <inheritdoc/>
    public IObservable<SystemNotice> SessionEnding => _notices.SessionEnding;

    /// <summary>Opens a monitor on this session's buses.</summary>
    /// <returns>The monitor.</returns>
    public static LinuxSystemMonitor ForSession()
    {
        var system = Environment.GetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS");
        return new(DBusAddress.Session(), string.IsNullOrEmpty(system) ? "unix:path=/var/run/dbus/system_bus_socket" : system);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        _cancel.Cancel();
        foreach (var connection in _connections)
        {
            connection.Dispose();
        }

        _cancel.Dispose();
        _notices.Dispose();
    }

    /// <summary>Connects to a bus and watches it, or gives up.</summary>
    /// <param name="address">The bus's address, or <see langword="null"/> when there is none.</param>
    /// <param name="watch">Subscribes on the connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task ConnectAsync(string? address, Func<DBusConnection, CancellationToken, Task> watch, CancellationToken cancellationToken)
    {
        if (address is null)
        {
            return;
        }

        var connection = new DBusConnection(address);

        // Kept before the first await, so on the constructor's thread: Dispose always finds it.
        _connections.Add(connection);
        try
        {
            await connection.ConnectAsync(cancellationToken).ConfigureAwait(false);
            await watch(connection, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or InvalidDataException or DBusErrorException)
        {
            // There is no bus to hear, or the monitor was closed while it connected.
            connection.Dispose();
        }
    }

    /// <summary>Watches logind for sleep.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task WatchSystemAsync(DBusConnection connection, CancellationToken cancellationToken) =>
        _ = await connection.SubscribeAsync(
            new(LoginName, LoginPath, LoginInterface, "PrepareForSleep"),
            OnPrepareForSleep,
            static _ => { },
            cancellationToken).ConfigureAwait(false);

    /// <summary>Watches the portals on the session bus.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task WatchSessionAsync(DBusConnection connection, CancellationToken cancellationToken)
    {
        await SystemMonitorCalls.TryAsync(token => WatchSettingsAsync(connection, token), cancellationToken).ConfigureAwait(false);
        await SystemMonitorCalls.TryAsync(token => WatchPowerAsync(connection, token), cancellationToken).ConfigureAwait(false);
        await SystemMonitorCalls.TryAsync(token => WatchSessionEndAsync(connection, token), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Watches the preferences.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task WatchSettingsAsync(DBusConnection connection, CancellationToken cancellationToken)
    {
        _ = await connection.SubscribeAsync(
            new(PortalName, PortalPath, SettingsInterface, "SettingChanged"),
            OnSettingChanged,
            static _ => { },
            cancellationToken).ConfigureAwait(false);
        using var reply = await connection.CallAsync(SystemMonitorCalls.ReadAllCall(), cancellationToken).ConfigureAwait(false);
        OnAllSettings(reply);
    }

    /// <summary>Watches the power saver.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task WatchPowerAsync(DBusConnection connection, CancellationToken cancellationToken)
    {
        _ = await connection.SubscribeAsync(
            new(PortalName, PortalPath, PropertiesInterface, "PropertiesChanged"),
            OnPropertiesChanged,
            static _ => { },
            cancellationToken).ConfigureAwait(false);
        using var reply = await connection.CallAsync(SystemMonitorCalls.PowerSavingCall(), cancellationToken).ConfigureAwait(false);
        OnPowerSaving(reply);
    }

    /// <summary>Watches for the end of the session.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    private async Task WatchSessionEndAsync(DBusConnection connection, CancellationToken cancellationToken)
    {
        _ = await connection.SubscribeAsync(
            new(PortalName, PortalPath, InhibitInterface, "StateChanged"),
            signal => OnSessionState(connection, signal),
            static _ => { },
            cancellationToken).ConfigureAwait(false);
        using var reply = await connection.CallAsync(SystemMonitorCalls.CreateMonitorCall(), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Takes new settings.</summary>
    /// <param name="settings">The settings.</param>
    private void Apply(LinuxSettings settings)
    {
        // The readers give the same instance back when a signal changes nothing, which most signals do.
        if (ReferenceEquals(settings, _settings))
        {
            return;
        }

        _settings = settings;
        _notices.Update(settings.ToPreferences(_locale));
    }

    /// <summary>Takes the reply with every setting.</summary>
    /// <param name="reply">The reply.</param>
    private void OnAllSettings(DBusMessage reply)
    {
        var reader = reply.GetBodyReader();
        lock (_gate)
        {
            Apply(LinuxSettingsReader.ReadAll(_settings, ref reader));
        }
    }

    /// <summary>Takes a changed setting.</summary>
    /// <param name="signal">The signal.</param>
    private void OnSettingChanged(DBusMessage signal)
    {
        var reader = signal.GetBodyReader();
        lock (_gate)
        {
            try
            {
                Apply(LinuxSettingsReader.ReadChanged(_settings, ref reader));
            }
            catch (InvalidDataException)
            {
                // A signal that cannot be read is left out; throwing would end the subscription.
            }
        }
    }

    /// <summary>Takes changed power properties.</summary>
    /// <param name="signal">The signal.</param>
    private void OnPropertiesChanged(DBusMessage signal)
    {
        var reader = signal.GetBodyReader();
        lock (_gate)
        {
            try
            {
                Apply(LinuxSettingsReader.ReadPropertiesChanged(_settings, ref reader));
            }
            catch (InvalidDataException)
            {
                // A signal that cannot be read is left out; throwing would end the subscription.
            }
        }
    }

    /// <summary>Takes the reply with the power saver's state.</summary>
    /// <param name="reply">The reply.</param>
    private void OnPowerSaving(DBusMessage reply)
    {
        var reader = reply.GetBodyReader();
        var saving = reader.ReadVariantBool();
        lock (_gate)
        {
            Apply(_settings with { PowerSaving = saving });
        }
    }

    /// <summary>Passes on sleep and waking.</summary>
    /// <param name="signal">The signal.</param>
    private void OnPrepareForSleep(DBusMessage signal)
    {
        var reader = signal.GetBodyReader();
        if (signal.Signature == "b")
        {
            if (reader.ReadBool())
            {
                _ = _notices.Suspend(null);
            }
            else
            {
                _notices.Resume();
            }
        }
    }

    /// <summary>Follows the session's state.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="signal">The signal.</param>
    private void OnSessionState(DBusConnection connection, DBusMessage signal)
    {
        var reader = signal.GetBodyReader();
        string session;
        uint state;
        try
        {
            state = LinuxSettingsReader.ReadSessionState(ref reader, out session);
        }
        catch (InvalidDataException)
        {
            return;
        }

        if (state == QueryEnd)
        {
            _ = _notices.EndSession(notice => Respond(connection, session, notice.Cancel));
        }
        else if (state == Running)
        {
            Release(connection);
        }
    }

    /// <summary>Answers the portal's question about ending the session.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="session">The monitor session's path.</param>
    /// <param name="refuse">Whether the app asked the session not to end.</param>
    private void Respond(DBusConnection connection, string session, bool refuse)
    {
        // The inhibit goes first: the portal asks for it before the answer that lets the session carry on asking.
        if (refuse)
        {
            // Signals come only once the bus has given the connection its name.
            var name = connection.UniqueName!;
            _ = connection.TrySend(SystemMonitorCalls.InhibitCall());
            Volatile.Write(ref _inhibit, $"{PortalPath}/request/{name[1..].Replace('.', '_')}/{InhibitToken}");
        }

        _ = connection.TrySend(SystemMonitorCalls.QueryEndResponseCall(session));
    }

    /// <summary>Lifts a refusal once the session carries on.</summary>
    /// <param name="connection">The connection.</param>
    private void Release(DBusConnection connection)
    {
        if (Interlocked.Exchange(ref _inhibit, null) is { } request)
        {
            _ = connection.TrySend(SystemMonitorCalls.CloseRequestCall(request));
        }
    }
}
