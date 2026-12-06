// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using TUnit.Core.Interfaces;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// The private D-Bus daemon that is the session bus of the whole test process, with the fake accessibility services a test starts on it.
/// The D-Bus library reads the session bus address once and keeps it, so every test in the process has to use the same daemon.
/// </summary>
[DebuggerDisplay("AccessibilityBusFixture: {Bus?.Address}")]
public sealed class AccessibilityBusFixture : IAsyncInitializer
{
    /// <summary>How long to wait for a name to be released.</summary>
    private static readonly TimeSpan FreeTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How often to check whether a name has been released.</summary>
    private static readonly TimeSpan FreeCheck = TimeSpan.FromMilliseconds(20);

    /// <summary>Gets the private daemon, or <see langword="null"/> when <c>dbus-daemon</c> is not installed.</summary>
    internal PrivateBus? Bus { get; private set; }

    /// <inheritdoc/>
    public Task InitializeAsync()
    {
        Bus = SessionBusHost.Bus;
        return Task.CompletedTask;
    }

    /// <summary>Waits until the previous test's service has let go of its name, which the bus does a moment after the connection closes.</summary>
    /// <param name="connection">A connection to the bus.</param>
    /// <param name="name">The well known name.</param>
    /// <returns>A task that finishes when the name has no owner.</returns>
    internal static async Task WaitUntilFreeAsync(DBusConnection connection, string name)
    {
        using var timeout = new CancellationTokenSource(FreeTimeout);
        using var timer = new PeriodicTimer(FreeCheck);
        while (await HasOwnerAsync(connection, name).ConfigureAwait(false))
        {
            _ = await timer.WaitForNextTickAsync(timeout.Token).ConfigureAwait(false);
        }
    }

    /// <summary>Starts the fake <c>org.a11y.Bus</c> service for one test.</summary>
    /// <param name="enabled">Whether assistive technology is on.</param>
    /// <returns>The service, which releases its name when disposed.</returns>
    internal Task<RunningService> StartBusServiceAsync(bool enabled) => StartBusServiceAsync(enabled, Bus!.Address);

    /// <summary>Starts the fake <c>org.a11y.Bus</c> service for one test, handing out a chosen address as the accessibility bus.</summary>
    /// <param name="enabled">Whether assistive technology is on.</param>
    /// <param name="address">The address handed out.</param>
    /// <returns>The service, which releases its name when disposed.</returns>
    internal async Task<RunningService> StartBusServiceAsync(bool enabled, string address)
    {
        var connection = await Bus!.ConnectAsync().ConfigureAwait(false);
        await WaitUntilFreeAsync(connection, "org.a11y.Bus").ConfigureAwait(false);
        var service = await FakeAccessibilityServices.StartBusServiceAsync(connection, address, enabled).ConfigureAwait(false);
        return new(connection, service);
    }

    /// <summary>Starts the fake registry for one test.</summary>
    /// <returns>The registry, which releases its name when disposed.</returns>
    internal async Task<RunningService> StartRegistryAsync()
    {
        var connection = await Bus!.ConnectAsync().ConfigureAwait(false);
        await WaitUntilFreeAsync(connection, "org.a11y.atspi.Registry").ConfigureAwait(false);
        var registry = await FakeAccessibilityServices.StartRegistryAsync(connection).ConfigureAwait(false);
        return new(connection, registry);
    }

    /// <summary>Asks the bus whether a name has an owner.</summary>
    /// <param name="connection">A connection to the bus.</param>
    /// <param name="name">The well known name.</param>
    /// <returns>Whether the name has an owner.</returns>
    private static Task<bool> HasOwnerAsync(DBusConnection connection, string name)
    {
        MessageBuffer message;
        using (var writer = connection.GetMessageWriter())
        {
            writer.WriteMethodCallHeader("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "NameHasOwner", "s");
            writer.WriteString(name);
            message = writer.CreateMessage();
        }

        return connection.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadBool());
    }

    /// <summary>A fake service and the connection that owns its name.</summary>
    /// <param name="Connection">The connection.</param>
    /// <param name="Service">The service.</param>
    [DebuggerDisplay("RunningService")]
    internal sealed record RunningService(DBusConnection Connection, FakeAccessibilityServices Service) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => Connection.Dispose();
    }
}
