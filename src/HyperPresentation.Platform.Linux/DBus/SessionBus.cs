// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Connects to the session bus.</summary>
public static class SessionBus
{
    /// <summary>Connects to the session bus, returning <see langword="null"/> when none is available.</summary>
    /// <returns>The connection, owned by the caller.</returns>
    /// <remarks>The address is read from the environment on each subscription, so a session started or changed later is seen.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<DBusConnection?> TryConnect() => new DeferSignal<DBusConnection?>(static () => TryConnect(DBusAddress.Session()));

    /// <summary>Connects to a session bus, returning <see langword="null"/> when there is no address or the bus cannot be reached.</summary>
    /// <param name="address">The address, or <see langword="null"/>.</param>
    /// <returns>The connection, owned by the caller.</returns>
    public static IObservable<DBusConnection?> TryConnect(string? address)
    {
        if (address is null)
        {
            return new ImmediateReturnSignal<DBusConnection?>(null);
        }

        var connection = new DBusConnection(address);
        return new RecoverSignal<DBusConnection?, IOException>(
            new FromAsyncSignal<DBusConnection?>(async token =>
            {
                await connection.ConnectAsync(token).ConfigureAwait(false);
                return connection;
            }),
            _ =>
            {
                connection.Dispose();
                return new ImmediateReturnSignal<DBusConnection?>(null);
            });
    }
}
