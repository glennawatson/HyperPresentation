// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Windowing.Tests.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the AT-SPI bridge starts and stops cleanly, on a private bus that has a fake accessibility service.</summary>
/// <param name="fixture">The private session bus of the test process.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
public sealed class AtSpiAccessibilityBridgeTests(AccessibilityBusFixture fixture)
{
    /// <summary>The longest the test waits for the server to start.</summary>
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How often the test checks whether the server has started.</summary>
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(20);

    /// <summary>The bridge starts serving the tree, reports itself active, and stops on dispose.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BridgeServesTheTreeAndStops()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        using var registry = await fixture.StartRegistryAsync();
        var bridge = new AtSpiAccessibilityBridge();
        bridge.Attach(new ScriptedAccessibleTree());

        await WaitUntilActiveAsync(bridge);
        await Assert.That(bridge.IsAssistiveTechnologyActive).IsTrue();
        bridge.Dispose();
        bridge.Dispose();

        await Assert.That(bridge.IsAssistiveTechnologyActive).IsFalse();
    }

    /// <summary>A bridge attached in a session without an accessibility service never becomes active.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BridgeStaysInactiveWithoutAnAccessibilityService()
    {
        RequireBus();
        using var bridge = new AtSpiAccessibilityBridge();
        bridge.Attach(new ScriptedAccessibleTree());

        await bridge.Settled.WaitAsync(StartTimeout);

        await Assert.That(bridge.IsAssistiveTechnologyActive).IsFalse();
    }

    /// <summary>A bridge that is disposed before its server has started never becomes active.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BridgeDisposedBeforeTheServerStartsStaysInactive()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        using var registry = await fixture.StartRegistryAsync();
        var bridge = new AtSpiAccessibilityBridge();
        bridge.Attach(new ScriptedAccessibleTree());
        bridge.Dispose();

        await bridge.Settled.WaitAsync(StartTimeout);

        await Assert.That(bridge.IsAssistiveTechnologyActive).IsFalse();
    }

    /// <summary>A tree that fails as the server starts is logged, and the bridge settles without running.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BridgeSettlesInactiveWhenTheTreeFails()
    {
        RequireBus();
        using var service = await fixture.StartBusServiceAsync(true);
        using var registry = await fixture.StartRegistryAsync();
        using var bridge = new AtSpiAccessibilityBridge();
        bridge.Attach(new ScriptedAccessibleTree { ChangesFault = new InvalidOperationException("The tree is gone.") });

        await bridge.Settled.WaitAsync(StartTimeout);

        await Assert.That(bridge.IsAssistiveTechnologyActive).IsFalse();
    }

    /// <summary>A bridge needs a tree to serve.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AttachNeedsATree()
    {
        using var bridge = new AtSpiAccessibilityBridge();

        await Assert.That(() => bridge.Attach(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Waits until the bridge says its server is running.</summary>
    /// <param name="bridge">The bridge.</param>
    /// <returns>A task that finishes when the bridge is active.</returns>
    private static async Task WaitUntilActiveAsync(AtSpiAccessibilityBridge bridge)
    {
        using var timeout = new CancellationTokenSource(StartTimeout);
        using var timer = new PeriodicTimer(CheckInterval);
        while (!bridge.IsAssistiveTechnologyActive)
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
