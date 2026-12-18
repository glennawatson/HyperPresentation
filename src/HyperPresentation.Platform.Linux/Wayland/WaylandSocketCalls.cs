// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Builds the <c>msghdr</c> for <c>sendmsg</c> and <c>recvmsg</c>.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the structure holds the raw addresses of the buffers, which are pinned for the call
/// and which outside code must never touch. <see cref="WaylandTransfers"/> is the public type above it. It stays unsafe because the kernel
/// reads the buffer addresses from inside the msghdr, so the receive buffer and the scratch space must stay pinned for the call. A
/// pinned array handle needs an array and an allocation on each read, and copying through native memory adds a copy on the receive path.
/// </remarks>
internal static unsafe class WaylandSocketCalls
{
    /// <summary>The size of a msghdr on 64-bit Linux.</summary>
    internal const int MessageHeaderSize = 56;

    /// <summary>The size of one iovec.</summary>
    internal const int IoVectorSize = 16;

    /// <summary>The space a control message carrying one descriptor takes, padded.</summary>
    internal const int ControlSize = 24;

    /// <summary>The size of the control data kept for a receive: room for the descriptors of several events that arrive together.</summary>
    internal const int ReceiveControlSize = 128;

    /// <summary>The bytes of scratch space a send needs: the msghdr, one iovec and one control message.</summary>
    internal const int SendScratchSize = MessageHeaderSize + IoVectorSize + ControlSize;

    /// <summary>The bytes of scratch space a receive needs: the msghdr, one iovec and the control data.</summary>
    internal const int ReceiveScratchSize = MessageHeaderSize + IoVectorSize + ReceiveControlSize;

    /// <summary>Where the control data starts in the scratch space.</summary>
    internal const int ControlStart = MessageHeaderSize + IoVectorSize;

    /// <summary>The offset of the control length in msghdr.</summary>
    internal const int ControlLengthOffset = 40;

    /// <summary>The offset of the flags the kernel sets in msghdr.</summary>
    internal const int ResultFlagsOffset = 48;

    /// <summary>The length of the control message without padding.</summary>
    private const int ControlLength = 20;

    /// <summary>Where the iovec starts in the scratch space.</summary>
    private const int IoVectorStart = MessageHeaderSize;

    /// <summary>The offset of the iovec pointer in msghdr.</summary>
    private const int IoVectorOffset = 16;

    /// <summary>The offset of the iovec count in msghdr.</summary>
    private const int IoVectorCountOffset = 24;

    /// <summary>The offset of the control pointer in msghdr.</summary>
    private const int ControlOffset = 32;

    /// <summary>The offset of the length in an iovec.</summary>
    private const int IoVectorLengthOffset = 8;

    /// <summary>The flag that makes the kernel mark each descriptor it receives close-on-exec (MSG_CMSG_CLOEXEC).</summary>
    private const int CloseOnExec = 0x40000000;

    /// <summary>The flag that stops a send to a closed socket from raising SIGPIPE (MSG_NOSIGNAL).</summary>
    private const int NoSignal = 0x4000;

    /// <summary>Makes <c>recvmsg</c> calls until one is not interrupted.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="data">Receives the bytes.</param>
    /// <param name="scratch">Zeroed space of <see cref="ReceiveScratchSize"/> bytes that holds the msghdr, the iovec and the control data. It is left holding the result.</param>
    /// <param name="receive">The function that does <c>recvmsg</c>.</param>
    /// <returns>The bytes read, or a negative number when the call failed.</returns>
    internal static nint Receive(int socket, Span<byte> data, Span<byte> scratch, ReceiveMessageCall receive)
    {
        var header = scratch[..MessageHeaderSize];
        nint count;

        fixed (byte* dataPointer = data)
        {
            fixed (byte* scratchPointer = scratch)
            {
                WriteAddress(scratch[IoVectorStart..], 0, (nint)dataPointer);
                WriteSize(scratch[IoVectorStart..], IoVectorLengthOffset, data.Length);
                WriteAddress(header, IoVectorOffset, (nint)(scratchPointer + IoVectorStart));
                WriteSize(header, IoVectorCountOffset, 1);
                WriteAddress(header, ControlOffset, (nint)(scratchPointer + ControlStart));
                WriteSize(header, ControlLengthOffset, ReceiveControlSize);
                do
                {
                    count = receive(socket, header, CloseOnExec);
                }
                while (count < 0 && Marshal.GetLastPInvokeError() == WaylandTransfers.Interrupted);
            }
        }

        return count;
    }

    /// <summary>Makes one <c>sendmsg</c> call.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="data">The bytes still to send.</param>
    /// <param name="scratch">Zeroed space of <see cref="SendScratchSize"/> bytes that holds the msghdr, the iovec and the control message.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <param name="attach">Whether the descriptor goes with this call.</param>
    /// <param name="send">The function that does <c>sendmsg</c>.</param>
    /// <returns>The bytes sent, or a negative number when the call failed.</returns>
    internal static nint SendOnce(int socket, ReadOnlySpan<byte> data, Span<byte> scratch, int descriptor, bool attach, SendMessageCall send)
    {
        var header = scratch[..MessageHeaderSize];
        fixed (byte* dataPointer = data)
        {
            fixed (byte* scratchPointer = scratch)
            {
                WriteAddress(scratch[IoVectorStart..], 0, (nint)dataPointer);
                WriteSize(scratch[IoVectorStart..], IoVectorLengthOffset, data.Length);
                WriteAddress(header, IoVectorOffset, (nint)(scratchPointer + IoVectorStart));
                WriteSize(header, IoVectorCountOffset, 1);
                if (attach)
                {
                    var control = scratch[ControlStart..];
                    WriteSize(control, 0, ControlLength);
                    MemoryMarshal.Write(control[WaylandConnection.LevelOffset..], WaylandConnection.SocketLevel);
                    MemoryMarshal.Write(control[WaylandConnection.TypeOffset..], WaylandConnection.RightsType);
                    MemoryMarshal.Write(control[WaylandConnection.DataOffset..], descriptor);
                    WriteAddress(header, ControlOffset, (nint)(scratchPointer + ControlStart));
                    WriteSize(header, ControlLengthOffset, ControlSize);
                }

                return send(socket, header, NoSignal);
            }
        }
    }

    /// <summary>Writes an address into a structure.</summary>
    /// <param name="target">The structure.</param>
    /// <param name="offset">Where the address goes.</param>
    /// <param name="address">The address.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteAddress(Span<byte> target, int offset, nint address) => MemoryMarshal.Write(target[offset..], address);

    /// <summary>Writes a size, which is as wide as a pointer, into a structure.</summary>
    /// <param name="target">The structure.</param>
    /// <param name="offset">Where the size goes.</param>
    /// <param name="size">The size.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteSize(Span<byte> target, int offset, int size) => MemoryMarshal.Write(target[offset..], (nuint)size);
}
