// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Starts the AT-SPI server on private buses that lack parts of the desktop's accessibility service, and follows a tree through it.</summary>
/// <param name="fixture">The private bus shared by the tests of this class.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
[NotInParallel]
public sealed class AtSpiServerTests(AccessibilityBusFixture fixture)
{
    /// <summary>An address nothing listens on.</summary>
    private const string DeadAddress = "unix:path=/nonexistent/hyperpresentation-test.sock";

    /// <summary>Verifies that the server is not started when the session has no accessibility service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_WithoutAnAccessibilityService_GivesNothing()
    {
        RequireBus();

        var server = await LinuxAccessibility.Start(new ScriptedAccessibleTree()).ToTask();

        await Assert.That(server).IsNull();
    }

    /// <summary>Verifies that assistive technology counts as off when the session has no accessibility service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AssistiveTechnology_IsOffWithoutAnAccessibilityService()
    {
        RequireBus();

        await Assert.That(await LinuxAccessibility.IsAssistiveTechnologyEnabled().ToTask()).IsFalse();
    }

    /// <summary>Verifies that the server is not started when the accessibility bus cannot be reached or has no address.</summary>
    /// <param name="address">The address the service hands out.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DeadAddress)]
    [Arguments("")]
    public async Task Start_WithAnAddressThatCannotBeUsed_GivesNothing(string address)
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true, address);

        var server = await LinuxAccessibility.Start(new ScriptedAccessibleTree()).ToTask();

        await Assert.That(server).IsNull();
    }

    /// <summary>Verifies that nothing starts and assistive technology counts as off when the session bus cannot be reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_WithoutASessionBus_GivesNothing()
    {
        using var scope = new SessionBusAddressScope(DeadAddress);

        var server = await LinuxAccessibility.Start(new ScriptedAccessibleTree()).ToTask();
        var enabled = await LinuxAccessibility.IsAssistiveTechnologyEnabled().ToTask();

        await Assert.That(server).IsNull();
        await Assert.That(enabled).IsFalse();
    }

    /// <summary>Verifies that the server announces the changes a tree publishes, and stops when it is disposed twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Server_AnnouncesTheChangesOfTheTree()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        using var registry = await fixture.StartRegistryAsync();
        var tree = new ScriptedAccessibleTree();
        using var listener = await fixture.Bus!.ConnectAsync();
        var signals = await AtSpiSignalListener.StartAsync(listener, new() { Type = MessageType.Signal, Interface = AtSpiNames.ObjectEventInterface });
        var server = await LinuxAccessibility.Start(tree).ToTask();

        tree.Publish(new(AccessibleChangeKind.Announcement, ScriptedAccessibleTree.WindowId, null, null) { Message = "Hello" });
        var heard = await signals.NextAsync(AtSpiNames.AnnouncementSignal);
        server!.Dispose();
        server.Dispose();

        await Assert.That(heard.Text).IsEqualTo("Hello");
        await Assert.That(heard.Path).IsEqualTo(ScriptedAccessibleTree.WindowPath);
    }

    /// <summary>Verifies that a connection to the accessibility bus that fails gives no server and logs why.</summary>
    /// <param name="io">Whether the failure is an I/O error rather than a D-Bus connection error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CarryOnUnconnected_FailedConnection_GivesNothing(bool io)
    {
        var logger = new RecordingLogger();
        using var bus = new DBusConnection(DeadAddress);
        Exception failure = io ? new IOException("lost") : new DBusConnectionException("refused");

        var server = await AtSpiServer.CarryOnUnconnected(Signal.Throw<AtSpiServer?>(failure), bus, logger).ToTask();

        await Assert.That(server).IsNull();
        await Assert.That(logger.Entries.Single().Exception).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies that each way the registry can refuse, time out or lose the bus counts as not accepted yet.</summary>
    /// <param name="kind">Which failure: a refusal, a lost connection, a time-out or an I/O error.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("refused")]
    [Arguments("lost")]
    [Arguments("timeout")]
    [Arguments("io")]
    public async Task CarryOnRefused_EachFailure_IsNotAcceptedYet(string kind)
    {
        var logger = new RecordingLogger();
        Exception failure = kind switch
        {
            "refused" => new DBusErrorReplyException("org.a11y.Refused", "no"),
            "lost" => new DBusConnectionException("lost"),
            "timeout" => new TimeoutException(),
            _ => new IOException("lost"),
        };

        var accepted = await AtSpiServer.CarryOnRefused(Signal.Throw<bool>(failure), logger).ToTask();

        await Assert.That(accepted).IsFalse();
        await Assert.That(logger.Entries.Single().Exception).IsSameReferenceAs(failure);
    }

    /// <summary>
    /// Verifies that attempts that end in acceptance report nothing, and that a failure the attempts do not carry on from ends them
    /// and is reported.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_RunsAttemptsUntilAcceptedAndReportsAFailure()
    {
        var logger = new RecordingLogger();
        var failure = new InvalidOperationException("the bus closed");
        using (AtSpiServer.Attach([Signal.Return(false), Signal.Return(true)], logger))
        {
            await Assert.That(logger.Entries).IsEmpty();
        }

        using (AtSpiServer.Attach([Signal.Return(false), Signal.Throw<bool>(failure)], logger))
        {
            await Assert.That(logger.Entries.Single().Exception).IsSameReferenceAs(failure);
        }
    }

    /// <summary>Skips the test when there is no D-Bus daemon to run it on.</summary>
    private void RequireBus()
    {
        if (fixture.Bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
        }
    }
}
