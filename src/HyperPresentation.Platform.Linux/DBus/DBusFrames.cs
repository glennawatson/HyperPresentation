// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Reads the numbers that frame a D-Bus message.</summary>
internal static class DBusFrames
{
    /// <summary>Reads a 32 bit number in a byte order.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="bigEndian">Whether they are big-endian.</param>
    /// <returns>The number.</returns>
    internal static uint ReadUInt32(ReadOnlySpan<byte> bytes, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);

    /// <summary>Makes the failure for a connection that closes inside a message.</summary>
    /// <returns>The failure.</returns>
    internal static IOException ClosedInsideMessage() => new("The bus closed the connection inside a message.");
}
