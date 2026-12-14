// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives a Wayland connection against a bare peer that sends whole and broken events and descriptors, stops reading and hangs
/// up, while the connection sends requests. Only the connection's own errors may come out.
/// </summary>
[NotInParallel]
public sealed class WaylandConnectionFuzzTests
{
    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 16;

    /// <summary>The bytes of an event's header.</summary>
    private const int Header = 8;

    /// <summary>The bytes of one word.</summary>
    private const int Word = 4;

    /// <summary>The offset of an event's size in its header.</summary>
    private const int SizeOffset = 6;

    /// <summary>The most words in one event.</summary>
    private const int MostWords = 8;

    /// <summary>The most characters in one request.</summary>
    private const int MostText = 2000;

    /// <summary>The requests sent to fill a buffer the peer does not read.</summary>
    private const int Flood = 4096;

    /// <summary>What a step does.</summary>
    private enum Act
    {
        /// <summary>The peer sends an event.</summary>
        Event = 0,

        /// <summary>The peer sends part of an event.</summary>
        Part = 1,

        /// <summary>The peer sends a descriptor with an event.</summary>
        Descriptor = 2,

        /// <summary>The connection sends a request.</summary>
        Request = 3,

        /// <summary>The connection sends a request with a descriptor.</summary>
        Pass = 4,

        /// <summary>The connection reads what has arrived.</summary>
        Pump = 5,

        /// <summary>The peer stops reading and the connection sends more than a buffer holds.</summary>
        Flood = 6,

        /// <summary>The peer hangs up.</summary>
        HangUp = 7,
    }

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Act.Event, Act.Part, Act.Descriptor, Act.Request, Act.Pass, Act.Pump)), (FuzzCounts.Rare, Gen.Enum<Act>())),
        Gen.Int[0, MostWords],
        Gen.Int[0, MostText],
        static (act, words, length) => new Step(act, words, length));

    /// <summary>Verifies any session with any peer ends only in the connection's own errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_FailsOnlyWithItsOwnErrors()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }

        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Runs one session.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when nothing failed unexpectedly.</returns>
    private static bool Run(Step[] steps)
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        var connected = raw.Connection.Socket.Connected;
        foreach (var step in steps)
        {
            try
            {
                Take(raw, wake, step);
            }
            catch (Exception error) when (error is IOException or SocketException or InvalidDataException or ObjectDisposedException)
            {
                // A broken stream or a hung-up peer ends the session.
                break;
            }
        }

        DrainTheEnd(raw, wake);

        return connected;
    }

    /// <summary>Hangs up and reads until the connection has ended, and once more after it.</summary>
    /// <param name="raw">The connection and its peer.</param>
    /// <param name="wake">The wake-up.</param>
    private static void DrainTheEnd(WaylandRawPeer raw, EventWake wake)
    {
        raw.Peer.Dispose();
        try
        {
            _ = raw.Connection.Pump(0, wake, static (ref _) => { });
            _ = raw.Connection.Pump(0, wake, static (ref _) => { });
            _ = raw.Connection.Pump(0, wake, static (ref _) => { });
        }
        catch (Exception error) when (error is IOException or SocketException or InvalidDataException)
        {
            // A connection already broken stays broken.
        }
    }

    /// <summary>Takes one step.</summary>
    /// <param name="raw">The connection and its peer.</param>
    /// <param name="wake">The wake-up.</param>
    /// <param name="step">The step.</param>
    private static void Take(WaylandRawPeer raw, EventWake wake, Step step)
    {
        switch (step.Act)
        {
            case Act.Event:
            {
                raw.Peer.Send(Event(step));
                break;
            }

            case Act.Part:
            {
                var bytes = Event(step);
                raw.Peer.Send(bytes.AsSpan(0, 1 + (step.Length % (bytes.Length - 1))));
                break;
            }

            case Act.Descriptor:
            {
                raw.Peer.SendWithDescriptor(Event(step), (int)raw.Connection.Socket.Handle);
                break;
            }

            case Act.Request or Act.Pass:
            {
                Request(raw, step);
                break;
            }

            case Act.Pump:
            {
                _ = raw.Connection.Pump(0, wake, static (ref _) => { });
                _ = raw.Connection.TryTakeDescriptor(out _);
                break;
            }

            case Act.Flood:
            {
                raw.Connection.Socket.Blocking = false;
                for (var i = 0; i < Flood; i++)
                {
                    Request(raw, step);
                }

                break;
            }

            default:
            {
                raw.Peer.Dispose();
                break;
            }
        }
    }

    /// <summary>Sends a request, with a descriptor for <see cref="Act.Pass"/>.</summary>
    /// <param name="raw">The connection and its peer.</param>
    /// <param name="step">The step.</param>
    private static void Request(WaylandRawPeer raw, Step step)
    {
        var writer = raw.Connection.Writer;
        writer.Begin(1, step.Words);
        writer.WriteString(new('a', step.Length));
        writer.End();
        if (step.Act == Act.Request)
        {
            raw.Connection.Flush();
            return;
        }

        raw.Connection.FlushWithDescriptor((int)raw.Connection.Socket.Handle);
    }

    /// <summary>Builds an event.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The bytes, whose stated size is sometimes too small to be an event.</returns>
    private static byte[] Event(Step step)
    {
        var bytes = new byte[Header + (step.Words * Word)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(SizeOffset), (ushort)(step.Length == 0 ? Word : bytes.Length));
        return bytes;
    }

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Words">The words an event carries.</param>
    /// <param name="Length">The length of a request, or how much of an event is sent.</param>
    private sealed record Step(Act Act, int Words, int Length);
}
