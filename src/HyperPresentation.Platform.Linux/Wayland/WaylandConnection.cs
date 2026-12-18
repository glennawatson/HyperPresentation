// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>A client connection to a Wayland compositor: it sends the requests built in <see cref="Writer"/> and reads events into a reused buffer.</summary>
[System.Diagnostics.DebuggerDisplay("WaylandConnection: {_receivedLength} bytes waiting, next id {_nextId}")]
public sealed class WaylandConnection : IDisposable
{
    /// <summary>The socket level for control messages.</summary>
    public static readonly int SocketLevel = 1;

    /// <summary>The control message type that passes descriptors.</summary>
    public static readonly int RightsType = 1;

    /// <summary>The offset of the level in a control message.</summary>
    public static readonly int LevelOffset = 8;

    /// <summary>The offset of the type in a control message.</summary>
    public static readonly int TypeOffset = 12;

    /// <summary>The offset of the descriptor in a control message.</summary>
    public static readonly int DataOffset = 16;

    /// <summary>How long a compositor has to take a connection.</summary>
    private const int ConnectTimeoutMilliseconds = 2000;

    /// <summary>The receive buffer size in bytes.</summary>
    private const int ReceiveCapacity = 64 * 1024;

    /// <summary>The environment variable that names an already connected socket by its descriptor.</summary>
    private const string SocketVariable = "WAYLAND_SOCKET";

    /// <summary>
    /// Set to the process id once the handed socket is taken and the variable unset, as libwayland does, so a later window of this process
    /// still knows its session is a Wayland one, and a child process does not.
    /// </summary>
    private const string SocketTakenVariable = "HYPERPRESENTATION_WAYLAND_SOCKET_TAKEN";

    /// <summary>The socket.</summary>
    private readonly Socket _socket;

    /// <summary>The file descriptors the compositor sent that no event has claimed yet, oldest first.</summary>
    private readonly Queue<int> _descriptors = new();

    /// <summary>The bytes received and not yet handled.</summary>
    private readonly byte[] _received = new byte[ReceiveCapacity];

    /// <summary>How many bytes of <see cref="_received"/> are in use.</summary>
    private int _receivedLength;

    /// <summary>One after a clean end of the stream, observed by the frame backend.</summary>
    private int _ended;

    /// <summary>One while draining data that arrived before a hangup.</summary>
    private int _drainingEnd;

    /// <summary>The next object id to give out.</summary>
    private uint _nextId = 1;

    /// <summary>Initializes a new instance of the <see cref="WaylandConnection"/> class.</summary>
    /// <param name="path">The socket path.</param>
    private WaylandConnection(string path)
    {
        _socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            // connect waits for ever on a compositor that accepts nothing and whose queue is full; the send time limit bounds it.
            _socket.SendTimeout = ConnectTimeoutMilliseconds;
            _socket.Connect(new UnixDomainSocketEndPoint(path));
            _socket.SendTimeout = 0;
        }
        catch
        {
            _socket.Dispose();
            throw;
        }
    }

    /// <summary>Initializes a new instance of the <see cref="WaylandConnection"/> class on a socket already connected.</summary>
    /// <param name="connected">The socket.</param>
    private WaylandConnection(Socket connected) => _socket = connected;

    /// <summary>Gets the writer for building requests. Call <see cref="Flush"/> to send them.</summary>
    public WaylandMessageWriter Writer { get; } = new();

    /// <summary>Gets the descriptor of the socket, so a poller can wait on it.</summary>
    public Socket Socket => _socket;

    /// <summary>Gets a value indicating whether the compositor has ended the stream at an event boundary.</summary>
    public bool Ended => Volatile.Read(ref _ended) != 0;

    /// <summary>Gets whether the connection can still send requests.</summary>
    public bool CanSend => !Ended && Volatile.Read(ref _drainingEnd) == 0;

    /// <summary>
    /// Connects to the compositor named by the environment: the socket <c>WAYLAND_SOCKET</c> hands over, which serves one connection,
    /// or the one <c>WAYLAND_DISPLAY</c> names.
    /// </summary>
    /// <returns>The connection, or <see langword="null"/> when no compositor is reachable.</returns>
    public static WaylandConnection? TryConnect()
    {
        if (int.TryParse(Environment.GetEnvironmentVariable(SocketVariable), NumberStyles.None, CultureInfo.InvariantCulture, out var descriptor))
        {
            Environment.SetEnvironmentVariable(SocketVariable, null);
            Environment.SetEnvironmentVariable(SocketTakenVariable, Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            return TryAdopt(descriptor);
        }

        var name = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var path = Path.IsPathRooted(name) ? name : Path.Combine(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? string.Empty, name);
        try
        {
            return new(path);
        }
        catch (SocketException)
        {
            return null;
        }
    }

    /// <summary>Tells whether this process already took the socket <c>WAYLAND_SOCKET</c> handed it.</summary>
    /// <returns><see langword="true"/> when it did.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool HasTakenSocket() =>
        string.Equals(Environment.GetEnvironmentVariable(SocketTakenVariable), Environment.ProcessId.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>Keeps the file descriptors in the control data of a received message, in the order they were sent.</summary>
    /// <param name="control">The control data the kernel wrote.</param>
    /// <param name="descriptors">Receives the descriptors.</param>
    public static void ReadDescriptors(ReadOnlySpan<byte> control, Queue<int> descriptors)
    {
        var size = 0;

        // Control messages are padded to the size of a pointer.
        for (var offset = 0; offset + DataOffset <= control.Length; offset += (size + nuint.Size - 1) & ~(nuint.Size - 1))
        {
            var message = control[offset..];

            // The kernel keeps each message within the control data it wrote, but the length is bounded here too, as a longer one would
            // read, or step, outside the buffer.
            size = (int)Math.Min(MemoryMarshal.Read<nuint>(message), (nuint)message.Length);
            if (size < DataOffset)
            {
                return;
            }

            if (MemoryMarshal.Read<int>(message[LevelOffset..]) != SocketLevel || MemoryMarshal.Read<int>(message[TypeOffset..]) != RightsType)
            {
                continue;
            }

            for (var at = DataOffset; at + sizeof(int) <= size; at += sizeof(int))
            {
                descriptors.Enqueue(MemoryMarshal.Read<int>(message[at..]));
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _socket.Dispose();
        while (_descriptors.TryDequeue(out var descriptor))
        {
            _ = NativeMethods.Close(descriptor);
        }
    }

    /// <summary>Gives out the next object id for a new object.</summary>
    /// <returns>The id.</returns>
    public uint NewId() => ++_nextId;

    /// <summary>Sends everything built in the writer.</summary>
    public void Flush()
    {
        if (CanSend)
        {
            _ = _socket.Send(Writer.Written);
        }

        Writer.Clear();
    }

    /// <summary>Sends everything built in the writer with a file descriptor attached to it.</summary>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <exception cref="IOException">The compositor connection did not take the whole request.</exception>
    public void FlushWithDescriptor(int descriptor)
    {
        if (!CanSend)
        {
            Writer.Clear();
            return;
        }

        WaylandTransfers.Send(_socket, Writer.Written, descriptor);
        Writer.Clear();
    }

    /// <summary>Waits for data, reads what has arrived and hands each whole event to the handler.</summary>
    /// <param name="timeoutMilliseconds">How long to wait for data, 0 to only read what is there, or -1 to wait without limit.</param>
    /// <param name="wake">The wake-up that can end the wait early.</param>
    /// <param name="handler">Receives each event.</param>
    /// <returns><see langword="true"/> when at least one event was handled.</returns>
    /// <exception cref="EndOfStreamException">The compositor closed the connection in the middle of an event.</exception>
    public bool Pump(int timeoutMilliseconds, EventWake wake, WaylandMessageHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (Ended || !wake.Wait((int)_socket.Handle, timeoutMilliseconds, out var hangup))
        {
            return false;
        }

        // A final batch can contain events that would normally send replies, even though the peer is gone.
        if (hangup)
        {
            Volatile.Write(ref _drainingEnd, 1);
        }

        var handled = false;
        do
        {
            var count = Receive();
            if (count == 0)
            {
                AcceptEnd();
                return handled;
            }

            // The poll said the socket was readable, but a spurious wake-up gives a count below zero and adds nothing.
            _receivedLength += Math.Max(0, count);
            handled |= Dispatch(handler);
        }
        while (hangup);

        return handled;
    }

    /// <summary>Takes the oldest file descriptor the compositor sent that no event has claimed yet.</summary>
    /// <param name="descriptor">Receives the descriptor, which the caller must close.</param>
    /// <returns><see langword="true"/> when there was one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryTakeDescriptor(out int descriptor) => _descriptors.TryDequeue(out descriptor);

    /// <summary>Takes a connected socket handed to the process.</summary>
    /// <param name="descriptor">Its descriptor.</param>
    /// <returns>The connection, or <see langword="null"/> when the descriptor is no socket.</returns>
    private static WaylandConnection? TryAdopt(int descriptor)
    {
        // Asked first through a handle that does not own the descriptor, so one that is no socket is left as it was.
        try
        {
            using var asked = new Socket(new SafeSocketHandle(descriptor, false));
        }
        catch (SocketException)
        {
            return null;
        }

        // A socket handed over may have been left non-blocking, and setting the mode both ways is what makes .NET block on it.
        var socket = new Socket(new SafeSocketHandle(descriptor, true)) { Blocking = false };
        socket.Blocking = true;
        return new(socket);
    }

    /// <summary>Records an orderly end only when no event was cut short.</summary>
    /// <exception cref="EndOfStreamException">The compositor closed the connection in the middle of an event.</exception>
    private void AcceptEnd()
    {
        if (_receivedLength != 0)
        {
            throw new EndOfStreamException("The compositor closed the connection in the middle of an event.");
        }

        Volatile.Write(ref _ended, 1);
    }

    /// <summary>Reads what has arrived, keeping any file descriptors that came with it in the order they were sent.</summary>
    /// <returns>The bytes read.</returns>
    /// <exception cref="SocketException">The receive failed for a reason other than orderly EOF.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int Receive() =>WaylandTransfers.Receive((int)_socket.Handle, _received.AsSpan(_receivedLength), _descriptors);

    /// <summary>Handles every whole event in the receive buffer and keeps any partial one.</summary>
    /// <param name="handler">Receives each event.</param>
    /// <returns><see langword="true"/> when at least one event was handled.</returns>
    private bool Dispatch(WaylandMessageHandler handler)
    {
        var offset = 0;
        var handled = false;
        while (WaylandMessageReader.TryReadHeader(_received.AsSpan(offset, _receivedLength - offset), out var header))
        {
            var reader = new WaylandMessageReader(header, _received.AsSpan(offset + WaylandHeader.Length, header.Size - WaylandHeader.Length));
            handler(ref reader);
            offset += header.Size;
            handled = true;
        }

        _received.AsSpan(offset, _receivedLength - offset).CopyTo(_received);
        _receivedLength -= offset;
        return handled;
    }
}
