// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Windowing.Tests.Accessibility;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Runs the D-Bus client against a real private <c>dbus-daemon</c>: serving calls, receiving signals and closing.</summary>
/// <param name="fixture">The private bus the tests share.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
public sealed class DBusConnectionBusTests(AccessibilityBusFixture fixture)
{
    /// <summary>Why a test is skipped without a daemon.</summary>
    private const string NoDaemon = "dbus-daemon is not installed.";

    /// <summary>The interface the tests' objects answer on.</summary>
    private const string TestInterface = "org.example.Test";

    /// <summary>An address no bus listens at.</summary>
    private const string NoBus = "unix:path=/nonexistent/hyperpresentation-closed.sock";

    /// <summary>The longest a test waits.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Verifies how calls are served: by the handler of their path, with an error when none serves it or the handler throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calls_AreServedOrAnsweredWithAnError()
    {
        var bus = RequireBus();
        using var server = await bus.ConnectAsync();
        using var client = await bus.ConnectAsync();
        server.AddMethodHandler("/other", false, static request => request.ReplyUnknownMethod());
        server.AddMethodHandler("/answers", false, static request => Answer(request, "yes"));
        server.AddMethodHandler("/throws", false, static _ => throw new InvalidOperationException("broken"));
        server.AddMethodHandler("/answers_then_throws", false, static request =>
        {
            Answer(request, "first");
            throw new InvalidOperationException("after");
        });
        var target = new AtSpiCallTarget(client, server.UniqueName!);

        var answered = await AtSpiCalls.CallAsync(target, "/answers", TestInterface, "Ask", null, null, AtSpiReplies.ReadString);
        var first = await AtSpiCalls.CallAsync(target, "/answers_then_throws", TestInterface, "Ask", null, null, AtSpiReplies.ReadString);
        var broken = await Assert.That(async () => await AtSpiCalls.CallAsync(target, "/throws", TestInterface, "Ask", null, null, AtSpiReplies.ReadString)).Throws<DBusErrorException>();
        var missing = await Assert.That(async () => await AtSpiCalls.CallAsync(target, "/nobody", TestInterface, "Ask", null, null, AtSpiReplies.ReadString)).Throws<DBusErrorException>();

        await Assert.That(answered).IsEqualTo("yes");
        await Assert.That(first).IsEqualTo("first");
        await Assert.That(broken!.ErrorName).IsEqualTo(DBusProtocol.FailedError);
        await Assert.That(broken.Message).IsEqualTo("broken");
        await Assert.That(missing!.ErrorName).IsEqualTo(DBusProtocol.UnknownObjectError);
    }

    /// <summary>Verifies that a receiver that throws ends its own subscription with the failure, and the connection carries on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscription_ReceiverThrows_EndsIt()
    {
        var bus = RequireBus();
        using var sender = await bus.ConnectAsync();
        using var listener = await bus.ConnectAsync();
        var ended = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var heard = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var throwing = await listener.SubscribeAsync(
            new(sender.UniqueName, null, TestInterface, "Bad"),
            static _ => throw new InvalidDataException("unreadable"),
            reason => ended.TrySetResult(reason),
            CancellationToken.None);
        using var working = await listener.SubscribeAsync(
            new(sender.UniqueName, null, TestInterface, "Good"),
            message => heard.TrySetResult(message.Member),
            static _ => { },
            CancellationToken.None);

        _ = sender.TrySend(Signal("Bad"));
        var reason = await ended.Task.WaitAsync(Timeout);
        throwing.Dispose();
        throwing.Dispose();
        _ = sender.TrySend(Signal("Good"));

        await Assert.That(reason).IsTypeOf<InvalidDataException>();
        await Assert.That(await heard.Task.WaitAsync(Timeout)).IsEqualTo("Good");
    }

    /// <summary>Verifies that a rule the bus refuses fails the subscription with the bus's error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subscription_RefusedRule_Fails()
    {
        var bus = RequireBus();
        using var listener = await bus.ConnectAsync();

        await Assert.That(async () => await listener.SubscribeAsync(new(null, "not a path", null, null), static _ => { }, static _ => { }, CancellationToken.None))
            .Throws<DBusErrorException>();
    }

    /// <summary>Verifies that closing a connection fails the calls waiting for a reply.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_FailsTheCallsWaiting()
    {
        var bus = RequireBus();
        using var server = await bus.ConnectAsync();
        var client = await bus.ConnectAsync();
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        server.AddMethodHandler("/silent", false, _ => arrived.TrySetResult());

        var waiting = AtSpiCalls.CallAsync(new(client, server.UniqueName!), "/silent", TestInterface, "Ask", null, null, AtSpiReplies.ReadString);
        await arrived.Task.WaitAsync(Timeout);

        // Closing it while the call waits is what the test is about, so it is not left to a using.
        client.Dispose();

        await Assert.That(async () => await waiting).Throws<IOException>();
    }

    /// <summary>Verifies that a closed connection refuses calls, subscriptions and messages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Closed_RefusesEverything()
    {
        var closed = new DBusConnection(NoBus);
        closed.Dispose();
        closed.Dispose();

        await Assert.That(async () => await closed.CallAsync(Signal("Call"), CancellationToken.None)).Throws<IOException>();
        await Assert.That(async () => await closed.SubscribeAsync(new(null, null, null, null), static _ => { }, static _ => { }, CancellationToken.None)).Throws<IOException>();
        await Assert.That(closed.TrySend(Signal("Send"))).IsFalse();
    }

    /// <summary>Answers a call with a string.</summary>
    /// <param name="request">The call.</param>
    /// <param name="text">The string.</param>
    private static void Answer(DBusRequest request, string text)
    {
        using var writer = request.CreateReplyWriter(DBusProtocol.StringSignature);
        writer.WriteString(text);
        request.Reply(writer.CreateMessage());
    }

    /// <summary>Writes a signal with no arguments.</summary>
    /// <param name="member">The signal's name.</param>
    /// <returns>The signal.</returns>
    private static DBusOutgoingMessage Signal(string member)
    {
        using var writer = DBusMessageWriter.Signal("/events", TestInterface, member, null);
        return writer.CreateMessage();
    }

    /// <summary>Gets the private bus, or skips the test when there is no daemon.</summary>
    /// <returns>The bus.</returns>
    private PrivateBus RequireBus()
    {
        if (fixture.Bus is null)
        {
            Skip.Test(NoDaemon);
        }

        return fixture.Bus!;
    }
}
