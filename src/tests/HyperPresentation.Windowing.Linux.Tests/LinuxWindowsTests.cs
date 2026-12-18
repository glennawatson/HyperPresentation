// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Linux session picks between Wayland and X11 for a window.</summary>
public sealed partial class LinuxWindowsTests
{
    /// <summary>The longest the test waits for an X server to start, in seconds.</summary>
    private const double StartSeconds = 60;

    /// <summary>The name of the Wayland display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the X display variable.</summary>
    private const string WaylandSocket = "WAYLAND_SOCKET";

    /// <summary>Where the layer records that it took the handed socket.</summary>
    private const string TakenSocket = "HYPERPRESENTATION_WAYLAND_SOCKET_TAKEN";

    /// <summary>The environment variable that names the X server.</summary>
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
        using var compositor = new FakeWaylandCompositor(new());
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);

        using var window = LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out var system);

        await Assert.That(system).IsEqualTo(LinuxWindowSystem.Wayland);
        await Assert.That(window is WaylandWindow).IsTrue();
    }

    /// <summary>Verifies a window cannot be opened without an accessibility bridge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NeedsABridge() =>
        await Assert.That(static () => LinuxWindows.Open(RenderBackendPreference.Cpu, null!, ApplicationId, out _)).Throws<ArgumentNullException>();

    /// <summary>Verifies a session with no compositor and no X server cannot open a window.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Cpu)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task Open_WithoutAnyDisplay_IsNotSupported(RenderBackendPreference preference)
    {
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
    public async Task Open_OnACompositorWithoutAShell_FailsAndSaysHowToUseX11()
    {
        var display = await StartServerAsync();
        using var compositor = new FakeWaylandCompositor(new() { HasShell = false });
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);

        var error = await Assert.That(static () => LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out _))
            .Throws<PlatformNotSupportedException>();

        await Assert.That(error!.Message).Contains($"{LinuxWindows.WindowSystemVariable}=x11");
        await Assert.That(error.InnerException).IsNotNull();
    }

    /// <summary>A Wayland session that cannot be reached is an error, not a reason to use X11.</summary>
    /// <param name="name">What the variable holds.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("unreachable-wayland")]
    [Arguments("/nonexistent/hyperpresentation-wayland")]
    public async Task Open_WithAWaylandDisplayNobodyServes_DoesNotFallBackToX11(string name)
    {
        var display = await StartServerAsync();
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, name);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);

        await Assert.That(static () => LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out _))
            .Throws<PlatformNotSupportedException>();
    }

    /// <summary>The variable forces a window system.</summary>
    /// <param name="forced">What the variable holds.</param>
    /// <param name="expected">The window system it names.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("x11", LinuxWindowSystem.X11)]
    [Arguments("X11", LinuxWindowSystem.X11)]
    [Arguments("Wayland", LinuxWindowSystem.Wayland)]
    public async Task ChooseSystem_TakesTheForcedSystem(string forced, LinuxWindowSystem expected)
    {
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, expected == LinuxWindowSystem.X11 ? "a-session" : null);
        using var variable = new EnvironmentVariableScope(LinuxWindows.WindowSystemVariable, forced);

        await Assert.That(LinuxWindows.ChooseSystem()).IsEqualTo(expected);
    }

    /// <summary>A variable that names no window system is refused.</summary>
    /// <param name="forced">What the variable holds.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("mir")]
    [Arguments("7")]
    public async Task ChooseSystem_RefusesAnUnknownSystem(string forced)
    {
        using var variable = new EnvironmentVariableScope(LinuxWindows.WindowSystemVariable, forced);

        await Assert.That(static () => LinuxWindows.ChooseSystem()).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Either Wayland variable makes the session a Wayland one.</summary>
    /// <param name="displayName">What names the compositor.</param>
    /// <param name="socket">What names a handed socket.</param>
    /// <param name="expected">The window system.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(null, null, LinuxWindowSystem.X11)]
    [Arguments("a-session", null, LinuxWindowSystem.Wayland)]
    [Arguments(null, "not-a-descriptor", LinuxWindowSystem.Wayland)]
    public async Task ChooseSystem_FollowsTheSession(string? displayName, string? socket, LinuxWindowSystem expected)
    {
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, displayName);
        using var handed = new EnvironmentVariableScope(WaylandSocket, socket);

        await Assert.That(LinuxWindows.ChooseSystem()).IsEqualTo(expected);
    }

    /// <summary>A window system asked for through the API is used whatever the session is.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task LinuxPlatform_Open_OnAForcedSystem_IgnoresTheSession()
    {
        var display = await StartServerAsync();
        using var compositor = new FakeWaylandCompositor(new());
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var x11 = new EnvironmentVariableScope(XDisplay, display);

        using var window = LinuxPlatform.Open(ApplicationId, RenderBackendPreference.Cpu, NullLogger.Instance, LinuxWindowSystem.X11);

        await Assert.That(window.Window is X11Window).IsTrue();
    }

    /// <summary>A handed socket serves one window, and the session stays a Wayland one.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task Open_OnAHandedSocket_UsesItOnceAndUnsetsIt()
    {
        using var compositor = new FakeWaylandCompositor(new());
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await socket.ConnectAsync(new UnixDomainSocketEndPoint(compositor.SocketPath));

        // The window owns the descriptor it is handed, so it gets one of its own.
        var descriptor = NativeMethods.Duplicate((int)socket.Handle).ToString(CultureInfo.InvariantCulture);
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var handed = new EnvironmentVariableScope(WaylandSocket, descriptor);
        using var taken = new EnvironmentVariableScope(TakenSocket, null);

        using var window = LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out _);

        await Assert.That(window is WaylandWindow).IsTrue();
        await Assert.That(Environment.GetEnvironmentVariable(WaylandSocket)).IsNull();
        await Assert.That(LinuxWindows.ChooseSystem()).IsEqualTo(LinuxWindowSystem.Wayland);
    }

    /// <summary>A handed descriptor that names no socket is a failed Wayland session.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task Open_OnAHandedDescriptorThatIsNoSocket_Fails()
    {
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var handed = new EnvironmentVariableScope(WaylandSocket, "2000000000");
        using var taken = new EnvironmentVariableScope(TakenSocket, null);

        await Assert.That(static () => LinuxWindows.Open(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId, out _))
            .Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies the platform opens an accessible window on a Wayland session, and reads the render backend variable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxPlatform_Open_GivesAnAccessibleWindow()
    {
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
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var x11 = new EnvironmentVariableScope(XDisplay, null);

        await Assert.That(static () => LinuxPlatform.Open(" ", RenderBackendPreference.Cpu)).Throws<ArgumentException>();
        await Assert.That(static () => LinuxPlatform.Open(ApplicationId, RenderBackendPreference.Cpu)).Throws<PlatformNotSupportedException>();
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

    /// <summary>The C library call the test needs.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gives a second descriptor for the same open file.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <returns>The new descriptor.</returns>
        [LibraryImport("libc", EntryPoint = "dup")]
        internal static partial int Duplicate(int descriptor);
    }
}
