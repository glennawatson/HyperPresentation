// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the Wayland connection finds and reaches a compositor.</summary>
public sealed class WaylandConnectionTests
{
    /// <summary>The name of the display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the runtime folder variable.</summary>
    private const string RuntimeDirectory = "XDG_RUNTIME_DIR";

    /// <summary>The longest a pump waits for the compositor, in milliseconds.</summary>
    private const int WaitMilliseconds = 5000;

    /// <summary>The size of an event with no arguments.</summary>
    private const byte EventSize = 8;

    /// <summary>The bytes of control data in the test that reads three messages.</summary>
    private const int ControlBytes = 88;

    /// <summary>The size of a control message header.</summary>
    private const int ControlHeader = 16;

    /// <summary>The distance from one control message holding one word to the next, padded to a pointer.</summary>
    private const int ControlStep = 24;

    /// <summary>Where the level sits in a control message header.</summary>
    private const int LevelOffset = 8;

    /// <summary>Where the type sits in a control message header.</summary>
    private const int TypeOffset = 12;

    /// <summary>The socket level of control messages.</summary>
    private const int SocketLevel = 1;

    /// <summary>The control message type that passes file descriptors.</summary>
    private const int RightsType = 1;

    /// <summary>The control message type that passes the sender's credentials.</summary>
    private const int CredentialsType = 2;

    /// <summary>A descriptor number written into crafted control data.</summary>
    private const int FirstDescriptor = 42;

    /// <summary>The place of the third control message.</summary>
    private const int Third = 2;

    /// <summary>The place of the fourth control message.</summary>
    private const int Fourth = 3;

    /// <summary>Verifies a socket named relative to the runtime folder is reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_ReachesARelativeSocketName()
    {
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, Path.GetFileName(compositor.SocketPath));
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, Path.GetDirectoryName(compositor.SocketPath));

        using var connection = WaylandConnection.TryConnect();

        await Assert.That(connection).IsNotNull();
        await Assert.That(connection!.Socket.Connected).IsTrue();
    }

    /// <summary>Verifies no connection is made when the display is not named, or names a socket nothing listens on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_WithoutAReachableSocket_GivesNothing()
    {
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, null);
        using var missing = new EnvironmentVariableScope(WaylandDisplay, "/nonexistent/hyperpresentation-wayland");
        var unreachable = WaylandConnection.TryConnect();
        using var unset = new EnvironmentVariableScope(WaylandDisplay, null);

        await Assert.That(unreachable).IsNull();
        await Assert.That(WaylandConnection.TryConnect()).IsNull();
    }

    /// <summary>Verifies that a compositor which accepts nothing and has no room left is given up on.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_ACompositorThatNeverAccepts_GivesNothing(CancellationToken cancellationToken)
    {
        var folder = Directory.CreateTempSubdirectory("hp-wayland-");
        try
        {
            var path = Path.Combine(folder.FullName, "socket");
            using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(path));
            listener.Listen(0);
            using var waiting = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            await waiting.ConnectAsync(new UnixDomainSocketEndPoint(path), cancellationToken);
            using var display = new EnvironmentVariableScope(WaylandDisplay, path);

            using var connection = await Task.Run(WaylandConnection.TryConnect, cancellationToken)
                .WaitAsync(TimeSpan.FromMilliseconds(WaitMilliseconds + WaitMilliseconds), cancellationToken);

            await Assert.That(connection).IsNull();
        }
        finally
        {
            folder.Delete(true);
        }
    }

    /// <summary>Verifies that a socket name relative to a runtime folder that is not set is not found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_RelativeNameWithoutARuntimeFolder_GivesNothing()
    {
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, null);
        using var display = new EnvironmentVariableScope(WaylandDisplay, "hyperpresentation-missing-wayland");

        await Assert.That(WaylandConnection.TryConnect()).IsNull();
    }

    /// <summary>Verifies that a compositor that closes in the middle of an event is reported, not taken as an orderly end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_EndInTheMiddleOfAnEvent_Throws()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        raw.Peer.Send([1, 0, 0, 0]);
        raw.Peer.Dispose();

        await Assert.That(() => raw.Connection.Pump(WaitMilliseconds, wake, static (ref _) => { })).Throws<EndOfStreamException>();
    }

    /// <summary>Verifies that a request with a descriptor is dropped once the compositor has ended the connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FlushWithDescriptor_AfterTheEnd_SendsNothing()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        raw.Peer.Dispose();
        var handled = raw.Connection.Pump(WaitMilliseconds, wake, static (ref _) => { });
        raw.Connection.Writer.WriteUInt(1);

        raw.Connection.FlushWithDescriptor(0);
        var again = raw.Connection.Pump(0, wake, static (ref _) => { });

        await Assert.That(handled).IsFalse();
        await Assert.That(again).IsFalse();
        await Assert.That(raw.Connection.Ended).IsTrue();
        await Assert.That(raw.Connection.Writer.Length).IsEqualTo(0);
    }

    /// <summary>Verifies that a request with a descriptor that the closed compositor cannot take is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FlushWithDescriptor_ToAClosedCompositor_Throws()
    {
        using var raw = new WaylandRawPeer();
        raw.Peer.Dispose();
        raw.Connection.Writer.WriteUInt(1);

        await Assert.That(() => raw.Connection.FlushWithDescriptor(0)).Throws<IOException>();
    }

    /// <summary>Verifies that the compositor can end its event stream while a window's request is still unread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_EndOfEventsWithAnUnreadRequest_IsOrderly()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        raw.Connection.Writer.WriteUInt(1);
        raw.Connection.Flush();
        raw.Peer.EndEvents();

        var handled = raw.Connection.Pump(WaitMilliseconds, wake, static (ref _) => { });

        await Assert.That(handled).IsFalse();
        await Assert.That(raw.Connection.Ended).IsTrue();
    }

    /// <summary>Verifies that a compositor that drops the connection with requests still unread resets it, and the reset is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_ResetConnection_Throws()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        raw.Connection.Writer.WriteUInt(1);
        raw.Connection.Flush();
        raw.Peer.Dispose();

        await Assert.That(() => raw.Connection.Pump(WaitMilliseconds, wake, static (ref _) => { })).Throws<SocketException>();
    }

    /// <summary>Verifies that a descriptor no event claimed is closed with the connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ClosesDescriptorsNoEventClaimed()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();

        // Any open descriptor will do: the kernel hands the connection a copy of it, which is what must be closed.
        raw.Peer.SendWithDescriptor([1, 0, 0, 0, 0, 0, EventSize, 0], (int)raw.Connection.Socket.Handle);
        var events = 0;

        var handled = raw.Connection.Pump(WaitMilliseconds, wake, (ref _) => events++);
        raw.Connection.Dispose();

        await Assert.That(handled).IsTrue();
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(raw.Connection.TryTakeDescriptor(out _)).IsFalse();
    }

    /// <summary>Verifies that descriptors are read from rights messages only, and reading stops at a message too short to be one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadDescriptors_KeepsOnlyRights()
    {
        var control = new byte[ControlBytes];
        WriteControl(control, 0, ControlHeader + sizeof(int), CredentialsType, FirstDescriptor + 1);

        // Rights at a level other than the socket level are some other protocol's message, not descriptors.
        WriteControl(control, ControlStep, ControlHeader + sizeof(int), RightsType, FirstDescriptor + 1);
        _ = BitConverter.TryWriteBytes(control.AsSpan(ControlStep + LevelOffset), 0);
        WriteControl(control, ControlStep * Third, ControlHeader + sizeof(int), RightsType, FirstDescriptor);
        _ = BitConverter.TryWriteBytes(control.AsSpan(ControlStep * Fourth), (nuint)sizeof(int));
        var descriptors = new Queue<int>();

        WaylandConnection.ReadDescriptors(control, descriptors);

        await Assert.That(descriptors).IsEquivalentTo([FirstDescriptor]);
    }

    /// <summary>Verifies that a rights message that claims more data than was written is read only up to the end of the data.</summary>
    /// <param name="claimed">The length the message states, including one so large that stepping over it would wrap.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ControlBytes)]
    [Arguments(int.MaxValue)]
    public async Task ReadDescriptors_OverlongMessage_StopsAtTheEnd(int claimed)
    {
        var control = new byte[ControlStep];
        WriteControl(control, 0, claimed, RightsType, FirstDescriptor);
        var descriptors = new Queue<int>();

        WaylandConnection.ReadDescriptors(control, descriptors);

        await Assert.That(descriptors).IsEquivalentTo([FirstDescriptor, 0]);
    }

    /// <summary>Writes one control message.</summary>
    /// <param name="control">The control data.</param>
    /// <param name="offset">Where the message starts.</param>
    /// <param name="size">The size the message claims.</param>
    /// <param name="type">The message type at the socket level.</param>
    /// <param name="value">The first word of its data.</param>
    private static void WriteControl(Span<byte> control, int offset, int size, int type, int value)
    {
        var message = control[offset..];
        _ = BitConverter.TryWriteBytes(message, (nuint)size);
        _ = BitConverter.TryWriteBytes(message[LevelOffset..], SocketLevel);
        _ = BitConverter.TryWriteBytes(message[TypeOffset..], type);
        _ = BitConverter.TryWriteBytes(message[ControlHeader..], value);
    }
}
