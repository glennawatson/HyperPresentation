// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Makes calls to the message bus itself.</summary>
internal static class DBusBusCalls
{
    /// <summary>Writes a call of a method of the bus itself, with one string argument or none.</summary>
    /// <param name="member">The method.</param>
    /// <param name="argument">The argument, or <see langword="null"/> for none.</param>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage BusCall(string member, string? argument)
    {
        var signature = argument is null ? null : DBusProtocol.StringSignature;
        var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, DBusProtocol.BusInterface, member, signature);
        try
        {
            if (argument is not null)
            {
                writer.WriteString(argument);
            }

            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
