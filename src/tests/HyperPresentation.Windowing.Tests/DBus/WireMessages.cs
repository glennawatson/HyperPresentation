// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Turns message bytes into the received messages the client reads, as the socket does.</summary>
internal static class WireMessages
{
    /// <summary>Reads a message from its bytes, in a rented buffer as the socket hands it over.</summary>
    /// <param name="bytes">The whole message.</param>
    /// <returns>The message, which the caller disposes.</returns>
    internal static DBusMessage Read(ReadOnlySpan<byte> bytes)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(bytes.Length);
        bytes.CopyTo(buffer);
        return DBusMessage.Read(buffer, bytes.Length);
    }

    /// <summary>Reads a message the client's writer made, giving it a serial first as sending does.</summary>
    /// <param name="message">The written message, which is disposed.</param>
    /// <param name="serial">The serial.</param>
    /// <returns>The message as the other side receives it.</returns>
    internal static DBusMessage Receive(DBusOutgoingMessage message, uint serial)
    {
        using (message)
        {
            message.SetSerial(serial);
            return Read(message.Bytes.Span);
        }
    }

    /// <summary>Gives the bytes of a message the client's writer made, with a serial.</summary>
    /// <param name="message">The written message, which is disposed.</param>
    /// <param name="serial">The serial.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Bytes(DBusOutgoingMessage message, uint serial)
    {
        using (message)
        {
            message.SetSerial(serial);
            return message.Bytes.ToArray();
        }
    }

    /// <summary>Wraps bytes as a message ready to send, in a rented buffer as the writer makes them.</summary>
    /// <param name="bytes">The whole message.</param>
    /// <returns>The message.</returns>
    internal static DBusOutgoingMessage Outgoing(ReadOnlySpan<byte> bytes)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(bytes.Length);
        bytes.CopyTo(buffer);
        return new(buffer, bytes.Length);
    }
}
