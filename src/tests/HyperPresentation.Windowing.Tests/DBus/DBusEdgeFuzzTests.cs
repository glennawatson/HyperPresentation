// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Feeds the edges of the D-Bus and Linux helpers: errors, headers, pending calls, subscriptions and late calls after disposal.</summary>
public sealed class DBusEdgeFuzzTests
{
    /// <summary>The deepest nesting of variants generated, past what a message may hold.</summary>
    private const int MostNesting = 80;

    /// <summary>The longest string read.</summary>
    private const int LongestString = 32;

    /// <summary>The code of a header field no version of D-Bus defines.</summary>
    private const byte UnknownField = 100;

    /// <summary>Gets text for names and messages.</summary>
    private static Gen<string> Text { get; } = Gen.String[Gen.Char["ab.:/_-é "], 0, MostNesting];

    /// <summary>Verifies every way of making an error names it, and a reply is read with its own name and text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyError_IsNamedAndReadBack()
    {
        var checkedCases = 0;
        Gen.Select(Text, Text, Gen.Bool, Gen.Int[0, 1 + 1], Gen.Bool).Sample(
            (name, text, named, body, bigEndian) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var inner = new IOException(text);
                var made = new DBusErrorException().ErrorName == DBusProtocol.FailedError
                    && new DBusErrorException(text).Message == text
                    && new DBusErrorException(text, inner) is { InnerException: IOException } wrapped && wrapped.ErrorName == DBusProtocol.FailedError
                    && new DBusErrorException(name, text).ErrorName == name;
                using var reply = WireMessages.Read(Error(named ? name : null, body, text, bigEndian));
                var read = DBusErrorException.From(reply);
                var expected = named ? name : DBusProtocol.FailedError;
                return made && read.ErrorName == expected && read.Message == (body == 0 ? text : expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any fixed header gives a length within the limit or is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHeader_GivesItsLengthOrIsRefused()
    {
        var order = Gen.OneOf(DBusProtocol.LittleEndian, DBusProtocol.BigEndian, (byte)'x');
        var size = Gen.OneOf(Gen.UInt[0, MostNesting], Gen.UInt);
        var checkedCases = 0;
        Gen.Select(order, size, size).Sample(
            (first, body, fields) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var header = new byte[DBusProtocol.FixedHeaderLength];
                header[0] = first;
                if (first == DBusProtocol.BigEndian)
                {
                    BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(DBusProtocol.BodyLengthOffset), body);
                    BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(DBusProtocol.FieldsLengthOffset), fields);
                }
                else
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(DBusProtocol.BodyLengthOffset), body);
                    BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(DBusProtocol.FieldsLengthOffset), fields);
                }

                try
                {
                    var length = DBusSocket.MessageLength(header);
                    return length >= DBusProtocol.FixedHeaderLength + fields + body && length <= DBusProtocol.MaxMessageLength;
                }
                catch (InvalidDataException)
                {
                    return first == (byte)'x' || (ulong)DBusProtocol.FixedHeaderLength + fields + body + DBusProtocol.StructAlignment > DBusProtocol.MaxMessageLength;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a header field nobody knows is skipped however deeply it nests, or refused past the limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNesting_IsSkippedOrRefused()
    {
        var checkedCases = 0;
        var version = Gen.Frequency((FuzzCounts.Common, Gen.Const(DBusProtocol.Version)), (FuzzCounts.Rare, Gen.Byte));
        Gen.Select(Gen.Int[0, MostNesting], Gen.UInt, Gen.Bool, Gen.OneOf((byte)0, UnknownField), version).Sample(
            (depth, value, bigEndian, code, sent) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var builder = new WireBuilder(bigEndian);
                builder.Header(DBusMessageType.Signal, 0, 1);
                builder.Pad(DBusProtocol.StructAlignment);
                builder.Byte(code);
                for (var i = 0; i < depth; i++)
                {
                    builder.Signature("v");
                }

                builder.Signature("u");
                builder.UInt32(value);
                builder.EndHeader();
                try
                {
                    var bytes = builder.ToMessage();
                    bytes[DBusProtocol.VersionOffset] = sent;
                    using var message = WireMessages.Read(bytes);
                    return message.Type == DBusMessageType.Signal && sent == DBusProtocol.Version;
                }
                catch (InvalidDataException)
                {
                    return depth > 1 || sent != DBusProtocol.Version;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a variant is read as a boolean only when it holds one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVariant_IsReadAsABooleanOnlyWhenItIsOne()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf("b", "u"), Gen.Bool, Gen.Bool).Sample(
            (type, value, bigEndian) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var builder = new WireBuilder(bigEndian);
                builder.Signature(type);
                builder.UInt32(value ? 1U : 0U);
                var reader = new DBusMessageReader(builder.ToBytes(), 0, bigEndian);
                try
                {
                    return reader.ReadVariantBool() == value && type == "b";
                }
                catch (InvalidDataException)
                {
                    return type != "b";
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a string is read only when a zero ends it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyString_IsReadOnlyWhenAZeroEndsIt()
    {
        var checkedCases = 0;
        var end = Gen.OneOf(Gen.Const((byte)0), Gen.Byte[1, byte.MaxValue]);
        Gen.Select(Gen.Byte[(byte)'a', (byte)'z'].Array[0, LongestString], end).Sample(
            (letters, last) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wire = new byte[sizeof(uint) + letters.Length + 1];
                BinaryPrimitives.WriteInt32LittleEndian(wire, letters.Length);
                letters.CopyTo(wire, sizeof(uint));
                wire[^1] = last;
                var reader = new DBusMessageReader(wire, 0, false);
                try
                {
                    return reader.ReadString() == Encoding.ASCII.GetString(letters) && last == 0;
                }
                catch (InvalidDataException)
                {
                    return last != 0;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies an array of no type is refused as it is passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyArrayOfNoType_IsRefused()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf("a", "a)", "a}", "az", "a!"), Gen.UInt, Gen.Bool).Sample(
            (signature, length, bigEndian) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var builder = new WireBuilder(bigEndian);
                builder.UInt32(length);
                var reader = new DBusMessageReader(builder.ToBytes(), 0, bigEndian);
                try
                {
                    reader.SkipValue(signature);
                    return false;
                }
                catch (InvalidDataException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies calls, subscriptions and descriptors used after they are finished with do nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLateCall_DoesNothing()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The wake-up descriptor is on Linux.");
        }

        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.UInt, Text).Sample(
            (cancelFirst, disposeFirst, serial, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var connection = new DBusConnection($"unix:path=/nonexistent/{serial}");
                var pending = new DBusPendingCall(connection, serial);
                if (cancelFirst)
                {
                    DBusPendingCall.CancelRegistered(pending);
                }

                DBusPendingCall.CancelRegistered(text);
                pending.Complete(WireMessages.Read(Error(null, 1 + 1, text, false, DBusMessageType.MethodReturn)));
                var received = 0;
                var subscription = new DBusSignalSubscription(connection, new(null, null, null, null), _ => received++, static _ => { });
                if (disposeFirst)
                {
                    subscription.Dispose();
                }

                var signal = WireMessages.Read(Error(text, 1 + 1, text, false, DBusMessageType.Signal));
                subscription.Deliver(signal);
                signal.Dispose();
                signal.Dispose();
                var socket = new DBusSocket(new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified));
                socket.Dispose();
                socket.Dispose();
                var wake = new EventWake();
                wake.Signal();
                wake.Dispose();
                wake.Signal();
                return pending.Reply.IsCanceled == cancelFirst && received == (disposeFirst ? 0 : 1);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a bus that hangs up at any point ends the file chooser in an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHangUp_EndsTheChooserInAnError()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The file chooser is asked over the session bus on Linux.");
        }

        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, 1 + 1], Gen.Bool, Text).SampleAsync(
            async (answered, save, title) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                await using var bus = FakeBus.Start();
                var picked = PortalFileChooser.Pick(new(title, save ? title : null, false, false, title), title, bus.Address)!.ToTask(bus.Token);
                await bus.GreetAsync();
                for (var i = 0; i < answered; i++)
                {
                    using var call = await bus.ReceiveAsync();
                    await bus.ReplyAsync(call, i == 0 ? null : title);
                }

                bus.Client!.Dispose();
                try
                {
                    _ = await picked;
                    return false;
                }
                catch (IOException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies a match rule fits a signal when every part it names is the signal's, leaving a well-known sender name to the bus.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMatchRule_FitsOnlyTheSignalsItNames()
    {
        var checkedCases = 0;
        var sender = Gen.OneOf(":1.1", ":1.2", "org.example.App");
        var path = Gen.OneOf("/a", "/b");
        var name = Gen.OneOf("a.b", "c.d");
        var anySender = Gen.OneOf(Gen.Const((string?)null), sender.Select(static found => (string?)found));
        var anyPath = Gen.OneOf(Gen.Const((string?)null), path.Select(static found => (string?)found));
        var anyName = Gen.OneOf(Gen.Const((string?)null), name.Select(static found => (string?)found));
        Gen.Select(Gen.Select(anySender, anyPath, anyName, anyName), Gen.Select(sender, path, name, name)).Sample(
            (wanted, sent) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var rule = new DBusMatchRule(wanted.Item1, wanted.Item2, wanted.Item3, wanted.Item4);
                using var signal = WireMessages.Read(SignalOf(sent.Item1, sent.Item2, sent.Item3, sent.Item4));
                var senderFits = wanted.Item1 is null || wanted.Item1[0] != ':' || wanted.Item1 == sent.Item1;
                var fits = senderFits
                    && (wanted.Item2 ?? sent.Item2) == sent.Item2
                    && (wanted.Item3 ?? sent.Item3) == sent.Item3
                    && (wanted.Item4 ?? sent.Item4) == sent.Item4;
                return rule.Matches(signal) == fits;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the small decisions about errors, descriptors, names and missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySmallDecision_IsMadeAsDocumented()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Int[-MostNesting, MostNesting], Gen.OneOf(Text, Gen.Const(AtSpiNames.TextInterface))).Sample(
            (kind, descriptor, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Exception error = kind switch
                {
                    0 => new PlatformNotSupportedException(text),
                    1 => new TimeoutException(text),
                    1 + 1 => new IOException(text),
                    _ => new InvalidOperationException(text),
                };
                var tries = LinuxWindows.IsReasonToTryX11(error) == kind <= 1 + 1;
                var kept = Descriptor(descriptor, text);
                var members = AtSpiIntrospection.MembersOf(text).Length == 0 != (text == AtSpiNames.TextInterface);
                var address = kind switch
                {
                    0 => null,
                    1 => string.Empty,
                    _ => $"unix:path=/nonexistent/{descriptor}",
                };

                // The chooser connects only once it is asked for the paths.
                var picked = PortalFileChooser.Pick(new(text, null, false, false, text), text, address);
                return tries && kept == (descriptor >= 0) && members && picked is null == string.IsNullOrEmpty(address) && RefusesMissingParts(text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Builds the bytes of a signal.</summary>
    /// <param name="sender">The sender's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The signal's name.</param>
    /// <returns>The bytes.</returns>
    private static byte[] SignalOf(string sender, string path, string interfaceName, string member)
    {
        var builder = new WireBuilder(false);
        builder.Header(DBusMessageType.Signal, DBusProtocol.NoReplyExpected, 1);
        builder.Field(DBusProtocol.PathField, "o", path);
        builder.Field(DBusProtocol.InterfaceField, "s", interfaceName);
        builder.Field(DBusProtocol.MemberField, "s", member);
        builder.Field(DBusProtocol.SenderField, "s", sender);
        builder.EndHeader();
        return builder.ToMessage();
    }

    /// <summary>Checks an emitter refuses to be made without its connection or its session.</summary>
    /// <param name="name">The bus name of the session.</param>
    /// <returns><see langword="true"/> when it refuses both.</returns>
    private static bool RefusesMissingParts(string name)
    {
        using var connection = new DBusConnection("unix:path=/nonexistent/emitter");
        var session = new AtSpiSession(new ScriptedAccessibleTree(), name, new RecordingLogger());
        try
        {
            _ = new AtSpiEmitter(null!, session);
            return false;
        }
        catch (ArgumentNullException)
        {
            // The connection is missing.
        }

        try
        {
            _ = new AtSpiEmitter(connection, null!);
            return false;
        }
        catch (ArgumentNullException)
        {
            return true;
        }
    }

    /// <summary>Checks a descriptor, which is refused when negative.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="failure">The message of a refusal.</param>
    /// <returns><see langword="true"/> when it is kept.</returns>
    private static bool Descriptor(int descriptor, string failure)
    {
        try
        {
            return NativeResult.Descriptor(descriptor, failure) == descriptor;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>Builds a message with an optional error name and a body of a kind.</summary>
    /// <param name="name">The error name, or <see langword="null"/> for none.</param>
    /// <param name="body">0 for a text, 1 for a number, otherwise none.</param>
    /// <param name="text">The text.</param>
    /// <param name="bigEndian">The byte order.</param>
    /// <param name="type">The message type.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Error(string? name, int body, string text, bool bigEndian, DBusMessageType type = DBusMessageType.Error)
    {
        var builder = new WireBuilder(bigEndian);
        builder.Header(type, 0, 1);
        if (name is not null)
        {
            builder.Field(DBusProtocol.ErrorNameField, "s", name);
        }

        if (body == 0)
        {
            builder.Field(DBusProtocol.DestinationField, "s", text);
            builder.Field(DBusProtocol.SenderField, "s", text);
            builder.Field(DBusProtocol.ReplySerialField, 1U);
        }

        if (body <= 1)
        {
            builder.Field(DBusProtocol.SignatureField, "g", body == 0 ? "s" : "u");
        }

        builder.EndHeader();
        if (body == 0)
        {
            builder.String(text);
        }
        else if (body == 1)
        {
            builder.UInt32(1);
        }

        return builder.ToMessage();
    }
}
