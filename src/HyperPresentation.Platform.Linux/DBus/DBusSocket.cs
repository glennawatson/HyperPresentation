// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// The socket to a bus: it connects, signs in with the EXTERNAL mechanism, which proves who the process is from the socket itself,
/// and then carries whole messages. Receiving fills one rented buffer and hands each message its own rented buffer.
/// </summary>
[DebuggerDisplay("DBusSocket: {_end - _start} bytes buffered")]
public sealed class DBusSocket : IDisposable
{
    /// <summary>The bytes rented for receiving before the buffer grows.</summary>
    private const int ReceiveCapacity = 4096;

    /// <summary>The longest line the bus may send while signing in.</summary>
    private const int MaxLineLength = 16_384;

    /// <summary>The start of the bus's answer that accepts the sign-in.</summary>
    private const string Accepted = "OK ";

    /// <summary>The start of the bus's answer that asks for the sign-in's data.</summary>
    private const string DataRequested = "DATA";

    /// <summary>
    /// A zero byte, which the specification asks every client to send first, then the request to sign in with EXTERNAL. It sends no
    /// user id, so the bus answers with an empty challenge and takes the id from the socket.
    /// </summary>
    private static readonly byte[] SignIn = [.. "\0AUTH EXTERNAL\r\n"u8];

    /// <summary>The empty answer to the bus's challenge.</summary>
    private static readonly byte[] EmptyData = [.. "DATA\r\n"u8];

    /// <summary>The line that ends signing in; messages follow it.</summary>
    private static readonly byte[] Begin = [.. "BEGIN\r\n"u8];

    /// <summary>The socket.</summary>
    private readonly Socket _socket;

    /// <summary>The rented buffer of bytes received and not yet read; empty once returned.</summary>
    private byte[] _received = ArrayPool<byte>.Shared.Rent(ReceiveCapacity);

    /// <summary>Where the unread bytes begin.</summary>
    private int _start;

    /// <summary>Where the unread bytes end.</summary>
    private int _end;

    /// <summary>Initializes a new instance of the <see cref="DBusSocket"/> class.</summary>
    /// <param name="socket">The connected socket.</param>
    public DBusSocket(Socket socket)
    {
        ArgumentNullException.ThrowIfNull(socket);
        _socket = socket;
    }

    /// <summary>Gets the end of a line of the sign-in.</summary>
    private static ReadOnlySpan<byte> LineEnd => "\r\n"u8;

    /// <summary>Connects to the first socket of an address that answers.</summary>
    /// <param name="address">The bus address.</param>
    /// <param name="cancellationToken">Stops connecting.</param>
    /// <returns>The connected socket, not yet signed in.</returns>
    /// <exception cref="IOException">The address names no socket, or none answers.</exception>
    public static async Task<DBusSocket> ConnectAsync(string address, CancellationToken cancellationToken)
    {
        var failure = new IOException($"The bus address \"{address}\" names no Unix socket.");
        foreach (var endPoint in DBusAddress.EndPoints(address))
        {
            var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            try
            {
                await socket.ConnectAsync(endPoint, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                socket.Dispose();
                failure = new($"Could not reach the bus at \"{address}\".", ex);
                continue;
            }
            catch
            {
                socket.Dispose();
                throw;
            }

            return new(socket);
        }

        throw failure;
    }

    /// <summary>Gets the length of a whole message from its fixed header.</summary>
    /// <param name="header">The first 16 bytes of the message.</param>
    /// <returns>The length of the header, its padding and the body.</returns>
    /// <exception cref="InvalidDataException">The byte order is unknown or the message is longer than the specification allows.</exception>
    public static int MessageLength(ReadOnlySpan<byte> header)
    {
        var bigEndian = header[0] switch
        {
            DBusProtocol.LittleEndian => false,
            DBusProtocol.BigEndian => true,
            _ => throw new InvalidDataException("The message has no known byte order."),
        };
        var body = ReadUInt32(header[DBusProtocol.BodyLengthOffset..], bigEndian);
        var fields = ReadUInt32(header[DBusProtocol.FieldsLengthOffset..], bigEndian);
        const long alignmentMask = DBusProtocol.StructAlignment - 1;
        var headerLength = (DBusProtocol.FixedHeaderLength + (long)fields + alignmentMask) & ~alignmentMask;
        var length = headerLength + body;
        return length <= DBusProtocol.MaxMessageLength ? (int)length : throw new InvalidDataException("The message is longer than D-Bus allows.");
    }

    /// <summary>Closes the socket and returns the receive buffer; only the one reading calls it, once it has stopped.</summary>
    public void Dispose()
    {
        _socket.Dispose();
        if (_received.Length == 0)
        {
            return;
        }

        ArrayPool<byte>.Shared.Return(_received);
        _received = [];
    }

    /// <summary>Signs in.</summary>
    /// <param name="cancellationToken">Stops signing in.</param>
    /// <returns>A task that completes once the bus has accepted the sign-in.</returns>
    /// <exception cref="IOException">The bus refused the sign-in or closed the connection.</exception>
    public async Task SignInAsync(CancellationToken cancellationToken)
    {
        await SendAsync(SignIn, cancellationToken).ConfigureAwait(false);
        var line = await ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (line.StartsWith(DataRequested, StringComparison.Ordinal))
        {
            await SendAsync(EmptyData, cancellationToken).ConfigureAwait(false);
            line = await ReadLineAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!line.StartsWith(Accepted, StringComparison.Ordinal))
        {
            throw new IOException($"The bus refused to sign in: {line}");
        }

        await SendAsync(Begin, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Receives the next whole message.</summary>
    /// <param name="cancellationToken">Stops receiving.</param>
    /// <returns>The message, or <see langword="null"/> when the bus closed the connection between messages.</returns>
    /// <exception cref="IOException">The bus closed the connection inside a message.</exception>
    /// <exception cref="InvalidDataException">The message is not one D-Bus can send.</exception>
    public async Task<DBusMessage?> ReceiveAsync(CancellationToken cancellationToken)
    {
        if (!await BufferAsync(DBusProtocol.FixedHeaderLength, cancellationToken).ConfigureAwait(false))
        {
            return _start == _end ? null : throw ClosedInsideMessage();
        }

        var length = MessageLength(_received.AsSpan(_start, DBusProtocol.FixedHeaderLength));
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            var filled = Math.Min(length, _end - _start);
            _received.AsSpan(_start, filled).CopyTo(buffer);
            _start += filled;
            while (filled < length)
            {
                var count = await _socket.ReceiveAsync(buffer.AsMemory(filled, length - filled), SocketFlags.None, cancellationToken).ConfigureAwait(false);
                filled += count > 0 ? count : throw ClosedInsideMessage();
            }
        }
        catch
        {
            ArrayPool<byte>.Shared.Return(buffer);
            throw;
        }

        return DBusMessage.Read(buffer, length);
    }

    /// <summary>Sends bytes, all of them.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="cancellationToken">Stops sending.</param>
    /// <returns>A task that completes once every byte is sent.</returns>
    public async Task SendAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        while (!bytes.IsEmpty)
        {
            var sent = await _socket.SendAsync(bytes, SocketFlags.None, cancellationToken).ConfigureAwait(false);
            bytes = bytes[sent..];
        }
    }

    /// <summary>Closes the socket, which ends a receive in progress, and leaves the buffer to the one reading.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Abort() => _socket.Dispose();

    /// <summary>Reads a 32 bit number in a byte order.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="bigEndian">Whether they are big-endian.</param>
    /// <returns>The number.</returns>
    private static uint ReadUInt32(ReadOnlySpan<byte> bytes, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);

    /// <summary>Makes the failure for a connection that closes inside a message.</summary>
    /// <returns>The failure.</returns>
    private static IOException ClosedInsideMessage() => new("The bus closed the connection inside a message.");

    /// <summary>Reads one line of the sign-in.</summary>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <returns>The line, without its end.</returns>
    /// <exception cref="IOException">The line is too long, or the bus closed the connection first.</exception>
    private async Task<string> ReadLineAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var end = _received.AsSpan(_start, _end - _start).IndexOf(LineEnd);
            if (end >= 0)
            {
                var line = Encoding.ASCII.GetString(_received, _start, end);
                _start += end + LineEnd.Length;
                return line;
            }

            if (_end - _start >= MaxLineLength)
            {
                throw new IOException("The bus sent a line too long to be part of signing in.");
            }

            if (!await FillAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new IOException("The bus closed the connection while signing in.");
            }
        }
    }

    /// <summary>Receives until a number of bytes are buffered.</summary>
    /// <param name="count">The bytes needed.</param>
    /// <param name="cancellationToken">Stops receiving.</param>
    /// <returns><see langword="false"/> when the bus closed the connection first.</returns>
    private async Task<bool> BufferAsync(int count, CancellationToken cancellationToken)
    {
        while (_end - _start < count)
        {
            if (!await FillAsync(cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Receives what the socket has into the free end of the buffer, making room first.</summary>
    /// <param name="cancellationToken">Stops receiving.</param>
    /// <returns><see langword="false"/> when the bus closed the connection.</returns>
    private async Task<bool> FillAsync(CancellationToken cancellationToken)
    {
        MakeRoom();
        var count = await _socket.ReceiveAsync(_received.AsMemory(_end), SocketFlags.None, cancellationToken).ConfigureAwait(false);
        _end += count;
        return count > 0;
    }

    /// <summary>Moves the unread bytes to the front of the buffer, and grows it when they fill it.</summary>
    private void MakeRoom()
    {
        var unread = _end - _start;
        if (unread == _received.Length)
        {
            var larger = ArrayPool<byte>.Shared.Rent(_received.Length + ReceiveCapacity);
            _received.AsSpan(_start, unread).CopyTo(larger);
            ArrayPool<byte>.Shared.Return(_received);
            _received = larger;
        }
        else
        {
            _received.AsSpan(_start, unread).CopyTo(_received);
        }

        _start = 0;
        _end = unread;
    }
}
