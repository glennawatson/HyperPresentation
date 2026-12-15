// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Opens a Wayland window on a compositor that runs in the test, and checks the requests the window makes.</summary>
[NotInParallel]
public sealed class WaylandWindowStateTests
{
    /// <summary>The width the compositor gives the window first.</summary>
    private const int FirstWidth = 640;

    /// <summary>The height the compositor gives the window first.</summary>
    private const int FirstHeight = 480;

    /// <summary>The decoration mode in which the compositor draws the frame.</summary>
    private const uint ServerSide = 2;

    /// <summary>A width the user resizes the window to.</summary>
    private const int ResizedWidth = 800;

    /// <summary>A height the user resizes the window to.</summary>
    private const int ResizedHeight = 600;

    /// <summary>The serial of the pointer entering the window.</summary>
    private const int EnterSerial = 41;

    /// <summary>How many pointer shapes the test expects to have been sent.</summary>
    private const int ShapesSent = 2;

    /// <summary>The protocol error code the compositor reports.</summary>
    private const uint ErrorCode = 2;

    /// <summary>The wl_pointer.enter event.</summary>
    private const int PointerEnter = 0;

    /// <summary>The wl_pointer.leave event.</summary>
    private const int PointerLeave = 1;

    /// <summary>The wait a wake-up must cut short, in milliseconds.</summary>
    private const int LongWaitMilliseconds = 20_000;

    /// <summary>The longest a wake-up may take to end that wait, in seconds.</summary>
    private const double WakeSeconds = 5;

    /// <summary>The edges of a resize the test drags.</summary>
    private const WindowEdges Edges = WindowEdges.Right | WindowEdges.Bottom;

    /// <summary>The application id the harness gives the window.</summary>
    private const string ApplicationId = "hyperpresentation-tests";

    /// <summary>The name of the request that sets the title.</summary>
    private const string SetTitleRequest = "xdg_toplevel.set_title";

    /// <summary>The name of the request that sets the shape of the pointer.</summary>
    private const string SetShapeRequest = "wp_cursor_shape_device_v1.set_shape";

    /// <summary>The name of the display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The request that attaches a buffer to the surface.</summary>
    private const string AttachRequest = "wl_surface.attach";

    /// <summary>An object number the window never made.</summary>
    private const uint UnknownObject = 0xFFFFFF00;

    /// <summary>The wl_display event that says an object number is free again.</summary>
    private const int DisplayDeleteId = 1;

    /// <summary>The wl_output event that describes the screen's geometry.</summary>
    private const int OutputGeometry = 0;

    /// <summary>The bytes a quitting compositor reads at a time.</summary>
    private const int QuitReadBytes = 4096;

    /// <summary>How long a quitting compositor waits for more requests before it closes, in microseconds.</summary>
    private const int QuitQuietMicroseconds = 500_000;

    /// <summary>Verifies the window sets its application id, takes the size the compositor gives and asks for a frame the compositor draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_SetsUpTheToplevel()
    {
        using var harness = WaylandWindowHarness.Start();

        await Assert.That(harness.Compositor.Last("xdg_toplevel.set_app_id")!.Text).IsEqualTo(ApplicationId);
        await Assert.That(harness.Compositor.Last("zxdg_toplevel_decoration_v1.set_mode")!.Values[0]).IsEqualTo(ServerSide);
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(FirstWidth);
        await Assert.That(harness.Window.ClientSize.Height).IsEqualTo(FirstHeight);
        await Assert.That(harness.Window.HasSystemFrame).IsTrue();
        await Assert.That(harness.Window.NativeHandle).IsEqualTo(0L);
        await Assert.That(harness.Window.ScreenOrigin.X).IsEqualTo(0);
        await Assert.That(harness.Window.IsMaximized).IsFalse();
        await Assert.That(harness.Window.Scale).IsEqualTo(1.0);
    }

    /// <summary>Verifies the title, maximize, minimize and fullscreen requests reach the compositor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_ReachTheCompositor()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.SetTitle("A title");
        harness.Window.SetMaximized(true);
        harness.Window.SetMaximized(false);
        harness.Window.Minimize();
        harness.Window.SetFullScreen(true);
        harness.Window.SetFullScreen(false);
        harness.Window.Show();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Last(SetTitleRequest)!.Text).IsEqualTo("A title");
        await Assert.That(harness.Compositor.Count("xdg_toplevel.set_maximized")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("xdg_toplevel.unset_maximized")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("xdg_toplevel.set_minimized")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("xdg_toplevel.set_fullscreen")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("xdg_toplevel.unset_fullscreen")).IsEqualTo(1);
        await Assert.That(() => harness.Window.SetTitle(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a move and a resize start from the last press, with the seat and its serial and the edges.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveAndResize_StartFromThePress()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.BeginMove();
        harness.Window.BeginResize(Edges);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Last("xdg_toplevel.move")!.Values[0]).IsEqualTo(harness.Compositor.IdOf("wl_seat"));
        await Assert.That(harness.Compositor.Last("xdg_toplevel.resize")!.Values[2]).IsEqualTo((uint)Edges);
    }

    /// <summary>Verifies a window on a compositor with no seat cannot start a move or a resize, and still opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveAndResize_WithoutASeat_DoNothing()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasSeat = false });

        harness.Window.BeginMove();
        harness.Window.BeginResize(Edges);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count("xdg_toplevel.move")).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count("xdg_toplevel.resize")).IsEqualTo(0);
    }

    /// <summary>Verifies a size the app asks for is taken as a compositor would give it, reported once, and a size of nothing is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetSize_ResizesTheWindowOnce()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.SetSize(0, ResizedHeight);
        harness.Window.SetSize(ResizedWidth, -1);
        harness.Window.SetSize(ResizedWidth, ResizedHeight);
        harness.Window.SetSize(ResizedWidth, ResizedHeight);

        await Assert.That(harness.Events.Count).IsEqualTo(1);
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.Resized);
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(ResizedWidth);
        await Assert.That(harness.Window.ClientSize.Height).IsEqualTo(ResizedHeight);
    }

    /// <summary>Verifies the pointer shape is set while the pointer is in the window, only when it changes, and not after it left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetCursor_IsSentWhileThePointerIsInTheWindow()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.SetCursor(PointerCursor.Hand);
        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Compositor.Count(SetShapeRequest)).IsEqualTo(0);

        harness.Compositor.SendPointer(PointerEnter, EnterSerial, 0, 0, 0);
        await Assert.That(harness.Flush()).IsTrue();
        var afterEnter = harness.Compositor.Count(SetShapeRequest);
        harness.Window.SetCursor(PointerCursor.Hand);
        harness.Window.SetCursor(PointerCursor.Text);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Compositor.SendPointer(PointerLeave, EnterSerial, 0);
        await Assert.That(harness.Flush()).IsTrue();
        harness.Window.SetCursor(PointerCursor.Cross);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(afterEnter).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(SetShapeRequest)).IsEqualTo(ShapesSent);
        await Assert.That(harness.Compositor.Last(SetShapeRequest)!.Values[0]).IsEqualTo((uint)EnterSerial);
    }

    /// <summary>Verifies a frame asked for is reported once, and that a wake-up ends a wait for events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestFrame_IsReportedOnce_AndWakeEndsTheWait()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.RequestFrame();
        harness.Window.PumpEvents(0);
        harness.Window.PumpEvents(0);
        var started = Stopwatch.GetTimestamp();
        harness.Window.Wake();
        harness.Window.PumpEvents(LongWaitMilliseconds);

        await Assert.That(harness.Events.Count).IsEqualTo(1);
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.Exposed);
        await Assert.That(Stopwatch.GetElapsedTime(started).TotalSeconds).IsLessThan(WakeSeconds);
    }

    /// <summary>Verifies closing and disposing a window can be done again, and that the bridge is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CanBeRepeated_AndLetsGoOfTheBridge()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.Close();
        harness.Window.Dispose();

        await Assert.That(harness.Bridge.Disposed).IsTrue();
    }

    /// <summary>Verifies a window asked to close reports a close request, as the close button does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AskToClose_ReportsACloseRequest()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.AskToClose();

        await Assert.That(harness.Events.Count).IsEqualTo(1);
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.CloseRequested);
    }

    /// <summary>Verifies a close asked for while the window is still opening, before anything can follow it, is reported once something does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ACloseSentWhileOpening_IsReportedOnceTheWindowIsFollowed()
    {
        using var compositor = new FakeWaylandCompositor(new() { ClosesWhileOpening = true });
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var window = new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId);
        List<WindowEvent> events = [];

        // Nothing follows the window yet, so a pump must not use the close up.
        window.PumpEvents(0);
        using var following = window.Events.SubscribeSafe(events.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
        window.PumpEvents(0);
        window.PumpEvents(0);

        await Assert.That(events.Count(static found => found.Kind == WindowEventKind.CloseRequested)).IsEqualTo(1);
    }

    /// <summary>Verifies a close asked for, or a compositor that goes away, before anything follows the window is not lost.</summary>
    /// <param name="compositorGoes">Whether the compositor goes away, rather than the app asking to close.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ACloseBeforeAnythingFollows_IsKept(bool compositorGoes)
    {
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var window = new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId);
        List<WindowEvent> events = [];

        if (compositorGoes)
        {
            compositor.Disconnect();
        }
        else
        {
            window.AskToClose();
        }

        // A pump while nothing follows must not use the close up. It waits only when there is a hang-up to read.
        window.PumpEvents(compositorGoes ? LongWaitMilliseconds : 0);
        using var following = window.Events.SubscribeSafe(events.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
        window.PumpEvents(0);

        await Assert.That(events.Count(static found => found.Kind == WindowEventKind.CloseRequested)).IsEqualTo(1);
    }

    /// <summary>Verifies a window on a compositor with no decoration protocol, or with the own frame variable set, asks for no frame.</summary>
    /// <param name="hasDecoration">Whether the compositor offers the protocol.</param>
    /// <param name="ownFrame">Whether the own frame variable is set.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, true)]
    public async Task Open_WithoutAFrameFromTheCompositor_HasNoSystemFrame(bool hasDecoration, bool ownFrame)
    {
        using var scope = new EnvironmentVariableScope("HYPERPRESENTATION_OWN_WINDOW_FRAME", ownFrame ? "1" : null);
        using var harness = WaylandWindowHarness.Start(new() { HasDecoration = hasDecoration });

        await Assert.That(harness.Window.HasSystemFrame).IsFalse();
        await Assert.That(harness.Compositor.Count("zxdg_toplevel_decoration_v1.set_mode")).IsEqualTo(0);
    }

    /// <summary>Verifies the compositor can say it leaves the frame to the window, and that the window tells the app.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecorationMode_ClientSide_RemovesTheSystemFrame()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendDecorationMode(1);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.HasSystemFrame).IsFalse();
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.Resized);
    }

    /// <summary>Verifies the portal parent comes from the exported window and the file chooser is offered with a session bus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PickPaths_IsOfferedWithASessionBus()
    {
        using var harness = WaylandWindowHarness.Start();
        FilePickerRequest request = new("/tmp", null, false, false, "Open");

        var picker = harness.Window.PickPaths(request);

        await Assert.That(picker is null).IsEqualTo(DBusAddress.Session() is null);
    }

    /// <summary>Verifies a window cannot open without a bridge or an application id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NeedsABridgeAndAnApplicationId()
    {
        await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, null!, ApplicationId)).Throws<ArgumentNullException>();
        await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), " ")).Throws<ArgumentException>();
    }

    /// <summary>Verifies a window cannot open where no compositor is listening, and that availability follows the socket.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_WithoutACompositor_IsNotSupported()
    {
        using var scope = new EnvironmentVariableScope(WaylandDisplay, "/nonexistent/hyperpresentation-wayland");
        var unreachable = WaylandWindow.IsAvailable();
        using var unset = new EnvironmentVariableScope(WaylandDisplay, null);

        await Assert.That(unreachable).IsFalse();
        await Assert.That(WaylandWindow.IsAvailable()).IsFalse();
        await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies a window cannot open on a compositor with no xdg shell.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_WithoutAShell_IsNotSupported()
    {
        using var compositor = new FakeWaylandCompositor(new() { HasShell = false });
        using var scope = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);

        await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies a window gives up on a compositor that never answers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnASilentCompositor_TimesOut()
    {
        using var compositor = new FakeWaylandCompositor(new() { Mute = true });
        using var scope = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);

        await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId)).Throws<TimeoutException>();
    }

    /// <summary>Verifies a protocol error from the compositor ends the connection with an exception that says what it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProtocolError_EndsTheConnection()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendError(1, ErrorCode, "bad request");

        await Assert.That(() => harness.PumpUntil(static () => false)).Throws<IOException>();
    }

    /// <summary>Verifies a compositor that closes the connection while the window is being set up is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnACompositorThatQuitsDuringSetup_Fails()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
            return;
        }

        var folder = Directory.CreateTempSubdirectory("hp-wayland-").FullName;
        try
        {
            var path = Path.Combine(folder, "socket");
            using var listener = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.Unix, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Unspecified);
            listener.Bind(new System.Net.Sockets.UnixDomainSocketEndPoint(path));
            listener.Listen(1);
            using var scope = new EnvironmentVariableScope(WaylandDisplay, path);

            // The compositor reads the window's first requests, so the window sees an orderly end rather than a reset.
            var quitting = Task.Run(() =>
            {
                using var peer = listener.Accept();
                var buffer = new byte[QuitReadBytes];
                var read = 0;
                while (peer.Poll(QuitQuietMicroseconds, System.Net.Sockets.SelectMode.SelectRead) && peer.Receive(buffer) is > 0 and var count)
                {
                    read += count;
                }

                return read;
            });

            await Assert.That(static () => new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), ApplicationId)).Throws<EndOfStreamException>();
            await Assert.That(await quitting).IsGreaterThan(0);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>Verifies display events other than an error, output events other than the scale, and releases of buffers the window never made are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusedCompositorEvents_AreIgnored()
    {
        using var harness = WaylandWindowHarness.Start();
        using (var pass = harness.Window.Backend.BeginFrame())
        {
            pass.Clear(0);
        }

        harness.Compositor.SendTo(1, DisplayDeleteId, UnknownObject);
        harness.Compositor.SendTo(harness.Compositor.IdOf("wl_output"), OutputGeometry);
        harness.Compositor.SendTo(UnknownObject, 0);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.Scale).IsEqualTo(1D);
    }

    /// <summary>Verifies an empty frame is not handed to the compositor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyFrame_IsNotShown()
    {
        using var harness = WaylandWindowHarness.Start();
        await Assert.That(harness.Flush()).IsTrue();
        var attached = harness.Compositor.Count(AttachRequest);

        harness.Window.Backend.Resize(default);
        using (var pass = harness.Window.Backend.BeginFrame())
        {
            pass.Clear(0);
        }

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Compositor.Count(AttachRequest)).IsEqualTo(attached);
    }

    /// <summary>Verifies an orderly compositor disconnect reports one close and never asks for another frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompositorQuitting_ReportsOneTerminalClose()
    {
        using var harness = WaylandWindowHarness.Start();

        using (var pass = harness.Window.Backend.BeginFrame())
        {
            pass.Clear(0);
        }

        await Assert.That(harness.Flush()).IsTrue();
        var first = harness.Events.Count;
        harness.Compositor.SendPing(1);
        harness.Compositor.Disconnect();
        harness.Window.RequestFrame();
        var closed = harness.PumpUntil(() => harness.Events.Any(static e => e.Kind == WindowEventKind.CloseRequested));
        harness.Window.PumpEvents(0);
        harness.Window.Dispose();

        await Assert.That(closed).IsTrue();
        await Assert.That(harness.Events.Skip(first).Select(static e => e.Kind)).IsEquivalentTo([WindowEventKind.CloseRequested]);
    }
}
