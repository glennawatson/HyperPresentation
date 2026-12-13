// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Connects the D-Bus client to a scripted bus, to check how it signs in, reads what it is sent and closes.</summary>
public sealed class DBusConnectionFakeBusTests
{
    /// <summary>A line longer than the receive buffer, which makes it grow.</summary>
    private const int LongLine = 5000;

    /// <summary>The reason a connection gives when a send to the bus fails.</summary>
    private const string SendFailed = "Sending to the bus failed.";

    /// <summary>Why the connection closed when reading from the bus failed.</summary>
    private const string ReadFailed = "Reading from the bus failed.";

    /// <summary>Why the connection closed when the bus ended it.</summary>
    private const string BusClosed = "The bus closed the connection.";

    /// <summary>A line longer than signing in ever needs.</summary>
    private const int TooLongLine = 17_000;

    /// <summary>A message type D-Bus does not have.</summary>
    private const byte UnknownType = 9;

    /// <summary>A body length a header claims and the bus never sends.</summary>
    private const uint ClaimedBody = 64;

    /// <summary>The bytes of a header the bus sends before it closes.</summary>
    private const int PartOfAHeader = 5;

    /// <summary>A version of D-Bus that does not exist.</summary>
    private const byte NoVersion = 2;

    /// <summary>Verifies that a client signs in when the bus accepts without asking for data, and gets its unique name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignIn_AcceptedStraightAway()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.AcceptAsync();
        var request = await bus.ReadSignInAsync();
        await bus.SendTextAsync("OK abc\r\n");
        var begin = await bus.ReadLineAsync();
        using (var hello = await bus.ReceiveAsync())
        {
            await bus.ReplyAsync(hello, FakeBus.ClientName);
        }

        await connecting;

        await Assert.That(request).IsEqualTo("AUTH EXTERNAL");
        await Assert.That(begin).IsEqualTo("BEGIN");
        await Assert.That(connection.UniqueName).IsEqualTo(FakeBus.ClientName);
    }

    /// <summary>Verifies that a client takes a sign-in answer longer than its buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignIn_LongAnswer_GrowsTheBuffer()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.AcceptAsync();
        _ = await bus.ReadSignInAsync();
        await bus.SendTextAsync($"OK {new string('a', LongLine)}\r\n");
        _ = await bus.ReadLineAsync();
        using (var hello = await bus.ReceiveAsync())
        {
            await bus.ReplyAsync(hello, FakeBus.ClientName);
        }

        await connecting;

        await Assert.That(connection.UniqueName).IsEqualTo(FakeBus.ClientName);
    }

    /// <summary>Verifies each answer to the sign-in that fails it.</summary>
    /// <param name="answer">What the bus sends, or empty to close the connection.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("REJECTED EXTERNAL\r\n")]
    [Arguments("")]
    [Arguments("long")]
    public async Task SignIn_Refused_FailsAsIO(string answer)
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.AcceptAsync();
        _ = await bus.ReadSignInAsync();
        await Answer(bus, answer);

        await Assert.That(async () => await connecting).Throws<IOException>();
    }

    /// <summary>Verifies that a bus that drops the client before reading its sign-in fails it as I/O, with the socket's error inside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignIn_Reset_WrapsTheSocketError()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.AcceptAsync();
        bus.Client!.Dispose();

        var failure = await Assert.That(async () => await connecting).Throws<IOException>();

        await Assert.That(failure!.InnerException is SocketException || failure.Message.Contains("closed", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Verifies that a connection closed while it signs in fails the sign-in, even when the bus then accepts it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignIn_ClosedMeanwhile_Fails()
    {
        await using var bus = FakeBus.Start();
        var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.AcceptAsync();
        _ = await bus.ReadSignInAsync();

        // Closing it here, before the bus answers, is what the test is about, so it is not left to a using.
        connection.Dispose();
        await bus.SendTextAsync("OK abc\r\n");

        await Assert.That(async () => await connecting).Throws<IOException>();
    }

    /// <summary>Verifies that connecting with a token already cancelled stops before the socket connects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Connect_Cancelled_Stops()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();

        await Assert.That(async () => await connection.ConnectAsync(cancel.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that an address with no Unix socket in it fails as I/O.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Connect_NoUnixSocket_FailsAsIO()
    {
        using var connection = new DBusConnection("tcp:host=localhost,port=1");

        await Assert.That(async () => await connection.ConnectAsync(CancellationToken.None)).Throws<IOException>();
    }

    /// <summary>
    /// Verifies that a message of a type D-Bus does not have, and a reply nobody waits for, are dropped and the connection carries on,
    /// and that a big-endian signal reaches its subscription.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_OddOnesAreDroppedAndBigEndianRead()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.GreetAsync();
        await connecting;
        var heard = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var subscribing = connection.SubscribeAsync(new(null, null, null, "Happened"), message => heard.TrySetResult(message.Path), static _ => { }, bus.Token);
        using (var addMatch = await bus.ReceiveAsync())
        {
            await bus.ReplyAsync(addMatch, null);
        }

        using var subscription = await subscribing;
        await bus.SendAsync(Bare((DBusMessageType)UnknownType, false, bus.NextSerial()));
        await bus.SendAsync(Bare(DBusMessageType.MethodReturn, false, bus.NextSerial()));
        await bus.SendAsync(Signal(bus.NextSerial()));

        await Assert.That(await heard.Task.WaitAsync(bus.Token)).IsEqualTo("/big");
    }

    /// <summary>Verifies each way the bus can end the connection fails the calls still waiting and ends the subscriptions.</summary>
    /// <param name="ending">How it ends: inside a message, inside a header, between messages, or with a bad message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("message")]
    [Arguments("header")]
    [Arguments("between")]
    [Arguments("bad")]
    public async Task BusEnds_FailsWhatWaits(string ending)
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.GreetAsync();
        await connecting;
        var ended = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var subscribing = connection.SubscribeAsync(new(null, null, null, null), static _ => { }, reason => ended.TrySetResult(reason), bus.Token);
        using (var addMatch = await bus.ReceiveAsync())
        {
            await bus.ReplyAsync(addMatch, null);
        }

        using var subscription = await subscribing;
        var waiting = connection.CallAsync(Ping(), bus.Token);
        using (var ping = await bus.ReceiveAsync())
        {
            await End(bus, ending);
        }

        await Assert.That(async () => await waiting).Throws<IOException>();
        await Assert.That(await ended.Task.WaitAsync(bus.Token)).IsTypeOf<IOException>();
        await Assert.That(connection.TrySend(Ping())).IsFalse();
    }

    /// <summary>Verifies that a send the bus refuses closes the connection and fails the call it carried.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SendFails_ClosesTheConnection()
    {
        await using var bus = FakeBus.Start();
        using var connection = new DBusConnection(bus.Address);
        var connecting = connection.ConnectAsync(bus.Token);
        await bus.GreetAsync();
        await connecting;

        // On Linux a socket that will read no more makes the other side's next send fail at once. BSD sockets quietly drop what
        // arrives after that, so on macOS the bus resets the socket instead. A reset, which Windows also sends for a socket that
        // will read no more, fails the connection's waiting read too, and either failure can close the connection first.
        var reset = OperatingSystem.IsMacOS();
        if (reset)
        {
            bus.Client!.LingerState = new(true, 0);
            bus.Client.Close();
        }
        else
        {
            bus.Client!.Shutdown(SocketShutdown.Receive);
        }

        var failure = await Assert.That(async () => await connection.CallAsync(Ping(), bus.Token)).Throws<IOException>();
        string[] reasons = OperatingSystem.IsLinux() && !reset ? [SendFailed] : [SendFailed, ReadFailed, BusClosed];

        await Assert.That(reasons).Contains(failure!.InnerException?.Message!);
    }

    /// <summary>Sends the bus's answer to the sign-in.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="answer">The answer, empty to close, or <c>long</c> for a line with no end.</param>
    /// <returns>A task that completes once it is sent.</returns>
    private static Task Answer(FakeBus bus, string answer)
    {
        switch (answer)
        {
            case "":
            {
                bus.Client!.Shutdown(SocketShutdown.Send);
                return Task.CompletedTask;
            }

            case "long":
            {
                return SendUntilCutOffAsync(bus, new('a', TooLongLine));
            }

            default:
            {
                return bus.SendTextAsync(answer);
            }
        }
    }

    /// <summary>Sends text the client stops reading part way, because the line is too long.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes once the text is sent or the client has closed the socket.</returns>
    private static async Task SendUntilCutOffAsync(FakeBus bus, string text)
    {
        try
        {
            await bus.SendTextAsync(text).ConfigureAwait(false);
        }
        catch (SocketException)
        {
            // The client closes the socket as soon as it sees the line is too long, so on macOS the rest of the send fails.
        }
    }

    /// <summary>Ends the connection from the bus's side.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="ending">How.</param>
    /// <returns>A task that completes once it has.</returns>
    private static async Task End(FakeBus bus, string ending)
    {
        switch (ending)
        {
            case "message":
            {
                await bus.SendAsync(Bare(DBusMessageType.Signal, true, bus.NextSerial())).ConfigureAwait(false);
                break;
            }

            case "header":
            {
                await bus.SendAsync(Bare(DBusMessageType.Signal, false, bus.NextSerial())[..PartOfAHeader]).ConfigureAwait(false);
                break;
            }

            case "bad":
            {
                var bad = Bare(DBusMessageType.Signal, false, bus.NextSerial());
                bad[DBusProtocol.VersionOffset] = NoVersion;
                await bus.SendAsync(bad).ConfigureAwait(false);
                return;
            }

            default:
            {
                break;
            }
        }

        bus.Client!.Shutdown(SocketShutdown.Send);
    }

    /// <summary>Builds a message with no fields, and optionally a body it claims to have.</summary>
    /// <param name="type">The message type.</param>
    /// <param name="claimsBody">Whether the header claims a body.</param>
    /// <param name="serial">The serial.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bare(DBusMessageType type, bool claimsBody, uint serial)
    {
        var builder = new WireBuilder(false);
        builder.Header(type, DBusProtocol.NoReplyExpected, serial);
        builder.EndHeader();
        var bytes = builder.ToMessage();
        if (claimsBody)
        {
            bytes[DBusProtocol.BodyLengthOffset] = (byte)ClaimedBody;
        }

        return bytes;
    }

    /// <summary>Builds a big-endian signal.</summary>
    /// <param name="serial">The serial.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Signal(uint serial)
    {
        var builder = new WireBuilder(true);
        builder.Header(DBusMessageType.Signal, DBusProtocol.NoReplyExpected, serial);
        builder.Field(DBusProtocol.PathField, "o", "/big");
        builder.Field(DBusProtocol.InterfaceField, "s", "org.example.Events");
        builder.Field(DBusProtocol.MemberField, "s", "Happened");
        builder.EndHeader();
        return builder.ToMessage();
    }

    /// <summary>Writes a call to the bus that the fake bus never answers.</summary>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Ping()
    {
        using var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, "org.freedesktop.DBus.Peer", "Ping", null);
        return writer.CreateMessage();
    }
}
