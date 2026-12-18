// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net.Sockets;
using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how bytes and file descriptors move over the compositor's socket: close-on-exec descriptors, interrupted calls, short sends and lost control data.</summary>
public sealed class WaylandTransfersTests
{
    /// <summary>The longest a test waits for the peer, in microseconds.</summary>
    private const int WaitMicroseconds = 5_000_000;

    /// <summary>A wait for room that is short, so a socket that never makes room fails quickly.</summary>
    private const int ShortWaitMicroseconds = 100_000;

    /// <summary>The error number of a closed file descriptor (EBADF).</summary>
    private const int BadFile = 9;

    /// <summary>The error number of a broken pipe (EPIPE).</summary>
    private const int BrokenPipe = 32;

    /// <summary>The number of bytes in the test requests.</summary>
    private const int RequestLength = 16;

    /// <summary>The number of bytes a stand-in call takes or reports.</summary>
    private const int Chunk = 5;

    /// <summary>The calls a receive makes when it is interrupted twice.</summary>
    private const int ThreeCalls = 3;

    /// <summary>A request large enough that a socket takes it in parts.</summary>
    private const int LargeRequest = 4 * 1024 * 1024;

    /// <summary>The result flag that says control data was lost.</summary>
    private const int ControlTruncated = 8;

    /// <summary>The bit of a descriptor's flags that closes it in a child process, in octal 02000000.</summary>
    private const int CloseOnExecBit = 0x80000;

    /// <summary>The base of the number the flags line of a descriptor's information holds.</summary>
    private const int Octal = 8;

    /// <summary>The most descriptors one fuzzed session carries.</summary>
    private const int MostDescriptors = 6;

    /// <summary>The longest fuzzed request.</summary>
    private const int MostBytes = 4096;

    /// <summary>The number of fuzzed sessions.</summary>
    private const int Sessions = 30;

    /// <summary>The most calls a fuzzed send fails before it takes bytes.</summary>
    private const int MostFailures = 4;

    /// <summary>Verifies a descriptor that comes with bytes is marked to close when a child process starts, as libwayland does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_MarksTheDescriptorCloseOnExec()
    {
        using var raw = new WaylandRawPeer();
        raw.Peer.SendWithDescriptor(new byte[RequestLength], (int)raw.Connection.Socket.Handle);
        _ = raw.Connection.Socket.Poll(WaitMicroseconds, SelectMode.SelectRead);
        var descriptors = new Queue<int>();
        var bytes = new byte[RequestLength];

        var count = WaylandTransfers.Receive((int)raw.Connection.Socket.Handle, bytes, descriptors);
        var received = descriptors.Dequeue();
        var flags = DescriptorFlags(received);
        _ = WaylandNative.Close(received);

        await Assert.That(count).IsEqualTo(RequestLength);
        await Assert.That(descriptors.Count).IsEqualTo(0);
        await Assert.That(flags & CloseOnExecBit).IsEqualTo(CloseOnExecBit);
    }

    /// <summary>Verifies a receive that a signal interrupted is made again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_Interrupted_ReadsAgain()
    {
        WaylandTransferStandIns.StartReceive(Chunk, 0, WaylandTransfers.Interrupted, WaylandTransfers.Interrupted, 0);

        var count = WaylandTransferStandIns.Receive(new byte[RequestLength], new());

        await Assert.That(count).IsEqualTo(Chunk);
        await Assert.That(WaylandTransferStandIns.Calls).IsEqualTo(ThreeCalls);
    }

    /// <summary>Verifies a receive that has nothing to read, because the socket has no data after all, says so and does not look like the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_WouldBlock_GivesNothingYet()
    {
        WaylandTransferStandIns.StartReceive(0, 0, WaylandTransfers.WouldBlock);

        var count = WaylandTransferStandIns.Receive(new byte[RequestLength], new());

        await Assert.That(count).IsEqualTo(WaylandTransfers.NothingYet);
    }

    /// <summary>Verifies a receive that fails for any other reason throws with that reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_OtherError_Throws()
    {
        WaylandTransferStandIns.StartReceive(0, 0, BadFile);

        var error = await Assert.That(static () => WaylandTransferStandIns.Receive(new byte[RequestLength], new())).Throws<SocketException>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(BadFile);
    }

    /// <summary>Verifies a receive that lost descriptors, because they did not fit, is reported and does not carry on as if nothing was lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_ControlDataCut_Throws()
    {
        WaylandTransferStandIns.StartReceive(Chunk, ControlTruncated);

        await Assert.That(static () => WaylandTransferStandIns.Receive(new byte[RequestLength], new())).Throws<IOException>();
    }

    /// <summary>Verifies the end of the stream, which gives no bytes, is told apart from nothing to read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Receive_EndOfStream_GivesZero()
    {
        WaylandTransferStandIns.StartReceive(0, 0);

        var count = WaylandTransferStandIns.Receive(new byte[RequestLength], new());

        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Verifies a send that the socket takes in parts goes on with the rest, and the descriptor goes only with the first part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_InParts_SendsEveryByteWithTheDescriptorOnce()
    {
        WaylandTransferStandIns.StartSend(Chunk, false);
        var data = Request(RequestLength);
        using var raw = new WaylandRawPeer();

        WaylandTransferStandIns.Send(raw.Connection.Socket, data, 0);

        await Assert.That(WaylandTransferStandIns.Taken).IsEquivalentTo(data);
        await Assert.That(WaylandTransferStandIns.Carried.Length).IsEqualTo((RequestLength + Chunk - 1) / Chunk);
        await Assert.That(WaylandTransferStandIns.Carried[0]).IsTrue();
        await Assert.That(WaylandTransferStandIns.Carried.Skip(1).Any(static carried => carried)).IsFalse();
    }

    /// <summary>Verifies a send that a signal interrupted is made again with the descriptor still attached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_Interrupted_TriesAgainWithTheDescriptor()
    {
        WaylandTransferStandIns.StartSend(0, false, WaylandTransfers.Interrupted);
        var data = Request(RequestLength);
        using var raw = new WaylandRawPeer();

        WaylandTransferStandIns.Send(raw.Connection.Socket, data, 0);

        await Assert.That(WaylandTransferStandIns.Taken).IsEquivalentTo(data);
        await Assert.That(WaylandTransferStandIns.Carried).IsEquivalentTo([true]);
    }

    /// <summary>Verifies a send that has to wait for room waits until the socket can take bytes, then goes on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_WouldBlock_WaitsForRoomThenSends()
    {
        WaylandTransferStandIns.StartSend(0, false, WaylandTransfers.WouldBlock);
        var data = Request(RequestLength);
        using var raw = new WaylandRawPeer();

        WaylandTransferStandIns.Send(raw.Connection.Socket, data, 0);

        await Assert.That(WaylandTransferStandIns.Taken).IsEquivalentTo(data);
    }

    /// <summary>Verifies a send that waits for room that never comes gives up with an error and does not wait for ever.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_NoRoomInTime_Throws()
    {
        WaylandTransferStandIns.StartSend(0, false, WaylandTransfers.WouldBlock);
        using var raw = new WaylandRawPeer();
        raw.Connection.Socket.Blocking = false;
        FillTheSocket(raw.Connection.Socket);

        await Assert.That(() => WaylandTransferStandIns.Send(raw.Connection.Socket, Request(RequestLength), 0, ShortWaitMicroseconds)).Throws<IOException>();
    }

    /// <summary>Verifies a send that takes no bytes and gives no reason is reported and does not loop for ever.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_TakesNothing_Throws()
    {
        WaylandTransferStandIns.StartSend(0, true);
        using var raw = new WaylandRawPeer();

        await Assert.That(() => WaylandTransferStandIns.Send(raw.Connection.Socket, Request(RequestLength), 0)).Throws<IOException>();
    }

    /// <summary>Verifies a send that fails for any other reason throws, with the reason inside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_OtherError_ThrowsWithTheReason()
    {
        WaylandTransferStandIns.StartSend(0, false, BrokenPipe);
        using var raw = new WaylandRawPeer();

        var error = await Assert.That(() => WaylandTransferStandIns.Send(raw.Connection.Socket, Request(RequestLength), 0)).Throws<IOException>();

        await Assert.That(((SocketException)error!.InnerException!).NativeErrorCode).IsEqualTo(BrokenPipe);
    }

    /// <summary>Verifies nothing is sent for a request of no bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_NoBytes_SendsNothing()
    {
        WaylandTransferStandIns.StartSend(0, false);
        using var raw = new WaylandRawPeer();

        WaylandTransferStandIns.Send(raw.Connection.Socket, [], 0);

        await Assert.That(WaylandTransferStandIns.Calls).IsEqualTo(0);
    }

    /// <summary>Verifies a request far larger than the socket holds, which the kernel takes in parts, arrives whole with its one descriptor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_LargerThanTheSocketHolds_ArrivesWholeWithOneDescriptor()
    {
        using var raw = new WaylandRawPeer();
        var data = Request(LargeRequest);
        var receiving = Task.Run(() => raw.Peer.ReadExactly(LargeRequest, WaitMicroseconds));

        WaylandTransfers.Send(raw.Connection.Socket, data, (int)raw.Connection.Socket.Handle);
        var received = await receiving;
        var taken = 0;
        while (raw.Peer.TryTakeDescriptor(out var descriptor))
        {
            taken++;
            _ = WaylandNative.Close(descriptor);
        }

        await Assert.That(received.AsSpan().SequenceEqual(data)).IsTrue();
        await Assert.That(taken).IsEqualTo(1);
    }

    /// <summary>Verifies any request, sent in any parts with any interruptions, reaches the socket whole with the descriptor once, on the first part that goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySend_DeliversEveryByteOnceWithTheDescriptorOnce()
    {
        using var raw = new WaylandRawPeer();
        var parts = Gen.Select(
            Gen.Int[1, MostBytes],
            Gen.Int[0, RequestLength],
            Gen.Int[0, 1].Array[0, MostFailures],
            static (length, chunk, failures) => new SendPlan(length, chunk, failures));

        parts.Sample(
            plan =>
            {
                var failures = plan.Failures.Select(static kind => kind == 0 ? WaylandTransfers.Interrupted : WaylandTransfers.WouldBlock);
                WaylandTransferStandIns.StartSend(plan.Chunk, false, [.. failures, 0]);
                var data = Request(plan.Length);
                WaylandTransferStandIns.Send(raw.Connection.Socket, data, 0);
                var carried = WaylandTransferStandIns.Carried;
                return WaylandTransferStandIns.Taken.AsSpan().SequenceEqual(data) && carried[0] && !carried.Skip(1).Any(static sent => sent);
            },
            iter: Sessions,
            threads: 1);

        await Assert.That(WaylandTransferStandIns.Taken.Length).IsGreaterThan(0);
    }

    /// <summary>Verifies descriptors sent one at a time, in any number, arrive each marked close-on-exec.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReceive_MarksEveryDescriptor()
    {
        using var raw = new WaylandRawPeer();
        var descriptors = new Queue<int>();
        var buffer = new byte[MostBytes];
        var connection = (int)raw.Connection.Socket.Handle;

        Gen.Int[0, MostDescriptors].Sample(
            count =>
            {
                for (var sent = 0; sent < count; sent++)
                {
                    raw.Peer.SendWithDescriptor(Request(1), connection);
                    _ = raw.Connection.Socket.Poll(WaitMicroseconds, SelectMode.SelectRead);
                    if (WaylandTransfers.Receive(connection, buffer, descriptors) != 1)
                    {
                        return false;
                    }
                }

                var all = descriptors.Count == count;
                while (descriptors.TryDequeue(out var descriptor))
                {
                    all &= (DescriptorFlags(descriptor) & CloseOnExecBit) != 0;
                    _ = WaylandNative.Close(descriptor);
                }

                return all;
            },
            iter: Sessions,
            threads: 1);

        await Assert.That(descriptors.Count).IsEqualTo(0);
    }

    /// <summary>Makes a request whose bytes differ from each other.</summary>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Request(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
        {
            bytes[i] = (byte)(i % byte.MaxValue);
        }

        return bytes;
    }

    /// <summary>Reads the flags a descriptor holds, which the kernel lists for each open file.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The flags, including the close-on-exec bit.</returns>
    private static int DescriptorFlags(int descriptor)
    {
        var line = File.ReadLines(string.Create(CultureInfo.InvariantCulture, $"/proc/self/fdinfo/{descriptor}")).First(static text => text.StartsWith("flags:", StringComparison.Ordinal));
        return Convert.ToInt32(line["flags:".Length..].Trim(), Octal);
    }

    /// <summary>Sends until the socket has no room, so the next send has to wait.</summary>
    /// <param name="socket">The socket, which must not block.</param>
    private static void FillTheSocket(Socket socket)
    {
        var block = new byte[LargeRequest];
        while (true)
        {
            try
            {
                _ = socket.Send(block);
            }
            catch (SocketException)
            {
                return;
            }
        }
    }

    /// <summary>A request to send, and how the socket takes it.</summary>
    /// <param name="Length">The number of bytes.</param>
    /// <param name="Chunk">The bytes each successful call takes, or 0 for all of them.</param>
    /// <param name="Failures">What each failed call before the first that works is: 0 for an interrupt, 1 for no room.</param>
    private sealed record SendPlan(int Length, int Chunk, int[] Failures);
}
