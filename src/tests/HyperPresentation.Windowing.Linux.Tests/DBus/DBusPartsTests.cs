// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using CsCheck;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests.Accessibility;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Checks the parts of the D-Bus client that need no bus: addresses, rules, handlers, errors, requests and waiting calls.</summary>
public sealed class DBusPartsTests
{
    /// <summary>An address no bus listens at.</summary>
    private const string NoBus = "unix:path=/nonexistent/hyperpresentation-parts.sock";

    /// <summary>The longest socket path generated; Linux allows 107 bytes.</summary>
    private const int LongestPath = 60;

    /// <summary>The letter a path too long for a socket is made of.</summary>
    private const char FillLetter = 'x';

    /// <summary>A serial for the waiting calls.</summary>
    private const uint SomeSerial = 3;

    /// <summary>A body length that makes a message longer than D-Bus allows.</summary>
    private const uint HugeBody = 0x0800_0000;

    /// <summary>The length of the header fields in the header-length test.</summary>
    private const uint SomeFields = 13;

    /// <summary>The length of the body in the header-length test.</summary>
    private const uint SomeBody = 5;

    /// <summary>The whole length the header-length test expects: the fixed header, the fields padded to 8, then the body.</summary>
    private const int ExpectedLength = 37;

    /// <summary>The unique name of a caller.</summary>
    private const string Caller = ":1.9";

    /// <summary>Verifies the session bus address comes from the environment as it is now, and an empty one means no bus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_ReadsTheVariableNow()
    {
        string? set;
        string? empty;
        using (new SessionBusAddressScope(NoBus))
        {
            set = DBusAddress.Session();
        }

        using (new SessionBusAddressScope(string.Empty))
        {
            empty = DBusAddress.Session();
        }

        await Assert.That(set).IsEqualTo(NoBus);
        await Assert.That(empty).IsNull();
    }

    /// <summary>
    /// Verifies the sockets an address names, in order, passing over the transports and keys the client cannot use, and paths that no
    /// socket can have. An abstract name shows with <c>@</c> in place of the zero byte that starts it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndPoints_ReadEveryUnixSocket()
    {
        var found = DBusAddress.EndPoints(
            "tcp:host=localhost,port=1; unix:guid=1,path=/run/a%20b ;unix:abstract=/tmp/dbus-x;unix:tmpdir=/tmp;unix:flag;"
            + $"unix:path=;unix:path=/{new string(FillLetter, LongestPath * LongestPath)};;");

        await Assert.That(found.Select(static endPoint => endPoint.ToString()).ToArray()).IsEquivalentTo(["/run/a b", "@/tmp/dbus-x"]);
    }

    /// <summary>Verifies that any path, escaped as an address escapes it, reads back as itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyEscapedPath_ReadsBack()
    {
        var checkedCases = 0;
        Gen.String[Gen.Char[' ', '~'], 1, LongestPath].Sample(
            path =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return DBusAddress.EndPointOf($"unix:path={Uri.EscapeDataString(path)}")?.ToString() == path;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the length of a whole message is read from its fixed header in either byte order.</summary>
    /// <param name="bigEndian">Whether the header is big-endian.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MessageLength_ReadsEitherByteOrder(bool bigEndian) =>
        await Assert.That(DBusSocket.MessageLength(FixedHeader(bigEndian ? DBusProtocol.BigEndian : DBusProtocol.LittleEndian, bigEndian, SomeBody))).IsEqualTo(ExpectedLength);

    /// <summary>Verifies that a header of no known byte order, or one that is too long, is bad data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MessageLength_RefusesBadHeaders()
    {
        await Assert.That(static () => DBusSocket.MessageLength(FixedHeader((byte)'x', false, SomeBody))).Throws<InvalidDataException>();
        await Assert.That(static () => DBusSocket.MessageLength(FixedHeader(DBusProtocol.LittleEndian, false, HugeBody))).Throws<InvalidDataException>();
    }

    /// <summary>Verifies which paths a handler serves, with and without the paths under it.</summary>
    /// <param name="path">The path called.</param>
    /// <param name="childPaths">Whether the handler serves the paths under its own.</param>
    /// <param name="expected">Whether it serves the call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", true, false)]
    [Arguments("/a/b", false, true)]
    [Arguments("/a/b/c", false, false)]
    [Arguments("/a/b/c", true, true)]
    [Arguments("/a/bc", true, false)]
    [Arguments("/a", true, false)]
    [Arguments("/x/b/c", true, false)]
    public async Task Handler_ServesItsPaths(string path, bool childPaths, bool expected) =>
        await Assert.That(new DBusMethodHandler("/a/b", childPaths, static _ => { }).Serves(path)).IsEqualTo(expected);

    /// <summary>Verifies the text of a rule names only the parts it has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MatchRule_WritesItsParts()
    {
        await Assert.That(new DBusMatchRule(null, null, null, null).Text()).IsEqualTo("type='signal'");
        await Assert.That(new DBusMatchRule(":1.2", "/p", "a.b", "M").Text()).IsEqualTo("type='signal',sender=':1.2',path='/p',interface='a.b',member='M'");
    }

    /// <summary>Verifies which signals a rule fits: a unique sender is compared, a well-known one is left to the bus.</summary>
    /// <param name="sender">The rule's sender.</param>
    /// <param name="member">The rule's member.</param>
    /// <param name="expected">Whether the signal fits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null, null, true)]
    [Arguments(Caller, "Happened", true)]
    [Arguments(":1.10", null, false)]
    [Arguments("org.example.Name", null, true)]
    [Arguments(null, "Other", false)]
    public async Task MatchRule_FitsSignals(string? sender, string? member, bool expected)
    {
        using var signal = WireMessages.Read(Signal(Caller));

        await Assert.That(new DBusMatchRule(sender, "/from", "org.example.Events", member).Matches(signal)).IsEqualTo(expected);
    }

    /// <summary>Verifies the standard constructors of the error say the call failed without saying how.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ErrorException_StandardConstructors()
    {
        var inner = new IOException("inner");

        await Assert.That(new DBusErrorException().ErrorName).IsEqualTo(DBusProtocol.FailedError);
        await Assert.That(new DBusErrorException("text").Message).IsEqualTo("text");
        await Assert.That(new DBusErrorException("text", inner).InnerException).IsSameReferenceAs(inner);
        await Assert.That(new DBusErrorException("text", inner).ErrorName).IsEqualTo(DBusProtocol.FailedError);
        await Assert.That(new DBusErrorException("org.example.Error", "text").ErrorName).IsEqualTo("org.example.Error");
    }

    /// <summary>Verifies that a reply to a call that asked for none is dropped and not sent, and still counts as answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_DropsTheReplyNobodyWants()
    {
        using var connection = new DBusConnection(NoBus);
        using var call = WireMessages.Read(Call(DBusProtocol.NoReplyExpected));
        var request = new DBusRequest(connection, call);

        request.ReplyUnknownMethod();

        await Assert.That(request.ReplySent).IsTrue();
        await Assert.That(request.IsIntrospection).IsFalse();
    }

    /// <summary>Verifies that a cancellation registration carrying no pending call cancels nothing, and one carrying a call cancels it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancelRegistered_CancelsOnlyAPendingCall()
    {
        using var connection = new DBusConnection(NoBus);
        var pending = new DBusPendingCall(connection, SomeSerial);

        DBusPendingCall.CancelRegistered(null);
        await Assert.That(pending.Reply.IsCompleted).IsFalse();

        DBusPendingCall.CancelRegistered(pending);
        await Assert.That(pending.Reply.IsCanceled).IsTrue();
    }

    /// <summary>Verifies that a waiting call fails with the reason its connection closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PendingCall_FailsWhenTheConnectionCloses()
    {
        using var connection = new DBusConnection(NoBus);
        var pending = new DBusPendingCall(connection, SomeSerial);
        var reason = new IOException("closed");
        pending.StopWhen(CancellationToken.None);

        pending.Fail(reason);

        await Assert.That(async () => await pending.Reply).Throws<IOException>().WithMessage("closed");
    }

    /// <summary>Verifies that a call already cancelled drops a reply that comes late.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PendingCall_CancelledDropsALateReply()
    {
        using var connection = new DBusConnection(NoBus);
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        var pending = new DBusPendingCall(connection, SomeSerial);
        pending.StopWhen(cancel.Token);

        pending.Complete(WireMessages.Read(Call(0)));

        await Assert.That(pending.Reply.IsCanceled).IsTrue();
    }

    /// <summary>Verifies that a subscription that has ended hands no more signals to its receiver, and tells it once why it ended.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscription_Ended_ReceivesNothing()
    {
        using var connection = new DBusConnection(NoBus);
        var received = 0;
        var endings = 0;
        var subscription = new DBusSignalSubscription(connection, new(null, null, null, null), _ => received++, _ => endings++);
        using var signal = WireMessages.Read(Signal(Caller));

        subscription.End(new IOException("first"));
        subscription.End(new IOException("again"));
        subscription.Deliver(signal);

        await Assert.That(received).IsEqualTo(0);
        await Assert.That(endings).IsEqualTo(1);
    }

    /// <summary>Verifies that a socket returns its buffer once, however often it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Socket_DisposesTwice()
    {
        var socket = new DBusSocket(new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
        socket.Dispose();
        socket.Dispose();

        await Assert.That(() => socket.Abort()).ThrowsNothing();
    }

    /// <summary>Verifies that a connection given up before it starts ends as cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Socket_GivenUpBeforeConnecting_IsCancelled()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.That(async () => await DBusSocket.ConnectAsync("unix:path=/nonexistent/hyperpresentation-test.sock", source.Token))
            .Throws<OperationCanceledException>();
    }

    /// <summary>Builds the fixed part of a header with a body length, and fields 13 bytes long.</summary>
    /// <param name="order">The byte order's mark.</param>
    /// <param name="bigEndian">Whether the numbers are big-endian.</param>
    /// <param name="body">The body's length.</param>
    /// <returns>The 16 bytes.</returns>
    private static byte[] FixedHeader(byte order, bool bigEndian, uint body)
    {
        var header = new byte[DBusProtocol.FixedHeaderLength];
        header[0] = order;
        header[DBusProtocol.VersionOffset] = DBusProtocol.Version;
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(DBusProtocol.BodyLengthOffset), body);
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(DBusProtocol.FieldsLengthOffset), SomeFields);
            return header;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(DBusProtocol.BodyLengthOffset), body);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(DBusProtocol.FieldsLengthOffset), SomeFields);
        return header;
    }

    /// <summary>Builds a signal from a sender.</summary>
    /// <param name="sender">The sender.</param>
    /// <returns>The signal's bytes.</returns>
    private static byte[] Signal(string sender)
    {
        var builder = new WireBuilder(false);
        builder.Header(DBusMessageType.Signal, DBusProtocol.NoReplyExpected, SomeSerial);
        builder.Field(DBusProtocol.PathField, "o", "/from");
        builder.Field(DBusProtocol.InterfaceField, "s", "org.example.Events");
        builder.Field(DBusProtocol.MemberField, "s", "Happened");
        builder.Field(DBusProtocol.SenderField, "s", sender);
        builder.EndHeader();
        return builder.ToMessage();
    }

    /// <summary>Builds a call with flags.</summary>
    /// <param name="flags">The flags.</param>
    /// <returns>The call's bytes.</returns>
    private static byte[] Call(byte flags)
    {
        var builder = new WireBuilder(false);
        builder.Header(DBusMessageType.MethodCall, flags, SomeSerial);
        builder.Field(DBusProtocol.PathField, "o", "/");
        builder.Field(DBusProtocol.InterfaceField, "s", "org.example.Thing");
        builder.Field(DBusProtocol.MemberField, "s", "Do");
        builder.Field(DBusProtocol.SenderField, "s", Caller);
        builder.EndHeader();
        return builder.ToMessage();
    }
}
