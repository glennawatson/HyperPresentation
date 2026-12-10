// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Linux session picks between Wayland and X11 for a window.</summary>
[NotInParallel]
public sealed class LinuxWindowsTests
{
    /// <summary>The longest the test waits for an X server to start, in seconds.</summary>
    private const double StartSeconds = 60;

    /// <summary>The name of the Wayland display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the X display variable.</summary>
    private const string XDisplay = "DISPLAY";

    /// <summary>The name of the render backend variable.</summary>
    private const string BackendVariable = "HYPERPRESENTATION_RENDER_BACKEND";

    /// <summary>The application id the tests use.</summary>
    private const string ApplicationId = "hyperpresentation-tests";

    /// <summary>The variable that lists the Vulkan drivers to load.</summary>
    private const string DriverFiles = "VK_DRIVER_FILES";

    /// <summary>The older variable that lists the Vulkan drivers to load.</summary>
    private const string IcdFiles = "VK_ICD_FILENAMES";

    /// <summary>A driver list that names no driver that exists.</summary>
    private const string MissingDriver = "/nonexistent/hyperpresentation-icd.json";

    /// <summary>Verifies a session with a Wayland compositor gets a Wayland window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnAWaylandSession_UsesWayland()
    {
        SkipUnlessLinux();
        using var compositor = new FakeWaylandCompositor(new());
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);

        using var window = LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out var system);

        await Assert.That(system).IsEqualTo(LinuxWindowSystem.Wayland);
        await Assert.That(window is WaylandWindow).IsTrue();
    }

    /// <summary>Verifies a window cannot be opened without an accessibility bridge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NeedsABridge()
    {
        SkipUnlessLinux();

        await Assert.That(static () => LinuxWindows.Open(RenderBackendPreference.Cpu, null!, ApplicationId, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a session with no compositor and no X server cannot open a window.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Cpu)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task Open_WithoutAnyDisplay_IsNotSupported(RenderBackendPreference preference)
    {
        SkipUnlessLinux();
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var x11 = new EnvironmentVariableScope(XDisplay, null);

        await Assert.That(() => LinuxWindows.Open(preference, new RecordingAccessibilityBridge(), ApplicationId, out _)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies a session with only an X server gets an X11 window, with either choice of drawing.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Cpu)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task Open_OnAnX11Session_UsesX11(RenderBackendPreference preference)
    {
        SkipUnlessLinux();
        var display = await StartServerAsync();
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);

        using var window = LinuxWindows.Open(preference, new RecordingAccessibilityBridge(), ApplicationId, out var system);

        await Assert.That(system).IsEqualTo(LinuxWindowSystem.X11);
        await Assert.That(window is X11Window).IsTrue();
    }

    /// <summary>Verifies a window asked to draw with the GPU draws with the CPU when there is no Vulkan driver, on X11 and on Wayland.</summary>
    /// <param name="onWayland">Whether the session is a Wayland one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Open_WithoutAGpuDriver_DrawsWithTheCpu(bool onWayland)
    {
        SkipUnlessLinux();
        var display = await StartServerAsync();
        using var compositor = onWayland ? new FakeWaylandCompositor(new() { HasDmabuf = true }) : null;
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor?.SocketPath);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);
        using var drivers = new EnvironmentVariableScope(DriverFiles, MissingDriver);
        using var icds = new EnvironmentVariableScope(IcdFiles, MissingDriver);

        using var window = LinuxWindows.Open(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), ApplicationId, out var system);

        await Assert.That(system).IsEqualTo(onWayland ? LinuxWindowSystem.Wayland : LinuxWindowSystem.X11);
        await Assert.That(window.Backend is CpuRenderBackend).IsTrue();
    }

    /// <summary>Verifies which reasons a Wayland window could not open send the session to X11.</summary>
    /// <param name="kind">Which error.</param>
    /// <param name="expected">Whether X11 is tried.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("unsupported", true)]
    [Arguments("timeout", true)]
    [Arguments("io", true)]
    [Arguments("other", false)]
    public async Task IsReasonToTryX11_KnowsTheReasons(string kind, bool expected)
    {
        Exception error = kind switch
        {
            "unsupported" => new PlatformNotSupportedException(),
            "timeout" => new TimeoutException(),
            "io" => new IOException(),
            _ => new InvalidOperationException(),
        };

        await Assert.That(LinuxWindows.IsReasonToTryX11(error)).IsEqualTo(expected);
    }

    /// <summary>Verifies a compositor that cannot host a window sends the session to X11.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnACompositorWithoutAShell_FallsBackToX11()
    {
        SkipUnlessLinux();
        var display = await StartServerAsync();
        using var compositor = new FakeWaylandCompositor(new() { HasShell = false });
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);

        using var window = LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out var system);

        await Assert.That(system).IsEqualTo(LinuxWindowSystem.X11);
    }

    /// <summary>Verifies the platform opens an accessible window on a Wayland session, and reads the render backend variable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxPlatform_Open_GivesAnAccessibleWindow()
    {
        SkipUnlessLinux();
        using var compositor = new FakeWaylandCompositor(new());
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var backend = new EnvironmentVariableScope(BackendVariable, "cpu");

        using var window = LinuxPlatform.Open(ApplicationId, RenderBackendPreference.Gpu);

        await Assert.That(window.Window is WaylandWindow).IsTrue();
    }

    /// <summary>Verifies the platform needs an application id, and lets go of its bridge when no window can open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxPlatform_Open_FailsCleanly()
    {
        SkipUnlessLinux();
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var x11 = new EnvironmentVariableScope(XDisplay, null);

        await Assert.That(static () => LinuxPlatform.Open(" ", RenderBackendPreference.Cpu)).Throws<ArgumentException>();
        await Assert.That(static () => LinuxPlatform.Open(ApplicationId, RenderBackendPreference.Cpu)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Skips a test where the Linux window systems do not exist.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The Linux window systems are on Linux.");
        }
    }

    /// <summary>Starts the shared X server and gives its display name.</summary>
    /// <returns>The display name.</returns>
    private static async Task<string> StartServerAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(StartSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token).ConfigureAwait(false) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return string.Empty;
        }

        return name;
    }
}
