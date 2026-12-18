// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Starts the real AT-SPI server on a private bus that has a fake accessibility service, as a desktop would have.</summary>
/// <param name="fixture">The private bus shared by the tests of this class.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
public sealed class AtSpiRegistrationTests(AccessibilityBusFixture fixture)
{
    /// <summary>How long a test waits for the server to attach to the registry.</summary>
    private static readonly TimeSpan AttachTimeout = TimeSpan.FromSeconds(30);

    /// <summary>How often a test checks whether the server's first attempt has been refused.</summary>
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(20);

    /// <summary>Verifies that the app finds out that assistive technology is on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AssistiveTechnology_IsDetected()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);

        await Assert.That(await LinuxAccessibility.IsAssistiveTechnologyEnabled().ToTask()).IsTrue();
    }

    /// <summary>Verifies that the app finds out that assistive technology is off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AssistiveTechnology_IsOffWhenTheSwitchIsOff()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(false);

        await Assert.That(await LinuxAccessibility.IsAssistiveTechnologyEnabled().ToTask()).IsFalse();
    }

    /// <summary>Verifies that the server connects to the accessibility bus and attaches itself to the registry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Server_AttachesToTheRegistry()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        using var registry = await fixture.StartRegistryAsync();
        using var server = await LinuxAccessibility.Start(new FakeAccessibleTree()).ToTask();

        await Assert.That(server).IsNotNull();
        await Assert.That((await registry.Service.Embedded.WaitAsync(AttachTimeout)).Length).IsGreaterThan(0);
    }

    /// <summary>Verifies that a server started before the registry keeps trying and attaches once the registry appears.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Server_AttachesWhenTheRegistryAppearsLater()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        var logger = new RecordingLogger();
        using var server = await LinuxAccessibility.Start(new FakeAccessibleTree(), logger).ToTask();
        await WaitUntilRefusedAsync(logger);
        using var registry = await fixture.StartRegistryAsync();

        await Assert.That(server).IsNotNull();
        await Assert.That((await registry.Service.Embedded.WaitAsync(AttachTimeout)).Length).IsGreaterThan(0);
    }

    /// <summary>Verifies that an application is embedded with no session to seat, and seated where the registry names a desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attempts_EmbedAndSeatTheApplication()
    {
        RequireBus();
        using var registry = await fixture.StartRegistryAsync();
        using var connection = await fixture.Bus!.ConnectAsync();
        var session = new AtSpiSession(new FakeAccessibleTree(), connection.UniqueName!, NullLogger.Instance);

        var unseated = await FirstAsync(AtSpiServer.Attempts(connection, NullLogger.Instance));
        var nowhere = await FirstAsync(AtSpiServer.AttemptsFor(connection, session));
        var none = session.Desktop;
        registry.Service.Seat(":1.1");
        var seated = await FirstAsync(AtSpiServer.AttemptsFor(connection, session));

        await Assert.That(unseated && nowhere && seated).IsTrue();
        await Assert.That(none).IsNull();
        await Assert.That(session.Desktop!.BusName).IsEqualTo(":1.1");
    }

    /// <summary>Makes the first of the attempts to embed.</summary>
    /// <param name="attempts">The attempts.</param>
    /// <returns>Whether the registry took the application.</returns>
    private static Task<bool> FirstAsync(IEnumerable<IObservable<bool>> attempts) => attempts.First().ToTask();

    /// <summary>Waits until the server has tried the registry and been refused, which it reports to its logger.</summary>
    /// <param name="logger">The logger the server reports to.</param>
    /// <returns>A task that finishes when the first attempt has been refused.</returns>
    private static async Task WaitUntilRefusedAsync(RecordingLogger logger)
    {
        using var timeout = new CancellationTokenSource(AttachTimeout);
        using var timer = new PeriodicTimer(CheckInterval);
        while (!Array.Exists(logger.Entries, static entry => entry.Message.Contains("did not accept", StringComparison.Ordinal)))
        {
            _ = await timer.WaitForNextTickAsync(timeout.Token);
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
