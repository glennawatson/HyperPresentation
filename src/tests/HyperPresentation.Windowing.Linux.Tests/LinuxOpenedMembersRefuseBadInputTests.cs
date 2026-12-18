// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that the Linux platform members that are public refuse null and out of range arguments with the right exception.</summary>
public sealed class LinuxOpenedMembersRefuseBadInputTests
{
    /// <summary>An address no bus listens at.</summary>
    private const string NoBus = "unix:path=/nonexistent/hyperpresentation-guards.sock";

    /// <summary>A buffer size that holds a whole header.</summary>
    private const int HeaderSized = 32;

    /// <summary>A message length too short to hold a serial.</summary>
    private const int TooShortForSerial = 4;

    /// <summary>A serial for a waiting call.</summary>
    private const uint SomeSerial = 3;

    /// <summary>The descriptor a test passes that no call will use.</summary>
    private const int NoDescriptor = -1;

    /// <summary>Verifies an outgoing message refuses a missing buffer and a length the buffer cannot hold.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutgoingMessage_RefusesABadBufferOrLength()
    {
        await Assert.That(static () => new DBusOutgoingMessage(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DBusOutgoingMessage(new byte[HeaderSized], -1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new DBusOutgoingMessage(new byte[HeaderSized], HeaderSized + 1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies a message too short to hold a serial, or already disposed, refuses to be given one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutgoingMessage_RefusesASerialItCannotHold()
    {
        using var shortMessage = new DBusOutgoingMessage(new byte[HeaderSized], TooShortForSerial);
        var disposed = new DBusOutgoingMessage(new byte[HeaderSized], HeaderSized);
        disposed.Dispose();

        await Assert.That(() => shortMessage.SetSerial(1)).Throws<InvalidOperationException>();
        await Assert.That(() => disposed.SetSerial(1)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a pending call, a request and a subscription refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CallRequestAndSubscription_RefuseMissingArguments()
    {
        using var connection = new DBusConnection(NoBus);
        var rule = new DBusMatchRule(null, null, null, null);
        var pending = new DBusPendingCall(connection, SomeSerial);
        var subscription = new DBusSignalSubscription(connection, rule, static _ => { }, static _ => { });

        await Assert.That(static () => new DBusPendingCall(null!, SomeSerial)).Throws<ArgumentNullException>();
        await Assert.That(() => pending.Complete(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => pending.Fail(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DBusRequest(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new DBusRequest(connection, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new DBusSignalSubscription(null!, rule, static _ => { }, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(() => new DBusSignalSubscription(connection, null!, static _ => { }, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(() => new DBusSignalSubscription(connection, rule, null!, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(() => new DBusSignalSubscription(connection, rule, static _ => { }, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => subscription.Deliver(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => subscription.End(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => connection.Unsubscribe(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the AT-SPI helpers refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AtSpiHelpers_RefuseMissingArguments()
    {
        using var connection = new DBusConnection(NoBus);

        await Assert.That(static () => AtSpiTextMethods.HasSelection(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => AtSpiServer.Attempts(null!, NullLogger.Instance)).Throws<ArgumentNullException>();
        await Assert.That(() => AtSpiServer.Attempts(connection, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies reading an X error refuses bytes shorter than an error event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11ErrorHandler_Read_RefusesShortBytes() =>
        await Assert.That(static () => X11ErrorHandler.Read(new byte[X11ErrorHandler.ErrorEventSize - 1])).Throws<ArgumentOutOfRangeException>();

    /// <summary>Verifies the Wayland socket transfers refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaylandTransfers_RefuseMissingArguments()
    {
        await Assert.That(static () => WaylandTransfers.Receive(NoDescriptor, [], null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => WaylandTransfers.Send(null!, [], NoDescriptor)).Throws<ArgumentNullException>();
    }
}
