// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window that draws with Vulkan is rebuilt over a new connection too.</summary>
[NotInParallel]
public sealed class X11VulkanReconnectTests
{
    /// <summary>The software Vulkan driver of Mesa, used where it is installed so that the test is the same on every machine.</summary>
    private const string SoftwareDriver = "/usr/share/vulkan/icd.d/lvp_icd.x86_64.json";

    /// <summary>The time between the questions a test window asks.</summary>
    private const int IntervalMilliseconds = 200;

    /// <summary>The intervals a test window allows.</summary>
    private const int Intervals = 4;

    /// <summary>One wait for events.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>The longest a test waits.</summary>
    private const int LongestSeconds = 30;

    /// <summary>How long a grab is held, well past the limit.</summary>
    private const int GrabbedSeconds = 3;

    /// <summary>The frames drawn each time.</summary>
    private const int Frames = 4;

    /// <summary>The side of a surface drawn.</summary>
    private const int Side = 16;

    /// <summary>The colour of a frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>A lost or stuck connection under a Vulkan window is replaced, and the new backend draws.</summary>
    /// <param name="grabbed">Whether another client grabs the server while the window waits on it, rather than the connection breaking.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VulkanWindow_IsRebuilt(bool grabbed)
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        using var driver = new EnvironmentVariableScope("VK_DRIVER_FILES", File.Exists(SoftwareDriver) ? SoftwareDriver : null);
        using var peer = new X11Peer(display!);
        using var window = Open(display!);
        Skip.Unless(window.Backend.Kind != RenderBackendKind.Cpu, "This machine has no Vulkan that draws into an X11 window.");
        var reconnects = 0;
        var surface = window.Backend.Surfaces.Create(Side, Side);
        using var following = window.Events.SubscribeSafe(
            found =>
            {
                if (found.Kind != WindowEventKind.Reconnected)
                {
                    return;
                }

                // What the old backend made goes before the window releases that backend.
                reconnects++;
                surface.Dispose();
                surface = window.Backend.Surfaces.Create(Side, Side);
            },
            static _ => { });
        window.Show();
        window.PumpEvents(PumpMilliseconds);
        Draw(window, surface);
        var first = window.Backend;

        await Break(window, peer, grabbed);
        await PumpUntil(window, () => reconnects > 0);
        Draw(window, surface);
        surface.Dispose();

        await Assert.That(reconnects).IsEqualTo(1);
        await Assert.That(window.Backend).IsNotSameReferenceAs(first);
        await Assert.That(window.Backend.Kind).IsEqualTo(first.Kind);
        await Assert.That(window.Backend.IsAlive).IsTrue();
        await Assert.That(first.IsAlive).IsFalse();
    }

    /// <summary>Opens a window with short limits that draws with the GPU.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The window.</returns>
    private static X11Window Open(string display) => new(
        RenderBackendPreference.Gpu,
        new RecordingAccessibilityBridge(),
        null,
        display,
        NullLogger.Instance,
        new(TimeSpan.FromMilliseconds(IntervalMilliseconds), Intervals));

    /// <summary>Takes the window's connection away from it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="peer">A second client of the server.</param>
    /// <param name="grabbed">Whether by grabbing the server.</param>
    /// <returns>A task.</returns>
    private static async Task Break(X11Window window, X11Peer peer, bool grabbed)
    {
        if (!grabbed)
        {
            // What a server that hangs up leaves behind: a socket that only ever reads the end.
            using var socket = new Socket(new SafeSocketHandle(LinuxNative.XConnectionNumber(window.Session.Display), false));
            socket.Shutdown(SocketShutdown.Both);
            return;
        }

        peer.Grab();
        _ = window.IsMaximized;
        using var pace = new PeriodicTimer(TimeSpan.FromSeconds(GrabbedSeconds));
        _ = await pace.WaitForNextTickAsync();
        peer.Ungrab();
    }

    /// <summary>Pumps until something holds or the longest wait has passed.</summary>
    /// <param name="window">The window.</param>
    /// <param name="done">What is waited for.</param>
    /// <returns>A task.</returns>
    private static async Task PumpUntil(X11Window window, Func<bool> done)
    {
        using var pace = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
        var started = Stopwatch.GetTimestamp();
        while (!done() && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
            _ = await pace.WaitForNextTickAsync();
        }
    }

    /// <summary>Draws a few frames with a surface in each.</summary>
    /// <param name="window">The window.</param>
    /// <param name="surface">The surface.</param>
    private static void Draw(X11Window window, IRenderSurface surface)
    {
        for (var frame = 0; frame < Frames; frame++)
        {
            using var pass = window.Backend.BeginFrame();
            pass.Clear(White);
            pass.DrawSurface(surface, new(0, 0, Side, Side), false);
        }
    }
}
