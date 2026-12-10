// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Connects to the session bus.</summary>
internal static class SessionBus
{
    /// <summary>The environment variable that holds the session bus address.</summary>
    private const string SessionAddressVariable = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>Connects to the session bus, returning <see langword="null"/> when none is available.</summary>
    /// <returns>The connection, owned by the caller.</returns>
    /// <remarks>The library reads the variable once for the whole process, so the variable is read again here to see a session started or changed later.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<DBusConnection?> TryConnect() =>
        Signal.Defer(static () => TryConnect(AddressOf(Environment.GetEnvironmentVariable(SessionAddressVariable), DBusAddress.Session)));

    /// <summary>Connects to a session bus, returning <see langword="null"/> when there is no address or the bus cannot be reached.</summary>
    /// <param name="address">The address, or <see langword="null"/>.</param>
    /// <returns>The connection, owned by the caller.</returns>
    internal static IObservable<DBusConnection?> TryConnect(string? address)
    {
        if (address is null)
        {
            return Signal.Return<DBusConnection?>(null);
        }

        var connection = new DBusConnection(address);

        // The D-Bus library's own async connect, awaited once here.
        return Signal.FromAsync(async () =>
            {
                await connection.ConnectAsync().ConfigureAwait(false);
                return (DBusConnection?)connection;
            })
            .Catch<DBusConnection?, DBusConnectionException>(_ =>
            {
                connection.Dispose();
                return Signal.Return<DBusConnection?>(null);
            });
    }

    /// <summary>Picks the session bus address: the variable as it is now, else the address the library read when the process started.</summary>
    /// <param name="variable">The variable's value, or <see langword="null"/>.</param>
    /// <param name="atStart">The address the library read, or <see langword="null"/>.</param>
    /// <returns>The address, or <see langword="null"/> when there is none.</returns>
    internal static string? AddressOf(string? variable, string? atStart)
    {
        if (!string.IsNullOrEmpty(variable))
        {
            return variable;
        }

        return string.IsNullOrEmpty(atStart) ? null : atStart;
    }
}
