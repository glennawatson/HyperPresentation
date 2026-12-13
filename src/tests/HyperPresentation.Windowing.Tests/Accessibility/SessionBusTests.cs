// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Connects to the session bus at an address.</summary>
/// <param name="fixture">The private bus the tests share.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
public sealed class SessionBusTests(AccessibilityBusFixture fixture)
{
    /// <summary>An address where no bus listens.</summary>
    private const string DeadAddress = "unix:path=/nonexistent/hyperpresentation-session.sock";

    /// <summary>Verifies that no address gives no connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_WithoutAnAddress_GivesNothing() =>
        await Assert.That(await SessionBus.TryConnect(null).ToTask()).IsNull();

    /// <summary>Verifies that an address where no bus listens gives no connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_NoBusThere_GivesNothing() =>
        await Assert.That(await SessionBus.TryConnect(DeadAddress).ToTask()).IsNull();

    /// <summary>Verifies that a bus that is there gives a connection with a unique name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_BusThere_GivesAConnection()
    {
        if (fixture.Bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
        }

        using var connection = await SessionBus.TryConnect(fixture.Bus!.Address).ToTask();

        await Assert.That(connection).IsNotNull();
        await Assert.That(connection!.UniqueName).StartsWith(":");
    }
}
