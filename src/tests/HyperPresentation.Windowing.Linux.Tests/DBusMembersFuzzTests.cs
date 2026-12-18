// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of the D-Bus types one member at a time, over a private bus.</summary>
public sealed class DBusMembersFuzzTests
{
    /// <summary>The path the answering handler serves.</summary>
    private const string Path = "/org/hyperpresentation/members";

    /// <summary>The interface the calls name.</summary>
    private const string Interface = "org.hyperpresentation.Members";

    /// <summary>The longest generated text.</summary>
    private const int ShortText = 8;

    /// <summary>The error a handler refuses with.</summary>
    private const string Refused = "org.hyperpresentation.Refused";

    /// <summary>The longest wait for the bus.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>Gets text with no null character or quote.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf("a", " ", "é", "😀", "-").Array[1, ShortText].Select(string.Concat);

    /// <summary>Verifies a rule's text names each part it was made with, and no part it was not.</summary>
    [Test]
    public void ARule_NamesItsParts() =>
        Gen.Select(Texts.Null(), Texts.Null(), Texts.Null(), Texts.Null(), static (sender, path, face, member) => new DBusMatchRule(sender, path, face, member))
            .Sample(
                static rule =>
                {
                    var text = rule.Text();
                    return text.StartsWith("type='signal'", StringComparison.Ordinal)
                        && Names(text, "sender", rule.Sender) && Names(text, "path", rule.Path)
                        && Names(text, "interface", rule.Interface) && Names(text, "member", rule.Member);
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies a pending call ends with the failure or cancellation it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task APendingCall_EndsAsItIsTold()
    {
        await using var bus = await RequireBus();
        using var connection = await bus.ConnectAsync();

        await Gen.Select(Gen.UInt, Texts, static (serial, reason) => new Ending(serial, reason))
            .SampleAsync(
                async ending =>
                {
                    var failed = new DBusPendingCall(connection, ending.Serial);
                    failed.Fail(new(ending.Reason));
                    DBusPendingCall cancelled = new(connection, ending.Serial);
                    using var source = new CancellationTokenSource();
                    cancelled.StopWhen(source.Token);
                    await source.CancelAsync();
                    connection.Forget(ending.Serial);
                    return await Fails<IOException>(failed.Reply) && await Fails<OperationCanceledException>(cancelled.Reply);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies a call arrives as it was written, is refused by name, and its handler and request say what they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ACall_ArrivesAsWritten_AndIsRefusedByName()
    {
        await using var bus = await RequireBus();
        using var server = await bus.ConnectAsync();
        using var client = await bus.ConnectAsync();
        var sent = true;
        server.AddMethodHandler(
            Path,
            false,
            request =>
            {
                var message = request.Message;
                var again = new DBusRequest(server, message);
                var reader = message.GetBodyReader();
                var number = reader.ReadByte();
                var end = reader.ReadArrayStart(1);
                var bytes = new List<byte>();
                while (reader.HasNext(end))
                {
                    bytes.Add(reader.ReadByte());
                }

                var text = reader.ReadString();
                var signature = reader.ReadSignature();
                var variant = reader.ReadInt32();
                var sound = !request.ReplySent && !message.BigEndian && message.ErrorName is null && message.Flags == 0 && message.ReplySerial == 0 && message.Length > 0
                    && !request.IsIntrospection && again.IsIntrospection == request.IsIntrospection && signature == "i";
                request.ReplyError(Refused, $"{sound}|{number}|{string.Join(',', bytes)}|{text}|{variant}");
                sent &= request.ReplySent;
            });

        await Gen.Select(Gen.Byte, Gen.Byte.Array[0, ShortText], Texts, Gen.Int, static (number, bytes, text, variant) => new Written(number, bytes, text, variant))
            .SampleAsync(
                async written =>
                {
                    try
                    {
                        using var reply = await client.CallAsync(Call(server.UniqueName!, written), CancellationToken.None).WaitAsync(Wait);
                        return false;
                    }
                    catch (DBusErrorException refused)
                    {
                        return sent && refused.ErrorName == Refused
                            && refused.Message.Contains($"True|{written.Number}|{string.Join(',', written.Bytes)}|{written.Text}|{written.Variant}", StringComparison.Ordinal);
                    }
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies a handler record serves its path, and the paths under it only when told to.</summary>
    [Test]
    public void AHandler_ServesItsPaths() =>
        Gen.Select(Texts, Gen.Bool, static (name, below) => new Served(name, below))
            .Sample(
                static served =>
                {
                    Action<DBusRequest> handle = static _ => { };
                    var handler = new DBusMethodHandler(Path, served.Below, handle);
                    return handler.Path == Path && handler.ChildPaths == served.Below && handler.Handle == handle
                        && handler.Serves(Path) && handler.Serves($"{Path}/{served.Name}") == served.Below;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies an outgoing message holds the bytes it was made over.</summary>
    [Test]
    public void AnOutgoingMessage_HoldsItsBytes() =>
        Gen.Byte.Array[0, ShortText].Sample(
            static bytes =>
            {
                var buffer = ArrayPool<byte>.Shared.Rent(ShortText);
                bytes.CopyTo(buffer, 0);
                using var message = new DBusOutgoingMessage(buffer, bytes.Length);
                return message.Length == bytes.Length && message.Bytes.Span.SequenceEqual(bytes);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies a subscription keeps its rule, is told why it ended, and can be taken off more than once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ASubscription_KeepsItsRule_AndHearsItsEnd()
    {
        await using var bus = await RequireBus();
        using var connection = await bus.ConnectAsync();

        await Texts.SampleAsync(
            async reason =>
            {
                var rule = new DBusMatchRule(null, null, Interface, null);
                Exception? ended = null;
                var subscription = await connection.SubscribeAsync(rule, static _ => { }, error => ended = error, CancellationToken.None).WaitAsync(Wait);
                var failure = new IOException(reason);
                subscription.End(failure);
                connection.Unsubscribe(subscription);
                connection.Unsubscribe(subscription);
                return subscription.Rule == rule && ended == failure;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Verifies a socket signs in, sends and receives, and receives nothing more once it is aborted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ASocket_SignsInAndTalks_UntilAborted()
    {
        await using var bus = await RequireBus();

        await Gen.Select(Gen.UInt[1, uint.MaxValue], Gen.Bool, static (serial, abort) => new Session(serial, abort))
            .SampleAsync(
                async session =>
                {
                    using var limit = new CancellationTokenSource(Wait);
                    using var socket = await DBusSocket.ConnectAsync(bus.Address, limit.Token);
                    await socket.SignInAsync(limit.Token);
                    using var hello = Hello();
                    hello.SetSerial(session.Serial);
                    await socket.SendAsync(hello.Bytes, limit.Token);
                    using var reply = await socket.ReceiveAsync(limit.Token);
                    if (session.Abort)
                    {
                        socket.Abort();

                        // What was already read is still handed out, so only sending shows the socket is gone.
                        return reply?.ReplySerial == session.Serial && await Fails<ObjectDisposedException>(socket.SendAsync(hello.Bytes, limit.Token));
                    }

                    return reply?.ReplySerial == session.Serial;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Tells whether a rule's text carries a part exactly when the part is set.</summary>
    /// <param name="text">The text.</param>
    /// <param name="key">The part's name.</param>
    /// <param name="value">The part.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Names(string text, string key, string? value) =>
        value is null ? !text.Contains($",{key}='", StringComparison.Ordinal) : text.Contains($",{key}='{value}'", StringComparison.Ordinal);

    /// <summary>Writes the greeting a connection opens with.</summary>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Hello()
    {
        using var writer = DBusMessageWriter.MethodCall(DBusProtocol.BusName, DBusProtocol.BusPath, DBusProtocol.BusInterface, "Hello", null);
        return writer.CreateMessage();
    }

    /// <summary>Writes a call with one of each kind of value.</summary>
    /// <param name="destination">Who it goes to.</param>
    /// <param name="written">The values.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Call(string destination, Written written)
    {
        using var writer = DBusMessageWriter.MethodCall(destination, Path, Interface, "Take", "yaysv");
        writer.WriteByte(written.Number);
        var start = writer.WriteArrayStart(1);
        foreach (var value in written.Bytes)
        {
            writer.WriteByte(value);
        }

        writer.WriteArrayEnd(start);
        writer.WriteString(Encoding.UTF8.GetBytes(written.Text));
        writer.WriteVariantInt32(written.Variant);
        return writer.CreateMessage();
    }

    /// <summary>Tells whether a task fails with a kind of exception.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    /// <param name="task">The task.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static async Task<bool> Fails<T>(Task task)
        where T : Exception
    {
        try
        {
            await task.WaitAsync(Wait);
            return false;
        }
        catch (T)
        {
            return true;
        }
    }

    /// <summary>Starts a private bus, or skips the test where none can run.</summary>
    /// <returns>The bus.</returns>
    private static async Task<PrivateBus> RequireBus()
    {
        var bus = await PrivateBus.TryStartAsync();
        if (bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
        }

        return bus!;
    }

    /// <summary>How a call ends.</summary>
    /// <param name="Serial">Its serial.</param>
    /// <param name="Reason">Why.</param>
    private sealed record Ending(uint Serial, string Reason);

    /// <summary>What a call carries.</summary>
    /// <param name="Number">A byte.</param>
    /// <param name="Bytes">An array of bytes.</param>
    /// <param name="Text">A text.</param>
    /// <param name="Variant">A number in a variant.</param>
    private sealed record Written(byte Number, byte[] Bytes, string Text, int Variant);

    /// <summary>A handler's reach.</summary>
    /// <param name="Name">A path below it.</param>
    /// <param name="Below">Whether it serves paths below.</param>
    private sealed record Served(string Name, bool Below);

    /// <summary>A socket session.</summary>
    /// <param name="Serial">The serial of the greeting.</param>
    /// <param name="Abort">Whether the socket is aborted after it.</param>
    private sealed record Session(uint Serial, bool Abort);
}
