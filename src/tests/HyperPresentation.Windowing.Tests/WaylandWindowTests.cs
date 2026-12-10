// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Opens a window on an in-process fake compositor, so nothing is shown on the developer's desktop.</summary>
public sealed class WaylandWindowTests
{
    /// <summary>The white used to clear the frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>How long to wait for events in the test, in milliseconds.</summary>
    private const int WaitMilliseconds = 100;

    /// <summary>The variable that names the Wayland display.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>A window opens, shows a frame, handles events and closes cleanly.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowOpensPresentsAFrameAndCloses()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland only runs on Linux.");
            return;
        }

        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        var bridge = new RecordingAccessibilityBridge();
        using (var window = new WaylandWindow(RenderBackendPreference.Cpu, bridge, "hyperpresentation-tests"))
        {
            window.SetTitle("HyperPresentation window test");
            using (var pass = window.Backend.BeginFrame())
            {
                pass.Clear(White);
            }

            window.PumpEvents(WaitMilliseconds);

            await Assert.That(window.ClientSize.IsEmpty).IsFalse();
            await Assert.That(window.Backend.IsAlive).IsTrue();
        }

        await Assert.That(bridge.Disposed).IsTrue();
    }
}
