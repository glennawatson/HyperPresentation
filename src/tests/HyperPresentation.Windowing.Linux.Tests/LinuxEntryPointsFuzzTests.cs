// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using LinuxDisposal = HyperPresentation.Platform.Linux.Disposal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of members that no other test names directly.</summary>
public sealed class LinuxEntryPointsFuzzTests
{
    /// <summary>The longest generated text.</summary>
    private const int ShortText = 8;

    /// <summary>The longest wait for something that should already be there.</summary>
    private const int WaitMilliseconds = 2000;

    /// <summary>Verifies a wait returns for data on the connection and not for a wake-up alone.</summary>
    [Test]
    public void AWait_ReportsTheConnection_AndNotTheWakeUp() =>
        Gen.Select(Gen.Bool, Gen.Bool, static (signal, data) => new Waiting(signal, data))
            .Sample(
                static waiting =>
                {
                    using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                    using var wake = new EventWake();
                    if (waiting.Data)
                    {
                        _ = socket.SendTo([1], socket.LocalEndPoint!);
                    }

                    if (waiting.Signal)
                    {
                        wake.Signal();
                    }

                    var connection = (int)socket.Handle;
                    var timeout = waiting.Data || waiting.Signal ? WaitMilliseconds : 0;
                    var first = wake.Wait(connection, timeout, out var hungUp);
                    return first == waiting.Data && !hungUp && wake.Wait(connection, waiting.Data ? timeout : 0) == waiting.Data;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>Verifies a resource is kept only when the check says so, and is let go when it does not.</summary>
    [Test]
    public void KeepIf_KeepsOnlyWhatPasses() =>
        Gen.Select(Gen.Int, Gen.Int, static (held, wanted) => new Kept(held % (1 + 1), wanted % (1 + 1)))
            .Sample(
                static kept =>
                {
                    using var resource = new MemoryStream();
                    var result = LinuxDisposal.KeepIf(resource, kept, static (_, state) => state.Held == state.Wanted);
                    var passed = kept.Held == kept.Wanted;
                    return ReferenceEquals(result, resource) == passed && resource.CanRead == passed
                        && LinuxDisposal.KeepIf<MemoryStream, Kept>(null, kept, static (_, _) => false) is null;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a connection can send until its peer is gone, and then says it has ended.</summary>
    [Test]
    public void AConnection_Ends_WhenItsPeerGoes() =>
        Gen.Bool.Sample(
            static gone =>
            {
                using var raw = new WaylandRawPeer();
                using var wake = new EventWake();
                if (gone)
                {
                    raw.Peer.Dispose();
                    _ = raw.Connection.Pump(WaitMilliseconds, wake, static (ref _) => { });
                }

                return raw.Connection.Ended == gone && raw.Connection.CanSend != gone;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Verifies the numbers that name kinds of thing are the ones their formats give.</summary>
    [Test]
    public void KindNumbers_AreFixed() =>
        Gen.Int[0, 1 + 1 + 1].Sample(
            static at => at switch
            {
                0 => (int)DBusMessageType.Invalid == 0,
                1 => (int)DmabufEvent.Handled == 1,
                1 + 1 => (int)LinuxWindowSystem.X11 == 1,
                _ => X11ErrorHandler.ProcessKey == 0 && X11ErrorHandler.RegistrationTag != 0,
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies a live X11 window takes clipboard and caret calls made on it directly, and one made with a logger opens the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnX11Window_AnswersItsOwnMembers()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var window = harness.Window;
        var logger = new RecordingLogger();
        using var logged = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, harness.Name, logger);

        Gen.Select(Gen.Int[1, 1 + 1 + 1], Gen.String[0, ShortText], Gen.Int, Gen.Int, static (side, name, x, y) => new Calls(side, name, x, y))
            .Sample(
                calls =>
                {
                    window.SetTextInputArea(new(calls.X, calls.Y, calls.Side, calls.Side));
                    logged.SetTextInputArea(new(calls.Y, calls.X, calls.Side, calls.Side));
                    var image = new ClipboardImage(calls.Side, calls.Side, new byte[calls.Side * calls.Side * ClipboardImage.BytesPerPixel]);
                    var path = $"/tmp/{Uri.EscapeDataString(calls.Name)}x";
                    var pictured = window.SetClipboardImage(image, CancellationToken.None);
                    var got = window.GetClipboardImage(CancellationToken.None);
                    var filed = window.SetClipboardFiles([path]);
                    var files = window.GetClipboardFiles();
                    return pictured && filed && !window.SetClipboardFiles([])
                        && (got is null || (got.Width == calls.Side && got.Height == calls.Side))
                        && (files is null || files[0] == path);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>A wait.</summary>
    /// <param name="Signal">Whether the wake-up is signalled.</param>
    /// <param name="Data">Whether the connection has data.</param>
    private sealed record Waiting(bool Signal, bool Data);

    /// <summary>A check.</summary>
    /// <param name="Held">What the resource holds.</param>
    /// <param name="Wanted">What is wanted.</param>
    private sealed record Kept(int Held, int Wanted);

    /// <summary>Calls on a window.</summary>
    /// <param name="Side">A side of a picture.</param>
    /// <param name="Name">Part of a file name.</param>
    /// <param name="X">A caret position.</param>
    /// <param name="Y">Another.</param>
    private sealed record Calls(int Side, string Name, int X, int Y);
}
