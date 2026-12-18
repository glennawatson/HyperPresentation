// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Tests that another program cannot hold the window by taking or giving clipboard data too slowly.</summary>
public sealed class ClipboardTransferLimitTests
{
    /// <summary>The time a transfer is given in these tests.</summary>
    private const int LimitMilliseconds = 200;

    /// <summary>The time after which a transfer counts as hung.</summary>
    private const int PatienceMilliseconds = 10_000;

    /// <summary>The time between the bytes of a slow program.</summary>
    private const int DripMilliseconds = 10;

    /// <summary>More than a pipe holds.</summary>
    private const int MoreThanAPipe = 4 << 20;

    /// <summary>The property format of long values.</summary>
    private const int LongFormat = 32;

    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>Verifies that a program which never reads what it asked for is given up on.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ToAProgramThatNeverReads_Returns(CancellationToken cancellationToken)
    {
        var ends = OpenPipe();

        await Task.Run(() => WaylandClipboard.Write(ends[1], new byte[MoreThanAPipe], LimitMilliseconds), cancellationToken)
            .WaitAsync(TimeSpan.FromMilliseconds(PatienceMilliseconds), cancellationToken);

        _ = WaylandNative.Close(ends[0]);
    }

    /// <summary>Verifies that a program which gives a byte at a time without end is given up on.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPipe_FromAProgramThatDripsForEver_Returns(CancellationToken cancellationToken)
    {
        var ends = OpenPipe();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var writing = DripAsync(ends[1], stop.Token);

        var read = await Task.Run(() => WaylandClipboard.ReadPipe(ends[0], MoreThanAPipe, LimitMilliseconds), cancellationToken)
            .WaitAsync(TimeSpan.FromMilliseconds(PatienceMilliseconds), cancellationToken);
        await stop.CancelAsync();
        await writing;
        _ = WaylandNative.Close(ends[0]);
        _ = WaylandNative.Close(ends[1]);

        await Assert.That(read).IsNotNull();
    }

    /// <summary>Verifies that an incremental transfer is given up on once its whole time is spent, before the time for one piece.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IncrementalRead_PastItsTime_GivesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var property = peer.Atom("HYPERPRESENTATION_PIECES");
        ReadOnlySpan<nint> size = [1];
        _ = LinuxNative.XChangeProperty(peer.Display, peer.Window, property, peer.Atom("INCR"), LongFormat, 0, MemoryMarshal.AsBytes(size), 1);
        var started = Stopwatch.GetTimestamp();

        var read = X11IncrementalReceive.Read(peer.Display, peer.Window, property, null, LimitMilliseconds);
        var taken = Stopwatch.GetElapsedTime(started);

        await Assert.That(read).IsNull();
        await Assert.That(taken).IsLessThan(TimeSpan.FromMilliseconds(LimitMilliseconds * DripMilliseconds));
    }

    /// <summary>Opens a pipe.</summary>
    /// <returns>The read end and the write end.</returns>
    private static int[] OpenPipe()
    {
        Span<int> ends = stackalloc int[PipeEnds];
        _ = WaylandNative.Pipe(ends, 0);
        return ends.ToArray();
    }

    /// <summary>Writes a byte now and then until told to stop.</summary>
    /// <param name="descriptor">The write end.</param>
    /// <param name="cancellationToken">Stops the writing.</param>
    /// <returns>A task that completes when the writing stops.</returns>
    private static async Task DripAsync(int descriptor, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(DripMilliseconds));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                _ = WaylandNative.Write(descriptor, "a"u8, 1);
            }
        }
        catch (OperationCanceledException)
        {
            // The test has what it needs.
        }
    }
}
