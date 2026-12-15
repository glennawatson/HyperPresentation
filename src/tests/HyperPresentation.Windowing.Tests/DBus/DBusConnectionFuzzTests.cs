// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using CsCheck;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>
/// Connects to a bus that signs in any way, answers any way, sends any messages, damaged or not, and hangs up at any point. Every
/// call ends with its reply or a failure, every subscription learns of the end, and nothing else is thrown.
/// </summary>
public sealed class DBusConnectionFuzzTests
{
    /// <summary>The most messages the bus sends.</summary>
    private const int MostMessages = 8;

    /// <summary>The longest line, payload or damaged run generated.</summary>
    private const int Long = 20_000;

    /// <summary>The longest text generated.</summary>
    private const int MostText = 12;

    /// <summary>The interface the signals and calls use.</summary>
    private const string Interface = "org.example.Fuzz";

    /// <summary>The path the client serves.</summary>
    private const string Served = "/org/example";

    /// <summary>The member the signals and calls use.</summary>
    private const string Member = "Changed";

    /// <summary>How the bus answers the sign in.</summary>
    private enum SignIn
    {
        /// <summary>Accepts at once.</summary>
        Accept = 0,

        /// <summary>Asks for data, then accepts.</summary>
        AskThenAccept = 1,

        /// <summary>Accepts with a long line.</summary>
        LongAccept = 2,

        /// <summary>Turns the client away.</summary>
        Refuse = 3,

        /// <summary>Sends a line that never ends.</summary>
        Endless = 4,

        /// <summary>Hangs up.</summary>
        HangUp = 5,

        /// <summary>Asks for data, but hears no more.</summary>
        AskThenStopListening = 6,
    }

    /// <summary>What the bus sends once the client is in.</summary>
    private enum Kind
    {
        /// <summary>A signal.</summary>
        Signal = 0,

        /// <summary>A call to the client.</summary>
        Call = 1,

        /// <summary>A reply to a call that is waiting.</summary>
        Reply = 2,

        /// <summary>An error reply to a call that is waiting.</summary>
        Error = 3,

        /// <summary>A message with bytes changed.</summary>
        Damaged = 4,

        /// <summary>A message cut short.</summary>
        Cut = 5,

        /// <summary>A message of another type, such as an error without a name.</summary>
        Retyped = 6,
    }

    /// <summary>Gets one message from the bus.</summary>
    private static Gen<Sent> Messages { get; } = Gen.Select(
        Gen.Enum<Kind>(),
        Gen.Int[0, Long],
        Gen.Int[0, Long],
        Gen.String[Gen.Char["ab/.:é"], 0, MostText],
        Gen.Byte,
        static (kind, way, at, text, value) => new Sent(kind, way, at, text, value));

    /// <summary>Verifies any conversation with a bus ends every call and subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyConversation_EndsEveryCall()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Unix socket buses are on Linux.");
        }

        var checkedCases = 0;
        await Gen.Select(
            Gen.Enum<SignIn>(),
            Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Int[0, 1 + 1], Gen.Bool, Gen.Int[0, MostMessages]),
            Messages.Array[0, MostMessages])
            .SampleAsync(
                async (signIn, choices, messages) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    await using var bus = FakeBus.Start();
                    var connection = new DBusConnection($"tcp:host=localhost;unix:path=/nonexistent/bus;{bus.Address}");
                    var (hello, subscribe, shutReceive, early) = choices;
                    if (early == 0)
                    {
                        connection.Dispose();
                    }

                    if (early == 1)
                    {
                        // A connection given up on before it is made never reaches the bus.
                        using var given = new CancellationTokenSource();
                        await given.CancelAsync();
                        var abandoned = !await Succeeds(connection.ConnectAsync(given.Token));
                        connection.Dispose();
                        return abandoned;
                    }

                    var connecting = connection.ConnectAsync(bus.Token);
                    var serverHello = await Greet(bus, signIn, hello);
                    if (!serverHello || !await Succeeds(connecting))
                    {
                        bus.Client?.Dispose();
                        var failed = !await Succeeds(connecting);
                        connection.Dispose();
                        return failed;
                    }

                    return await Converse(bus, connection, subscribe, shutReceive, messages);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Signs the client in and answers its greeting.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="signIn">How the sign in is answered.</param>
    /// <param name="hello">How the greeting is answered.</param>
    /// <returns>Whether the client can have signed in.</returns>
    private static async Task<bool> Greet(FakeBus bus, SignIn signIn, int hello)
    {
        await bus.AcceptAsync();
        try
        {
            _ = await bus.ReadSignInAsync();
            if (!await Accept(bus, signIn))
            {
                return false;
            }

            _ = await bus.ReadLineAsync();
            using var call = await bus.ReceiveAsync();
            await Answer(bus, call, hello);
            return hello == 0;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>Answers the sign in.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="signIn">How.</param>
    /// <returns>Whether the client was accepted.</returns>
    private static async Task<bool> Accept(FakeBus bus, SignIn signIn)
    {
        switch (signIn)
        {
            case SignIn.Accept:
            {
                await bus.SendTextAsync("OK 1234\r\n");
                return true;
            }

            case SignIn.AskThenAccept:
            {
                await bus.SendTextAsync("DATA\r\n");
                _ = await bus.ReadLineAsync();
                await bus.SendTextAsync("OK 1234\r\n");
                return true;
            }

            case SignIn.LongAccept:
            {
                await bus.SendTextAsync($"OK {Filler(Long >> (1 + 1))}\r\n");
                return true;
            }

            case SignIn.AskThenStopListening:
            {
                // The client's answer then fails to send.
                bus.Client!.Shutdown(SocketShutdown.Receive);
                await bus.SendTextAsync("DATA\r\n");
                return false;
            }

            case SignIn.Refuse:
            {
                await bus.SendTextAsync("REJECTED\r\n");
                break;
            }

            case SignIn.Endless:
            {
                await bus.SendTextAsync(Filler(Long));
                break;
            }

            default:
            {
                break;
            }
        }

        bus.Client!.Shutdown(SocketShutdown.Send);
        return false;
    }

    /// <summary>Answers a call with a reply, an error, a reply of the wrong shape, or nothing and a hang up.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="call">The call.</param>
    /// <param name="way">How.</param>
    /// <returns>A task.</returns>
    private static async Task Answer(FakeBus bus, DBusMessage call, int way)
    {
        switch (way)
        {
            case 0:
            {
                await bus.ReplyAsync(call, FakeBus.ClientName);
                break;
            }

            case 1:
            {
                await bus.SendAsync(ErrorBytes(call, bus.NextSerial()));
                break;
            }

            case 1 + 1:
            {
                await bus.ReplyAsync(call, null);
                break;
            }

            default:
            {
                bus.Client!.Shutdown(SocketShutdown.Send);
                break;
            }
        }
    }

    /// <summary>Builds the bytes of an error reply.</summary>
    /// <param name="call">The call answered.</param>
    /// <param name="serial">The reply's serial.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ErrorBytes(DBusMessage call, uint serial)
    {
        using var error = DBusMessageWriter.Error(call, "org.example.Error", "no");
        return WireMessages.Bytes(error.CreateMessage(), serial);
    }

    /// <summary>Uses the connection while the bus sends its messages and hangs up, and checks that everything ends.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="connection">The connection.</param>
    /// <param name="subscribe">How the subscription is answered.</param>
    /// <param name="shutReceive">Whether the bus stops listening, so the client's sends fail.</param>
    /// <param name="messages">What the bus sends.</param>
    /// <returns>Whether everything ended.</returns>
    private static async Task<bool> Converse(FakeBus bus, DBusConnection connection, int subscribe, bool shutReceive, Sent[] messages)
    {
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.AddMethodHandler(Served, true, Handle);
        var subscribing = connection.SubscribeAsync(
            new(null, null, Interface, null),
            static signal =>
            {
                if (signal.Member.Length == 0 || signal.Signature.Length == 0)
                {
                    throw new InvalidOperationException("The receiver cannot use the signal.");
                }
            },
            _ => ended.TrySetResult(),
            bus.Token);
        using (var match = await bus.ReceiveAsync())
        {
            await Answer(bus, match, subscribe);
        }

        var subscribed = await Succeeds(subscribing) && !await Left(bus, subscribing, shutReceive);
        var first = connection.CallAsync(Call(), bus.Token);
        using var cancelled = new CancellationTokenSource();
        var second = connection.CallAsync(Call(), cancelled.Token);
        var waiting = subscribe == 1 + 1 + 1 ? null : await bus.ReceiveAsync();
        if (shutReceive)
        {
            bus.Client!.Shutdown(SocketShutdown.Receive);
        }

        await SendAll(bus, waiting, cancelled, messages);

        // A send the bus no longer hears fails and closes the connection; the hang up ends it otherwise.
        _ = connection.TrySend(Call());
        bus.Client!.Shutdown(SocketShutdown.Send);
        _ = await Succeeds(first);
        await cancelled.CancelAsync();
        _ = await Succeeds(second);
        waiting?.Dispose();
        if (subscribed)
        {
            await ended.Task.WaitAsync(bus.Token);
            var subscription = await subscribing;
            subscription.Dispose();
            subscription.Dispose();
        }

        var after = !await Succeeds(connection.CallAsync(Call(), bus.Token));
        var none = !await Succeeds(connection.SubscribeAsync(new(null, null, Interface, Member), static _ => { }, static _ => { }, bus.Token));
        _ = connection.TrySend(Call());
        connection.Dispose();
        return after && none;
    }

    /// <summary>Leaves a subscription before the bus has said goodbye, when asked to.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="subscribing">The subscription.</param>
    /// <param name="leave">Whether to leave.</param>
    /// <returns>Whether it was left.</returns>
    private static async Task<bool> Left(FakeBus bus, Task<DBusSignalSubscription> subscribing, bool leave)
    {
        if (!leave)
        {
            return false;
        }

        var subscription = await subscribing;
        subscription.Dispose();
        using var removal = await bus.ReceiveAsync();
        return true;
    }

    /// <summary>Sends the bus's messages, giving up on one call partway, until the client can be sent no more.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="waiting">A call of the client's waiting for its reply.</param>
    /// <param name="cancelled">Gives up on a call.</param>
    /// <param name="messages">What the bus sends.</param>
    /// <returns>A task.</returns>
    private static async Task SendAll(FakeBus bus, DBusMessage? waiting, CancellationTokenSource cancelled, Sent[] messages)
    {
        foreach (var message in messages)
        {
            if (message.Way % MostMessages == 0)
            {
                await cancelled.CancelAsync();
            }

            if (!await Send(bus, waiting, message))
            {
                break;
            }
        }
    }

    /// <summary>Serves the client's object: replies, fails or stays silent as the call's body says.</summary>
    /// <param name="request">The call.</param>
    /// <exception cref="InvalidOperationException">The call carries a body, which the object cannot read.</exception>
    private static void Handle(DBusRequest request)
    {
        if (request.Message.Member == Member)
        {
            using var reply = request.CreateReplyWriter(null);
            request.Reply(reply.CreateMessage());
            return;
        }

        if (request.Message.Signature.Length > 0)
        {
            throw new InvalidOperationException("The handler cannot read the call.");
        }
    }

    /// <summary>Writes a call the client makes.</summary>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Call()
    {
        using var writer = DBusMessageWriter.MethodCall("org.example", Served, Interface, Member, null);
        return writer.CreateMessage();
    }

    /// <summary>Sends one message.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="waiting">A call of the client's waiting for its reply.</param>
    /// <param name="sent">The message.</param>
    /// <returns><see langword="false"/> once nothing more can be sent.</returns>
    private static async Task<bool> Send(FakeBus bus, DBusMessage? waiting, Sent sent)
    {
        try
        {
            var bytes = Bytes(bus, waiting, sent);
            if (sent.Kind == Kind.Damaged)
            {
                bytes[sent.At % bytes.Length] = sent.Value;
            }

            if (sent.Kind == Kind.Retyped)
            {
                bytes[1] = (byte)(sent.Value % MostMessages);
            }

            if (sent.Kind == Kind.Cut)
            {
                await bus.SendAsync(bytes[..(1 + (sent.At % (bytes.Length - 1)))]);
                return false;
            }

            await bus.SendAsync(bytes);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>Writes the bytes of a reply or an error to a waiting call.</summary>
    /// <param name="waiting">The call.</param>
    /// <param name="sent">The message.</param>
    /// <param name="signature">The reply's signature.</param>
    /// <param name="serial">The message's serial.</param>
    /// <returns>The bytes.</returns>
    private static byte[] AnswerBytes(DBusMessage waiting, Sent sent, string? signature, uint serial)
    {
        using var answer = sent.Kind == Kind.Reply
            ? DBusMessageWriter.Reply(waiting, signature)
            : DBusMessageWriter.Error(waiting, "org.example.Error", sent.Text);
        if (sent.Kind == Kind.Reply && signature is not null)
        {
            answer.WriteString(sent.Text);
        }

        return WireMessages.Bytes(answer.CreateMessage(), serial);
    }

    /// <summary>Starts a call to the client or a signal, to its object or elsewhere.</summary>
    /// <param name="sent">The message.</param>
    /// <param name="signature">The body's signature.</param>
    /// <returns>The writer.</returns>
    private static DBusMessageWriter Unasked(Sent sent, string? signature)
    {
        var member = sent.Way % (1 + 1) == 0 ? Member : "Other";
        var path = sent.At % (1 + 1) == 0 ? Served : $"{Served}/{Uri.EscapeDataString(sent.Text).Replace("%", "_", StringComparison.Ordinal)}a";
        return sent.Kind == Kind.Call
            ? DBusMessageWriter.MethodCall(FakeBus.ClientName, sent.Way % (1 + 1 + 1) == 0 ? "/elsewhere" : path, Interface, member, signature)
            : DBusMessageWriter.Signal(path, Interface, member, signature);
    }

    /// <summary>Writes a message's bytes.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="waiting">A call of the client's waiting for its reply.</param>
    /// <param name="sent">The message.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bytes(FakeBus bus, DBusMessage? waiting, Sent sent)
    {
        var serial = bus.NextSerial();
        var signature = sent.At % (1 + 1 + 1) == 0 ? null : DBusProtocol.StringSignature;
        if (waiting is not null && sent.Kind is Kind.Reply or Kind.Error)
        {
            return AnswerBytes(waiting, sent, signature, serial);
        }

        using var writer = Unasked(sent, signature);
        if (signature is not null)
        {
            // A long body takes the client past what it reads at once.
            writer.WriteString(sent.Way % MostMessages == 0 ? Filler(sent.At) : sent.Text);
        }

        return WireMessages.Bytes(writer.CreateMessage(), serial);
    }

    /// <summary>Makes a line or a payload of a length.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The text.</returns>
    private static string Filler(int length) => new('a', length);

    /// <summary>Waits for a task to end.</summary>
    /// <param name="task">The task.</param>
    /// <returns>Whether it ended without a failure of the bus.</returns>
    private static async Task<bool> Succeeds(Task task)
    {
        try
        {
            await task;
            return true;
        }
        catch (Exception ex) when (ex is IOException or DBusErrorException or OperationCanceledException or InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>One message from the bus.</summary>
    /// <param name="Kind">What it is.</param>
    /// <param name="Way">Chooses how.</param>
    /// <param name="At">Where it is damaged or cut.</param>
    /// <param name="Text">The text it carries.</param>
    /// <param name="Value">The byte damage writes.</param>
    private sealed record Sent(Kind Kind, int Way, int At, string Text, byte Value);
}
