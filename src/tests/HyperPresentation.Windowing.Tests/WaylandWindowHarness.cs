// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A Wayland window opened on the fake compositor, with a record of what the window reported.</summary>
[DebuggerDisplay("WaylandWindowHarness: {Compositor.SocketPath}")]
internal sealed class WaylandWindowHarness : IDisposable
{
    /// <summary>The longest a test waits for the window to react, in seconds.</summary>
    private const double TimeoutSeconds = 20;

    /// <summary>The longest one pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 10;

    /// <summary>The serial the compositor pings with.</summary>
    private const uint PingSerial = 77;

    /// <summary>What the window reported to followers.</summary>
    private readonly List<WindowEvent> _events = [];

    /// <summary>The file lists the window published.</summary>
    private readonly List<string[]> _drops = [];

    /// <summary>Points the process at the fake compositor while the window opens.</summary>
    private readonly EnvironmentVariableScope _scope;

    /// <summary>The events subscription.</summary>
    private readonly IDisposable _following;

    /// <summary>The file drops subscription.</summary>
    private readonly IDisposable _followingDrops;

    /// <summary>Initializes a new instance of the <see cref="WaylandWindowHarness"/> class.</summary>
    /// <param name="options">What the compositor offers.</param>
    /// <param name="preference">What the window is asked to draw with.</param>
    private WaylandWindowHarness(FakeWaylandOptions options, RenderBackendPreference preference)
    {
        Compositor = new(options);
        _scope = new("WAYLAND_DISPLAY", Compositor.SocketPath);
        Bridge = new();
        Window = new(preference, Bridge, "hyperpresentation-tests");
        _following = Window.Events.SubscribeSafe(_events.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
        _followingDrops = Window.FileDrops.SubscribeSafe(_drops.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
    }

    /// <summary>Gets the fake compositor.</summary>
    internal FakeWaylandCompositor Compositor { get; }

    /// <summary>Gets the accessibility bridge the window was given.</summary>
    internal RecordingAccessibilityBridge Bridge { get; }

    /// <summary>Gets the window under test.</summary>
    internal WaylandWindow Window { get; }

    /// <summary>Gets what the window reported to followers.</summary>
    internal IReadOnlyList<WindowEvent> Events => _events;

    /// <summary>Gets the file lists the window published.</summary>
    internal IReadOnlyList<string[]> Drops => _drops;

    /// <inheritdoc/>
    public void Dispose()
    {
        _following.Dispose();
        _followingDrops.Dispose();
        Window.Dispose();
        Compositor.Dispose();
        _scope.Dispose();
    }

    /// <summary>Opens a CPU window on a compositor that offers everything but GPU buffers and fractional scales.</summary>
    /// <returns>The harness.</returns>
    internal static WaylandWindowHarness Start() => Start(new());

    /// <summary>Opens a CPU window on a compositor.</summary>
    /// <param name="options">What the compositor offers.</param>
    /// <returns>The harness.</returns>
    internal static WaylandWindowHarness Start(FakeWaylandOptions options) => Start(options, RenderBackendPreference.Cpu);

    /// <summary>Opens a window on a compositor.</summary>
    /// <param name="options">What the compositor offers.</param>
    /// <param name="preference">What the window is asked to draw with.</param>
    /// <returns>The harness.</returns>
    internal static WaylandWindowHarness Start(FakeWaylandOptions options, RenderBackendPreference preference)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }

        var harness = new WaylandWindowHarness(options, preference);

        // Requests the window made while it was opening, such as asking the seat for a keyboard, may still be unsent. A ping the window answers
        // shows the compositor has read them all, so a test can name the objects they made.
        _ = options.Mute || harness.Flush();
        return harness;
    }

    /// <summary>Pumps the window until a condition holds or the time runs out.</summary>
    /// <param name="done">The condition.</param>
    /// <returns><see langword="true"/> when the condition held.</returns>
    internal bool PumpUntil(Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started).TotalSeconds > TimeoutSeconds)
            {
                return false;
            }

            Window.PumpEvents(PumpMilliseconds);
        }

        return true;
    }

    /// <summary>Pings the window and pumps until it answers, which shows it has handled every event sent before the ping.</summary>
    /// <returns><see langword="true"/> when the window answered.</returns>
    internal bool Flush()
    {
        var before = Compositor.Count("xdg_wm_base.pong");
        Compositor.SendPing(PingSerial);
        return PumpUntil(() => Compositor.Count("xdg_wm_base.pong") > before);
    }
}
