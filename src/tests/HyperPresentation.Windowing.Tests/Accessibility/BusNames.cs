// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Claims and checks well-known names on a test bus, as the services the tests stand in for do.</summary>
internal static class BusNames
{
    /// <summary>The bus method that claims a name.</summary>
    private const string RequestNameMethod = "RequestName";

    /// <summary>The bus method that says whether a name is owned.</summary>
    private const string NameHasOwnerMethod = "NameHasOwner";

    /// <summary>Claims a name for a connection.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="name">The name.</param>
    /// <returns>A task that completes once the bus has answered.</returns>
    internal static async Task RequestAsync(DBusConnection connection, string name)
    {
        using var reply = await connection.CallAsync(RequestNameCall(name), CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>Asks the bus whether a name has an owner.</summary>
    /// <param name="connection">The connection that asks.</param>
    /// <param name="name">The name.</param>
    /// <returns>Whether it is owned.</returns>
    internal static Task<bool> HasOwnerAsync(DBusConnection connection, string name) =>
        connection.CallAsync(NameHasOwnerCall(name), static reply => reply.GetBodyReader().ReadBool(), CancellationToken.None);

    /// <summary>Writes the call that claims a name, with no flags.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage RequestNameCall(string name)
    {
        using var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, DBusProtocol.BusInterface, RequestNameMethod, "su");
        writer.WriteString(name);
        writer.WriteUInt32(0);
        return writer.CreateMessage();
    }

    /// <summary>Writes the call that asks whether a name is owned.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage NameHasOwnerCall(string name)
    {
        using var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, DBusProtocol.BusInterface, NameHasOwnerMethod, DBusProtocol.StringSignature);
        writer.WriteString(name);
        return writer.CreateMessage();
    }
}
