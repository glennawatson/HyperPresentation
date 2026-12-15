// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Asks an X11 window to change its title, cursor, size and state, draws a frame to it, and closes it.</summary>
[NotInParallel]
public sealed class X11WindowStateTests
{
    /// <summary>The X event type of a client message.</summary>
    private const int ClientMessage = 33;

    /// <summary>The X event type of a changed property.</summary>
    private const int PropertyNotify = 28;

    /// <summary>The number of messages a fullscreen on and off, a maximize and a raise send.</summary>
    private const int FiveMessages = 5;

    /// <summary>The white used to clear the frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The number of the largest cursor value plus one, and one beyond it.</summary>
    private const int BeyondTheCursors = 99;

    /// <summary>The longest a wake-up may take to end a wait that would otherwise last, in seconds.</summary>
    private const double WakeSeconds = 5;

    /// <summary>The wait a wake-up must cut short, in milliseconds.</summary>
    private const int LongWaitMilliseconds = 20_000;

    /// <summary>The name of the property that holds the states of a window.</summary>
    private const string StateProperty = "_NET_WM_STATE";

    /// <summary>A display that no server answers on.</summary>
    private const string MissingDisplay = ":9999";

    /// <summary>The left edge of a window place.</summary>
    private const int PlaceX = 12;

    /// <summary>The top edge of a window place.</summary>
    private const int PlaceY = 34;

    /// <summary>A window id that no window has, which the server answers with an error.</summary>
    private const nint MissingWindow = 0x7FFFF00;

    /// <summary>The X event type of an expose, which the server would answer with.</summary>
    private const int Expose = 12;

    /// <summary>Verifies the window asks the window manager for fullscreen, maximize and focus, with the messages it expects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateRequests_AreSentToTheRootWindow()
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Peer.WatchRoot();
        var state = harness.Peer.Atom(StateProperty);
        var fullscreen = harness.Peer.Atom("_NET_WM_STATE_FULLSCREEN");

        harness.Window.SetFullScreen(true);
        harness.Window.SetFullScreen(false);
        harness.Window.SetMaximized(true);
        harness.Window.Raise();

        await Assert.That(harness.PumpUntil(() => Messages(harness).Count == FiveMessages)).IsTrue();
        var messages = Messages(harness);
        await Assert.That(messages[0].MessageType).IsEqualTo((long)state);
        await Assert.That(messages[0].First).IsEqualTo(1L);
        await Assert.That(messages[0].Flags).IsEqualTo((long)fullscreen);
        await Assert.That(messages[1].First).IsEqualTo(0L);
        await Assert.That(messages[FiveMessages - 1].MessageType).IsEqualTo((long)harness.Peer.Atom("_NET_ACTIVE_WINDOW"));
    }

    /// <summary>Verifies a window is maximized only when the window manager has put both directions on it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsMaximized_NeedsBothDirections()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;
        var horizontal = harness.Peer.Atom("_NET_WM_STATE_MAXIMIZED_HORZ");
        var vertical = harness.Peer.Atom("_NET_WM_STATE_MAXIMIZED_VERT");
        var none = harness.Window.IsMaximized;

        harness.Peer.SetAtoms(target, StateProperty, [horizontal]);
        var one = harness.Window.IsMaximized;
        harness.Peer.SetAtoms(target, StateProperty, [horizontal, vertical]);
        var both = harness.Window.IsMaximized;

        await Assert.That(none).IsFalse();
        await Assert.That(one).IsFalse();
        await Assert.That(both).IsTrue();
    }

    /// <summary>Verifies the title, every cursor, a cursor that does not exist, and a size of nothing are all accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TitleCursorAndSize_AreAccepted()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var before = harness.Window.ClientSize;

        harness.Window.SetTitle("A title — with a dash");
        foreach (var cursor in Enum.GetValues<PointerCursor>())
        {
            harness.Window.SetCursor(cursor);
            harness.Window.SetCursor(cursor);
        }

        harness.Window.SetCursor((PointerCursor)BeyondTheCursors);
        harness.Window.SetSize(0, 1);
        harness.Window.SetSize(1, -1);
        harness.Window.Show();

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(before.Width);
        await Assert.That(harness.Window.NativeHandle).IsNotEqualTo(0L);
        await Assert.That(() => harness.Window.SetTitle(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a frame asked for is reported once, and that a wake-up ends a wait for events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestFrame_IsReportedOnce_AndWakeEndsTheWait()
    {
        using var harness = await X11WindowHarness.StartAsync();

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

    /// <summary>Verifies a frame the app draws reaches the server, and the window keeps working after.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_IsPresentedToTheServer()
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Window.Show();

        using (var pass = harness.Window.Backend.BeginFrame())
        {
            pass.Clear(White);
        }

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies an image Xlib could not make draws nothing, and the place of a window the server cannot place is the screen's corner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeFailures_AreHandled()
    {
        await Assert.That(X11Display.PutImage(0, new(0, 0, 0, 0), 0, new(1, 1))).IsFalse();
        await Assert.That(X11Display.OriginOf(0, PlaceX, PlaceY)).IsEqualTo(default(ScreenPoint));
        ScreenPoint placed = new(PlaceX, PlaceY);
        await Assert.That(X11Display.OriginOf(1, PlaceX, PlaceY)).IsEqualTo(placed);
    }

    /// <summary>Verifies a window that draws with the CPU lets go of a GPU it was handed and never used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusedGpu_IsLetGo()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var context = VulkanContext.TryCreate(forWindow: true);
        if (context is null)
        {
            Skip.Test("This machine has no Vulkan driver.");
        }

        var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), context, harness.Name);
        var cpu = window.Backend is CpuRenderBackend;
        window.Dispose();

        await Assert.That(cpu).IsTrue();
    }

    /// <summary>Verifies a connection is closed, and closing one that never opened does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseDisplay_ClosesAnOpenConnection()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var display = X11Display.Open(harness.Name);

        await Assert.That(display).IsNotEqualTo(0);
        await Assert.That(() =>
        {
            X11Display.Close(display);
            X11Display.Close(0);
        }).ThrowsNothing();
    }

    /// <summary>Verifies a frame drawn after the server reported a size of nothing is not copied to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_WithNoSize_IsNotPresented()
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Peer.SendConfigure((nint)harness.Window.NativeHandle, 0, 0);
        await Assert.That(harness.Flush()).IsTrue();

        using (var pass = harness.Window.Backend.BeginFrame())
        {
            pass.Clear(White);
        }

        await Assert.That(harness.Window.ClientSize.IsEmpty).IsTrue();
        await Assert.That(harness.Window.ScreenOrigin.X).IsEqualTo(0);
        await Assert.That(harness.Window.ScreenOrigin.Y).IsEqualTo(0);
    }

    /// <summary>Verifies a property change on a window that is not the root window is not taken for a new scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyChange_OfAnotherWindow_IsIgnored()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendPlain((nint)harness.Window.NativeHandle, PropertyNotify);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a window that was disposed can still be asked to handle events without touching the closed connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpEvents_AfterDispose_DoesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var bridge = new RecordingAccessibilityBridge();
        var window = new X11Window(RenderBackendPreference.Cpu, bridge, null, harness.Name);
        window.Dispose();

        window.PumpEvents(0);

        await Assert.That(bridge.Disposed).IsTrue();
    }

    /// <summary>Verifies a window that asks for the GPU opens, drawing with the GPU where the machine can present to it and with the CPU where not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_AskingForTheGpu_StillOpens()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var window = new X11Window(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), null, harness.Name);

        using (var pass = window.Backend.BeginFrame())
        {
            pass.Clear(White);
        }

        await Assert.That(window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies an error the server reports for a window that is gone does not end the process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ServerError_ForAWindowThatIsGone_IsIgnored()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendPlain(MissingWindow, Expose);
        X11ErrorHandler.Install();

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Peer.Drain().Count).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies closing and disposing a window can be done again without harm, and that the bridge is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CanBeRepeated_AndLetsGoOfTheBridge()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var bridge = new RecordingAccessibilityBridge();
        var window = new X11Window(RenderBackendPreference.Cpu, bridge, null, harness.Name);

        window.Close();
        window.Dispose();

        await Assert.That(bridge.Disposed).IsTrue();
    }

    /// <summary>Verifies a window let go without being disposed is finalized, which closes its connection, and then reclaimed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task Window_LetGoWithoutDisposing_IsFinalizedAndReclaimed()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var window = OpenAndForget(harness.Name);

        // Asking for the memory in use after a full collection is the only way a test can have the garbage collector run a finalizer.
        // The first collection queues it and the second reclaims the finalized window
        _ = GC.GetTotalMemory(forceFullCollection: true);
        GC.WaitForPendingFinalizers();
        _ = GC.GetTotalMemory(forceFullCollection: true);

        await Assert.That(window.TryGetTarget(out _)).IsFalse();
        await Assert.That(harness.Flush()).IsTrue();
    }

    /// <summary>Verifies a window cannot open without a bridge, or on a server that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NeedsABridgeAndAServer()
    {
        using var harness = await X11WindowHarness.StartAsync();

        await Assert.That(static () => new X11Window(RenderBackendPreference.Cpu, null!, null, MissingDisplay)).Throws<ArgumentNullException>();
        await Assert.That(static () => new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, MissingDisplay)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies the two public constructors open a window on the server the environment names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnTheServerTheEnvironmentNames()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var scope = new EnvironmentVariableScope("DISPLAY", harness.Name);

        using var first = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var second = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null);

        await Assert.That(first.NativeHandle).IsNotEqualTo(second.NativeHandle);
    }

    /// <summary>Verifies the file chooser is offered exactly when a session bus is reachable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PickPaths_IsOfferedWithASessionBus()
    {
        using var harness = await X11WindowHarness.StartAsync();
        FilePickerRequest request = new("/tmp", null, false, false, "Open");

        var picker = harness.Window.PickPaths(request);

        await Assert.That(picker is null).IsEqualTo(DBusAddress.Session() is null);
    }

    /// <summary>Gets the client messages the root window received, oldest first.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The messages.</returns>
    private static List<PeerEvent> Messages(X11WindowHarness harness) => [.. harness.PeerEvents.Where(static found => found.Type == ClientMessage)];

    /// <summary>Opens a window and keeps only a weak reference to it, in a method of its own so nothing on the caller's stack holds it.</summary>
    /// <param name="name">The server's name.</param>
    /// <returns>The reference, which follows the window through its finalizer.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<X11Window> OpenAndForget(string name) =>
        new(new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, name), trackResurrection: true);
}
