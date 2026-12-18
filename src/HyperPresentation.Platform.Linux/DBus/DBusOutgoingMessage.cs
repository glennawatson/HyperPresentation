// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>A message written and waiting to be sent, in the buffer its writer rented; sending it, or dropping it, returns the buffer.</summary>
[DebuggerDisplay("DBusOutgoingMessage: {Length} bytes")]
public sealed class DBusOutgoingMessage : IDisposable
{
    /// <summary>The rented buffer; empty once returned.</summary>
    private byte[] _buffer;

    /// <summary>Initializes a new instance of the <see cref="DBusOutgoingMessage"/> class.</summary>
    /// <param name="buffer">The rented buffer, which the message now owns.</param>
    /// <param name="length">The bytes of the message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is negative or longer than the buffer.</exception>
    public DBusOutgoingMessage(byte[] buffer, int length)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, buffer.Length);
        _buffer = buffer;
        Length = length;
    }

    /// <summary>Gets the bytes of the message.</summary>
    public int Length { get; }

    /// <summary>Gets the message's bytes.</summary>
    public ReadOnlyMemory<byte> Bytes => _buffer.AsMemory(0, Length);

    /// <summary>Returns the buffer, once; only the message's one owner, the writer loop or whoever drops it, disposes it.</summary>
    public void Dispose()
    {
        if (_buffer.Length == 0)
        {
            return;
        }

        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = [];
    }

    /// <summary>Fills in the serial, which the connection gives each message as it is sent.</summary>
    /// <param name="serial">The serial.</param>
    /// <exception cref="InvalidOperationException">The message is too short to hold a serial, or has been disposed.</exception>
    public void SetSerial(uint serial)
    {
        if (_buffer.Length < DBusProtocol.SerialOffset + sizeof(uint) || Length < DBusProtocol.SerialOffset + sizeof(uint))
        {
            throw new InvalidOperationException("The message is too short to hold a serial.");
        }

        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(DBusProtocol.SerialOffset), serial);
    }
}
