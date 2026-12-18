// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Runtime.InteropServices;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Stands in for <c>sendmsg</c> and <c>recvmsg</c>, so a test can make a call fail, stop short or lose control data in ways a socket seldom does.
/// Each call follows a script: an error number to fail with, or 0 to carry on. The state is shared, so the tests that use it do not run together.
/// </summary>
internal static unsafe class WaylandTransferStandIns
{
    /// <summary>The offset of the iovec pointer in a msghdr.</summary>
    private const int IoVectorOffset = 16;

    /// <summary>The size of one iovec.</summary>
    private const int IoVectorSize = 16;

    /// <summary>The offset of the control length in a msghdr.</summary>
    private const int ControlLengthOffset = 40;

    /// <summary>The offset of the flags the kernel sets in a msghdr.</summary>
    private const int ResultFlagsOffset = 48;

    /// <summary>The offset of the length in an iovec.</summary>
    private const int IoVectorLengthOffset = 8;

    /// <summary>What each call does: an error number to fail with, or 0 to carry on.</summary>
    private static int[] _script = [];

    /// <summary>How many bytes a send takes in each successful call, or 0 for all of them.</summary>
    private static int _chunk;

    /// <summary>Whether a send takes no bytes and gives no error.</summary>
    private static bool _takesNothing;

    /// <summary>The bytes a receive reports.</summary>
    private static int _reportedBytes;

    /// <summary>The flags a receive reports.</summary>
    private static int _reportedFlags;

    /// <summary>The bytes the sends took.</summary>
    private static List<byte> _taken = [];

    /// <summary>Whether each send that took bytes carried a descriptor.</summary>
    private static List<bool> _carried = [];

    /// <summary>Gets how many calls were made since the script started.</summary>
    internal static int Calls { get; private set; }

    /// <summary>Gets the bytes the sends took, in order.</summary>
    internal static byte[] Taken => [.. _taken];

    /// <summary>Gets whether each send that took bytes carried a descriptor.</summary>
    internal static bool[] Carried => [.. _carried];

    /// <summary>Starts a script for the receives.</summary>
    /// <param name="bytes">The bytes each successful receive reports.</param>
    /// <param name="flags">The result flags each successful receive reports.</param>
    /// <param name="script">What each call does: an error number to fail with, or 0 to succeed.</param>
    internal static void StartReceive(int bytes, int flags, params int[] script)
    {
        Start(script);
        _reportedBytes = bytes;
        _reportedFlags = flags;
    }

    /// <summary>Starts a script for the sends.</summary>
    /// <param name="chunk">The bytes each successful send takes, or 0 for all of them.</param>
    /// <param name="takesNothing">Whether a send takes no bytes and gives no error.</param>
    /// <param name="script">What each call does: an error number to fail with, or 0 to succeed.</param>
    internal static void StartSend(int chunk, bool takesNothing, params int[] script)
    {
        Start(script);
        _chunk = chunk;
        _takesNothing = takesNothing;
    }

    /// <summary>Receives through the stand-in.</summary>
    /// <param name="data">Receives the bytes.</param>
    /// <param name="descriptors">Receives the descriptors.</param>
    /// <returns>What the receive gives.</returns>
    internal static int Receive(Span<byte> data, Queue<int> descriptors) => WaylandTransfers.Receive(0, data, descriptors, StandInReceive);

    /// <summary>Sends through the stand-in.</summary>
    /// <param name="socket">The socket the send waits on.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    internal static void Send(Socket socket, ReadOnlySpan<byte> data, int descriptor) => WaylandTransfers.Send(socket, data, descriptor, StandInSend);

    /// <summary>Sends through the stand-in, waiting no longer than a set time for room.</summary>
    /// <param name="socket">The socket the send waits on.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="descriptor">The descriptor to pass.</param>
    /// <param name="waitMicroseconds">The longest to wait for room.</param>
    internal static void Send(Socket socket, ReadOnlySpan<byte> data, int descriptor, int waitMicroseconds) =>
        WaylandTransfers.Send(socket, data, descriptor, StandInSend, waitMicroseconds);

    /// <summary>Stands in for <c>recvmsg</c>.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="message">The msghdr.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>The bytes received, or -1.</returns>
    private static nint StandInReceive(int socket, Span<byte> message, int flags)
    {
        _ = socket;
        _ = flags;
        var error = Fails();
        if (error != 0)
        {
            Marshal.SetLastPInvokeError(error);
            return -1;
        }

        MemoryMarshal.Write(message[ResultFlagsOffset..], _reportedFlags);
        MemoryMarshal.Write(message[ControlLengthOffset..], (nuint)0);
        return _reportedBytes;
    }

    /// <summary>Stands in for <c>sendmsg</c>.</summary>
    /// <param name="socket">The socket descriptor.</param>
    /// <param name="message">The msghdr.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>The bytes taken, or -1.</returns>
    private static nint StandInSend(int socket, ReadOnlySpan<byte> message, int flags)
    {
        _ = socket;
        _ = flags;
        var error = Fails();
        if (error != 0)
        {
            Marshal.SetLastPInvokeError(error);
            return -1;
        }

        if (_takesNothing)
        {
            return 0;
        }

        var vector = new ReadOnlySpan<byte>((byte*)MemoryMarshal.Read<nint>(message[IoVectorOffset..]), IoVectorSize);
        var length = (int)MemoryMarshal.Read<nuint>(vector[IoVectorLengthOffset..]);
        var taking = _chunk == 0 ? length : Math.Min(_chunk, length);
        _taken.AddRange(new ReadOnlySpan<byte>((byte*)MemoryMarshal.Read<nint>(vector), taking).ToArray());
        _carried.Add(MemoryMarshal.Read<nuint>(message[ControlLengthOffset..]) != 0);
        return taking;
    }

    /// <summary>Counts a call and gives the error its turn in the script asks for.</summary>
    /// <returns>The error number, or 0 for a call that carries on.</returns>
    private static int Fails()
    {
        var call = Calls++;
        return call < _script.Length ? _script[call] : 0;
    }

    /// <summary>Starts a script, forgetting what an earlier test left.</summary>
    /// <param name="script">What each call does.</param>
    private static void Start(int[] script)
    {
        _script = script;
        Calls = 0;
        _chunk = 0;
        _takesNothing = false;
        _reportedBytes = 0;
        _reportedFlags = 0;
        _taken = [];
        _carried = [];
    }
}
