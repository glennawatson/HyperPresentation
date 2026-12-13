// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>A client connection to a Wayland compositor: it sends the requests built in <see cref="Writer"/> and reads events into a reused buffer.</summary>
[System.Diagnostics.DebuggerDisplay("WaylandConnection: {_receivedLength} bytes waiting, next id {_nextId}")]
public sealed unsafe class WaylandConnection : IDisposable
{
    /// <summary>The receive buffer size in bytes.</summary>
    private const int ReceiveCapacity = 64 * 1024;

    /// <summary>The size of a msghdr on 64-bit Linux.</summary>
    private const int MessageHeaderSize = 56;

    /// <summary>The size of one iovec.</summary>
    private const int IoVectorSize = 16;

    /// <summary>The space a control message carrying one descriptor takes, padded.</summary>
    private const int ControlSize = 24;

    /// <summary>The length of that control message without padding.</summary>
    private const int ControlLength = 20;

    /// <summary>The socket level for control messages.</summary>
    private const int SocketLevel = 1;

    /// <summary>The control message type that passes descriptors.</summary>
    private const int RightsType = 1;

    /// <summary>The offset of the iovec pointer in msghdr.</summary>
    private const int IoVectorOffset = 16;

    /// <summary>The offset of the iovec count in msghdr.</summary>
    private const int IoVectorCountOffset = 24;

    /// <summary>The offset of the control pointer in msghdr.</summary>
    private const int ControlOffset = 32;

    /// <summary>The offset of the control length in msghdr.</summary>
    private const int ControlLengthOffset = 40;

    /// <summary>The offset of the length in an iovec.</summary>
    private const int IoVectorLengthOffset = 8;

    /// <summary>The offset of the level in a control message.</summary>
    private const int LevelOffset = 8;

    /// <summary>The offset of the type in a control message.</summary>
    private const int TypeOffset = 12;

    /// <summary>The offset of the descriptor in a control message.</summary>
    private const int DataOffset = 16;

    /// <summary>The size of the control data kept for a receive: room for the descriptors of several events that arrive together.</summary>
    private const int ReceiveControlSize = 128;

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
        _socket.Connect(new UnixDomainSocketEndPoint(path));
    }

    /// <summary>Gets the writer for building requests. Call <see cref="Flush"/> to send them.</summary>
    public WaylandMessageWriter Writer { get; } = new();

    /// <summary>Gets the descriptor of the socket, so a poller can wait on it.</summary>
    public Socket Socket => _socket;

    /// <summary>Gets a value indicating whether the compositor has ended the stream at an event boundary.</summary>
    public bool Ended => Volatile.Read(ref _ended) != 0;

    /// <summary>Gets whether the connection can still send requests.</summary>
    public bool CanSend => !Ended && Volatile.Read(ref _drainingEnd) == 0;

    /// <summary>Connects to the compositor named by the environment.</summary>
    /// <returns>The connection, or <see langword="null"/> when no compositor is reachable.</returns>
    public static WaylandConnection? TryConnect()
    {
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

    /// <summary>Keeps the file descriptors in the control data of a received message, in the order they were sent.</summary>
    /// <param name="control">The control data the kernel wrote.</param>
    /// <param name="descriptors">Receives the descriptors.</param>
    public static void ReadDescriptors(ReadOnlySpan<byte> control, Queue<int> descriptors)
    {
        var size = 0;

        // Control messages are padded to the size of a pointer.
        for (var offset = 0; offset + DataOffset <= control.Length; offset += (size + sizeof(nuint) - 1) & ~(sizeof(nuint) - 1))
        {
            var message = control[offset..];
            size = (int)MemoryMarshal.Read<nuint>(message);
            if (size < DataOffset)
            {
                return;
            }

            if (MemoryMarshal.Read<int>(message[LevelOffset..]) != SocketLevel || MemoryMarshal.Read<int>(message[TypeOffset..]) != RightsType)
            {
                continue;
            }

            // The kernel keeps each message within the control data it wrote, but the bound is checked here too, as a read past it would
            // leave the buffer.
            var end = Math.Min(size, message.Length);
            for (var at = DataOffset; at + sizeof(int) <= end; at += sizeof(int))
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

        byte* header = stackalloc byte[MessageHeaderSize];
        byte* vector = stackalloc byte[IoVectorSize];
        byte* control = stackalloc byte[ControlSize];
        new Span<byte>(header, MessageHeaderSize).Clear();
        new Span<byte>(control, ControlSize).Clear();
        var length = Writer.Length;
        fixed (byte* data = Writer.Written)
        {
            *(byte**)vector = data;
            *(nuint*)(vector + IoVectorLengthOffset) = (nuint)length;
            *(byte**)(header + IoVectorOffset) = vector;
            *(nuint*)(header + IoVectorCountOffset) = 1;
            *(byte**)(header + ControlOffset) = control;
            *(nuint*)(header + ControlLengthOffset) = ControlSize;
            *(nuint*)control = ControlLength;
            *(int*)(control + LevelOffset) = SocketLevel;
            *(int*)(control + TypeOffset) = RightsType;
            *(int*)(control + DataOffset) = descriptor;
            var sent = NativeMethods.SendMessage((int)_socket.Handle, header, 0);
            if (sent < length)
            {
                throw new IOException("The compositor connection did not accept the request.");
            }
        }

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

            _receivedLength += count;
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
    private int Receive()
    {
        byte* header = stackalloc byte[MessageHeaderSize];
        byte* vector = stackalloc byte[IoVectorSize];
        byte* control = stackalloc byte[ReceiveControlSize];
        new Span<byte>(header, MessageHeaderSize).Clear();
        new Span<byte>(control, ReceiveControlSize).Clear();
        fixed (byte* data = &_received[_receivedLength])
        {
            *(byte**)vector = data;
            *(nuint*)(vector + IoVectorLengthOffset) = (nuint)(_received.Length - _receivedLength);
            *(byte**)(header + IoVectorOffset) = vector;
            *(nuint*)(header + IoVectorCountOffset) = 1;
            *(byte**)(header + ControlOffset) = control;
            *(nuint*)(header + ControlLengthOffset) = ReceiveControlSize;
            var count = (int)NativeMethods.ReceiveMessage((int)_socket.Handle, header, 0);
            if (count < 0)
            {
                throw new SocketException(Marshal.GetLastPInvokeError());
            }

            ReadDescriptors(new(control, Math.Min((int)*(nuint*)(header + ControlLengthOffset), ReceiveControlSize)), _descriptors);
            return count;
        }
    }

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
