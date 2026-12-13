// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>A private D-Bus daemon for a test, so a test can talk D-Bus without touching the desktop's session.</summary>
[DebuggerDisplay("PrivateBus: {Address}")]
internal sealed class PrivateBus : IAsyncDisposable
{
    /// <summary>The settings of the daemon: a session bus on a socket in the temporary folder, open to every program of the user, with no services to start.</summary>
    private const string BusConfiguration =
        """
        <busconfig>
          <type>session</type>
          <listen>unix:tmpdir=/tmp</listen>
          <auth>EXTERNAL</auth>
          <policy context="default">
            <allow send_destination="*" eavesdrop="true"/>
            <allow eavesdrop="true"/>
            <allow own="*"/>
          </policy>
        </busconfig>
        """;

    /// <summary>How long the daemon may take to print its address.</summary>
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The daemon process.</summary>
    private readonly Process _daemon;

    /// <summary>One once the bus is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PrivateBus"/> class.</summary>
    /// <param name="daemon">The daemon process.</param>
    /// <param name="address">The address clients connect to.</param>
    private PrivateBus(Process daemon, string address)
    {
        _daemon = daemon;
        Address = address;
    }

    /// <summary>Gets the address clients connect to.</summary>
    internal string Address { get; }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        // A test can stop the bus early to see how its clients cope, and then dispose it again at the end.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (!_daemon.HasExited)
        {
            _daemon.Kill(true);
        }

        await _daemon.WaitForExitAsync().ConfigureAwait(false);
        _daemon.Dispose();
    }

    /// <summary>Starts a daemon.</summary>
    /// <returns>The bus, or <see langword="null"/> when <c>dbus-daemon</c> is not installed.</returns>
    internal static async Task<PrivateBus?> TryStartAsync()
    {
        // The bus gets its own settings, which list no folders of services to start, so a request to a name nobody owns is an error and
        // never starts the desktop's real accessibility bus launcher.
        var configuration = Path.Combine(Path.GetTempPath(), $"hyperpresentation-bus-{Guid.NewGuid():N}.conf");
        await File.WriteAllTextAsync(configuration, BusConfiguration).ConfigureAwait(false);
        var info = new ProcessStartInfo("dbus-daemon", ["--config-file", configuration, "--nofork", "--print-address=1"]) { RedirectStandardOutput = true, UseShellExecute = false };
        Process? daemon;
        try
        {
            daemon = Process.Start(info);
        }
        catch (Win32Exception)
        {
            File.Delete(configuration);
            return null;
        }

        if (daemon is null)
        {
            File.Delete(configuration);
            return null;
        }

        using var timeout = new CancellationTokenSource(StartTimeout);
        var address = await daemon.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false);

        // The daemon prints its address once it has read its settings.
        File.Delete(configuration);
        if (string.IsNullOrWhiteSpace(address))
        {
            daemon.Kill(true);
            daemon.Dispose();
            return null;
        }

        return new(daemon, address.Trim());
    }

    /// <summary>Connects a client to the bus.</summary>
    /// <returns>The connection, owned by the caller.</returns>
    internal async Task<DBusConnection> ConnectAsync()
    {
        var connection = new DBusConnection(Address);
        await connection.ConnectAsync(CancellationToken.None).ConfigureAwait(false);
        return connection;
    }
}
