// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Sends and receives bytes on the compositor's socket with <c>sendmsg</c> and <c>recvmsg</c>, which carry file descriptors beside the bytes.
/// The calls follow libwayland: descriptors arrive close-on-exec, an interrupted call is made again, and a send waits for room in the socket.
/// </summary>
public static class WaylandTransfers
{
    /// <summary>The longest a send waits for room in the socket, in microseconds.</summary>
    public static readonly int WriteWaitMicroseconds = 1_000_000;

    /// <summary>The error number of a call that a signal interrupted (EINTR).</summary>
    public static readonly int Interrupted = 4;

    /// <summary>The error number of a call that would have to wait (EAGAIN).</summary>
    public static readonly int WouldBlock = 11;

    /// <summary>The value <see cref="Receive(int, Span{byte}, Queue{int})"/> gives when no bytes were there to read.</summary>
    public static readonly int NothingYet = -1;

    /// <summary>The result flag that says some control data did not fit and was lost (MSG_CTRUNC).</summary>
    private const int ControlTruncated = 0x8;

    /// <summary>Reads what has arrived, keeping any file descriptors that came with it in the order they were sent.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="data">Receives the bytes.</param>
    /// <param name="descriptors">Receives the descriptors.</param>
    /// <returns>The bytes read, 0 when the peer closed, or <see cref="NothingYet"/> when nothing was there to read.</returns>
    /// <exception cref="SocketException">The receive failed.</exception>
    /// <exception cref="IOException">Descriptors that came with the bytes did not fit and were lost.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Receive(int socket, Span<byte> data, Queue<int> descriptors) => Receive(socket, data, descriptors, NativeMethods.ReceiveMessage);

    /// <summary>Sends every byte, with a file descriptor attached to the first of them.</summary>
    /// <param name="socket">The socket.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <exception cref="IOException">The compositor connection did not take the whole request.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Send(Socket socket, ReadOnlySpan<byte> data, int descriptor) => Send(socket, data, descriptor, NativeMethods.SendMessage);

    /// <summary>It is a test seam, and a function that ignores the message it is given would break the read.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="data">Receives the bytes.</param>
    /// <param name="descriptors">Receives the descriptors.</param>
    /// <param name="receive">The function that does <c>recvmsg</c>.</param>
    /// <returns>The bytes read, 0 when the peer closed, or <see cref="NothingYet"/> when nothing was there to read.</returns>
    /// <exception cref="SocketException">The receive failed.</exception>
    /// <exception cref="IOException">Descriptors that came with the bytes did not fit and were lost.</exception>
    /// <remarks>Internal: reads what has arrived through a receive function, so a test can make the call fail in ways a socket seldom does.</remarks>
    internal static int Receive(int socket, Span<byte> data, Queue<int> descriptors, ReceiveMessageCall receive)
    {
        ArgumentNullException.ThrowIfNull(descriptors);
        Span<byte> scratch = stackalloc byte[WaylandSocketCalls.ReceiveScratchSize];
        scratch.Clear();
        var header = scratch[..WaylandSocketCalls.MessageHeaderSize];
        var count = WaylandSocketCalls.Receive(socket, data, scratch, receive);

        if (count < 0)
        {
            var error = Marshal.GetLastPInvokeError();
            return error == WouldBlock ? NothingYet : throw new SocketException(error);
        }

        var length = (int)Math.Min(MemoryMarshal.Read<nuint>(header[WaylandSocketCalls.ControlLengthOffset..]), WaylandSocketCalls.ReceiveControlSize);
        WaylandConnection.ReadDescriptors(scratch.Slice(WaylandSocketCalls.ControlStart, length), descriptors);

        // The descriptors that did not fit were closed by the kernel, so the connection can no longer be trusted to hold what the compositor sent.
        return (MemoryMarshal.Read<int>(header[WaylandSocketCalls.ResultFlagsOffset..]) & ControlTruncated) != 0
            ? throw new IOException("The compositor sent more file descriptors than fit, and some were lost.")
            : (int)count;
    }

    /// <summary>It is a test seam, and a function that ignores the message it is given would break the send.</summary>
    /// <param name="socket">The socket.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor to pass with the first bytes that go.</param>
    /// <param name="send">The function that does <c>sendmsg</c>.</param>
    /// <exception cref="IOException">The compositor connection did not take the whole request.</exception>
    /// <remarks>Internal: sends every byte through a send function, so a test can make the call stop short or fail in ways a socket seldom does.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Send(Socket socket, ReadOnlySpan<byte> data, int descriptor, SendMessageCall send) =>
        Send(socket, data, descriptor, send, WriteWaitMicroseconds);

    /// <summary>Sends every byte through a send function, waiting no longer than a set time each time the socket has no room.</summary>
    /// <param name="socket">The socket.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor to pass with the first bytes that go.</param>
    /// <param name="send">The function that does <c>sendmsg</c>.</param>
    /// <param name="waitMicroseconds">The longest to wait for room, in microseconds.</param>
    /// <exception cref="IOException">The compositor connection did not take the whole request.</exception>
    /// <remarks>Internal: a test passes its own send function and a short wait.</remarks>
    internal static void Send(Socket socket, ReadOnlySpan<byte> data, int descriptor, SendMessageCall send, int waitMicroseconds)
    {
        ArgumentNullException.ThrowIfNull(socket);
        var attach = true;
        while (!data.IsEmpty)
        {
            var sent = SendOnce((int)socket.Handle, data, descriptor, attach, send);
            if (sent <= 0)
            {
                Settle(socket, sent == 0 ? 0 : Marshal.GetLastPInvokeError(), waitMicroseconds);
                continue;
            }

            // The descriptor went with the first bytes, so the rest of a request that went in parts carries none.
            attach = false;
            data = data[(int)sent..];
        }
    }

    /// <summary>Decides what a send that took nothing does next: tries again, waits for room, or fails.</summary>
    /// <param name="socket">The socket.</param>
    /// <param name="error">The error number, or 0 when the call took no bytes and gave no error.</param>
    /// <param name="waitMicroseconds">The longest to wait for room, in microseconds.</param>
    /// <exception cref="IOException">The socket cannot take the bytes, or did not make room in time.</exception>
    private static void Settle(Socket socket, int error, int waitMicroseconds)
    {
        if (error == Interrupted)
        {
            return;
        }

        if (error != WouldBlock)
        {
            throw new IOException("The compositor connection did not accept the request.", new SocketException(error));
        }

        if (!socket.Poll(waitMicroseconds, SelectMode.SelectWrite))
        {
            throw new IOException("The compositor did not make room for the request in time.");
        }
    }

    /// <summary>Makes one <c>sendmsg</c> call.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="data">The bytes still to send.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <param name="attach">Whether the descriptor goes with this call.</param>
    /// <param name="send">The function that does <c>sendmsg</c>.</param>
    /// <returns>The bytes sent, or a negative number when the call failed.</returns>
    private static nint SendOnce(int socket, ReadOnlySpan<byte> data, int descriptor, bool attach, SendMessageCall send)
    {
        Span<byte> scratch = stackalloc byte[WaylandSocketCalls.SendScratchSize];
        scratch.Clear();
        return WaylandSocketCalls.SendOnce(socket, data, scratch, descriptor, attach, send);
    }
}
