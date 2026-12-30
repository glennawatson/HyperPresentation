// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The compositor's end of a Wayland connection: reads requests together with the file descriptors that travel beside them, and sends events with or without one.</summary>
[DebuggerDisplay("WaylandTestSocket: {_descriptors.Count} descriptors")]
internal sealed unsafe class WaylandTestSocket : IDisposable
{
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

    /// <summary>The size of the control data kept for a receive.</summary>
    private const int ReceiveControlSize = 128;

    /// <summary>The socket.</summary>
    private readonly Socket _socket;

    /// <summary>The descriptors received and not yet taken, oldest first.</summary>
    private readonly Queue<int> _descriptors = new();

    /// <summary>Initializes a new instance of the <see cref="WaylandTestSocket"/> class.</summary>
    /// <param name="socket">The accepted connection.</param>
    internal WaylandTestSocket(Socket socket) => _socket = socket;

    /// <inheritdoc/>
    public void Dispose()
    {
        try
        {
            _socket.Shutdown(SocketShutdown.Both);
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            // The client may already have gone, or the test may have closed the connection itself.
        }

        _socket.Dispose();
    }

    /// <summary>Ends the event stream while keeping the request side open. Closing both sides with unread requests resets the socket.</summary>
    internal void EndEvents() => _socket.Shutdown(SocketShutdown.Send);

    /// <summary>Takes the oldest descriptor that was received.</summary>
    /// <param name="descriptor">Receives the descriptor, which the caller must close.</param>
    /// <returns><see langword="true"/> when there was one.</returns>
    internal bool TryTakeDescriptor(out int descriptor) => _descriptors.TryDequeue(out descriptor);

    /// <summary>Sends bytes without a descriptor.</summary>
    /// <param name="data">The bytes.</param>
    internal void Send(ReadOnlySpan<byte> data) => _ = _socket.Send(data);

    /// <summary>Sends bytes with one descriptor beside them.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor.</param>
    internal void SendWithDescriptor(ReadOnlySpan<byte> data, int descriptor)
    {
        byte* header = stackalloc byte[MessageHeaderSize];
        byte* vector = stackalloc byte[IoVectorSize];
        byte* control = stackalloc byte[ControlSize];
        new Span<byte>(header, MessageHeaderSize).Clear();
        new Span<byte>(control, ControlSize).Clear();
        fixed (byte* bytes = data)
        {
            *(byte**)vector = bytes;
            *(nuint*)(vector + IoVectorLengthOffset) = (nuint)data.Length;
            *(byte**)(header + IoVectorOffset) = vector;
            *(nuint*)(header + IoVectorCountOffset) = 1;
            *(byte**)(header + ControlOffset) = control;
            *(nuint*)(header + ControlLengthOffset) = ControlSize;
            *(nuint*)control = ControlLength;
            *(int*)(control + LevelOffset) = SocketLevel;
            *(int*)(control + TypeOffset) = RightsType;
            *(int*)(control + DataOffset) = descriptor;
            _ = WaylandNative.SendMessage((int)_socket.Handle, new(header, MessageHeaderSize), 0);
        }
    }

    /// <summary>Waits for bytes and reads them, keeping any descriptors that came with them.</summary>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="offset">Where in the buffer the bytes start.</param>
    /// <returns>The bytes read, or 0 or less when the client went away.</returns>
    internal int Receive(byte[] buffer, int offset)
    {
        byte* header = stackalloc byte[MessageHeaderSize];
        byte* vector = stackalloc byte[IoVectorSize];
        byte* control = stackalloc byte[ReceiveControlSize];
        new Span<byte>(header, MessageHeaderSize).Clear();
        new Span<byte>(control, ReceiveControlSize).Clear();
        fixed (byte* data = &buffer[offset])
        {
            *(byte**)vector = data;
            *(nuint*)(vector + IoVectorLengthOffset) = (nuint)(buffer.Length - offset);
            *(byte**)(header + IoVectorOffset) = vector;
            *(nuint*)(header + IoVectorCountOffset) = 1;
            *(byte**)(header + ControlOffset) = control;
            *(nuint*)(header + ControlLengthOffset) = ReceiveControlSize;
            var count = (int)WaylandNative.ReceiveMessage((int)_socket.Handle, new(header, MessageHeaderSize), 0);
            Keep(control, (int)*(nuint*)(header + ControlLengthOffset));
            return count;
        }
    }

    /// <summary>Reads exactly the number of bytes asked for, waiting for each part to arrive and keeping any descriptors that come with them.</summary>
    /// <param name="length">The number of bytes.</param>
    /// <param name="waitMicroseconds">The longest to wait for each part.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="EndOfStreamException">The client went away or sent nothing in time.</exception>
    internal byte[] ReadExactly(int length, int waitMicroseconds)
    {
        var bytes = new byte[length];
        var done = 0;
        while (done < length)
        {
            if (!_socket.Poll(waitMicroseconds, SelectMode.SelectRead))
            {
                throw new EndOfStreamException("The client sent nothing in time.");
            }

            var count = Receive(bytes, done);
            done += count > 0 ? count : throw new EndOfStreamException("The client went away.");
        }

        return bytes;
    }

    /// <summary>Keeps the descriptors in the control data of a received message.</summary>
    /// <param name="control">The control data.</param>
    /// <param name="length">The bytes of control data the kernel wrote.</param>
    private void Keep(byte* control, int length)
    {
        var size = 0;
        for (var offset = 0; offset + DataOffset <= length; offset += (size + sizeof(nuint) - 1) & ~(sizeof(nuint) - 1))
        {
            size = (int)*(nuint*)(control + offset);
            if (size < DataOffset)
            {
                return;
            }

            if (*(int*)(control + offset + LevelOffset) != SocketLevel || *(int*)(control + offset + TypeOffset) != RightsType)
            {
                continue;
            }

            for (var at = DataOffset; at + sizeof(int) <= size; at += sizeof(int))
            {
                _descriptors.Enqueue(*(int*)(control + offset + at));
            }
        }
    }
}
