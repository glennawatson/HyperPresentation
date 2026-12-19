// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window whose connection to its X server is lost is rebuilt on a new one.</summary>
[NotInParallel]
public sealed class X11ReconnectTests
{
    /// <summary>The time between the questions a test window asks.</summary>
    private const int IntervalMilliseconds = 200;

    /// <summary>The intervals a test window allows.</summary>
    private const int Intervals = 4;

    /// <summary>One wait for events.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>The longest a test waits.</summary>
    private const int LongestSeconds = 30;

    /// <summary>How long nothing is expected to happen for, well past the limit.</summary>
    private const int QuietSeconds = 3;

    /// <summary>The width asked for.</summary>
    private const int Width = 320;

    /// <summary>The height asked for.</summary>
    private const int Height = 200;

    /// <summary>Where the window is moved to across.</summary>
    private const int Left = 90;

    /// <summary>Where it is moved to down.</summary>
    private const int Top = 70;

    /// <summary>The X11 button press event.</summary>
    private const int ButtonPress = 4;

    /// <summary>The colour of a frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The title set before the connection is lost.</summary>
    private const string Title = "kept across servers";

    /// <summary>The clipboard text set before the connection is lost.</summary>
    private const string Copied = "still on the clipboard";

    /// <summary>A lost connection is replaced: the window has its title, size and clipboard again, and draws with a new backend.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LostConnection_IsRebuilt()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var peer = new X11Peer(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        window.SetTitle(Title);
        window.SetCursor(PointerCursor.Hand);
        window.SetTextInputArea(default);
        window.SetClipboardText(Copied);
        window.SetSize(Width, Height);
        window.Show();
        window.SetMaximized(true);
        window.SetMaximized(false);
        await PumpUntil(window, () => window.ClientSize is { Width: Width, Height: Height });
        var backend = window.Backend;

        // The server reports a state, as a window manager would, so the rebuilt window says it no longer has it.
        peer.SetAtoms((nint)window.NativeHandle, "_NET_WM_STATE", [peer.Atom("_NET_WM_STATE_FULLSCREEN")]);
        await PumpUntil(window, () => window.IsFullScreen);
        window.PumpEvents(PumpMilliseconds);
        peer.SetAtoms((nint)window.NativeHandle, "_NET_WM_STATE", [peer.Atom("_NET_WM_STATE_FULLSCREEN")]);
        window.PumpEvents(PumpMilliseconds);

        proxy.Restart(int.MaxValue);
        await PumpUntil(window, () => seen.Reconnects > 0);
        await PumpUntil(window, () => peer.ReadText((nint)window.NativeHandle, "WM_NAME") == Title);

        // The rebuilt window takes the clipboard again after it sets its title, so wait for the server to say who owns it.
        await PumpUntil(window, () => peer.SelectionOwner("CLIPBOARD") == (nint)window.NativeHandle);

        await Assert.That(seen.Reconnects).IsEqualTo(1);
        await Assert.That(seen.Closes).IsEqualTo(0);
        await Assert.That(window.Backend).IsNotSameReferenceAs(backend);
        await Assert.That(window.ClientSize).IsEqualTo(new(Width, Height));
        await Assert.That(peer.SelectionOwner("CLIPBOARD")).IsEqualTo((nint)window.NativeHandle);
        await Assert.That(window.GetClipboardText()).IsEqualTo(Copied);
        Draw(window);
    }

    /// <summary>A rebuilt window is where the lost one was, and a button let go while it was gone cancels the press.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task PlaceAndPress_SurviveOrEnd()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var peer = new X11Peer(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        List<WindowEvent> pressed = [];
        using var watch = window.Events.SubscribeSafe(pressed.Add, static _ => { });
        window.SetSize(Width, Height);
        window.Show();
        await PumpUntil(window, () => window.ClientSize is { Width: Width, Height: Height });
        window.Place(new(Left, Top));
        await PumpUntil(window, () => window.ScreenOrigin == new ScreenPoint(Left, Top));
        var placed = window.ScreenOrigin;
        peer.SendInput((nint)window.NativeHandle, new(ButtonPress, 1, 1, 0, 1));
        await PumpUntil(window, () => pressed.Exists(static e => e.Kind == WindowEventKind.PointerDown));

        proxy.Restart(int.MaxValue);
        await PumpUntil(window, () => pressed.Exists(static e => e.Kind == WindowEventKind.PointerCancelled));
        await PumpUntil(window, () => window.ScreenOrigin == placed);

        await Assert.That(seen.Reconnects).IsEqualTo(1);
        await Assert.That(window.ScreenOrigin).IsEqualTo(placed);
        await Assert.That(pressed.Count(static e => e.Kind == WindowEventKind.PointerCancelled)).IsEqualTo(1);
    }

    /// <summary>A window rebuilt while maximised and full screen asks for both again, and a hidden one stays hidden.</summary>
    /// <param name="shown">Whether the window was shown.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task States_AreAskedForAgain(bool shown)
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        if (shown)
        {
            window.Show();
        }

        window.SetMaximized(true);
        window.SetFullScreen(true);
        window.PumpEvents(PumpMilliseconds);

        proxy.Restart(int.MaxValue);
        await PumpUntil(window, () => seen.Reconnects > 0);

        await Assert.That(seen.Reconnects).IsEqualTo(1);
    }

    /// <summary>A silent server costs an idle window nothing: it keeps its connection, and goes on when the server does.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SilentServer_LeavesAnIdleWindowAlone()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        window.Show();
        window.PumpEvents(PumpMilliseconds);
        var handle = window.NativeHandle;

        proxy.Stall();
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalSeconds < QuietSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        proxy.Resume();
        _ = window.IsMaximized;
        window.PumpEvents(PumpMilliseconds);

        await Assert.That(window.NativeHandle).IsEqualTo(handle);
        await Assert.That(seen.Reconnects + seen.Closes).IsEqualTo(0);
    }

    /// <summary>A call stuck on a silent server is ended, and the window is rebuilt once the server answers again.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task StuckCall_IsEndedAndTheWindowKept()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        window.Show();
        window.PumpEvents(PumpMilliseconds);

        proxy.Stall();
        _ = window.IsMaximized;
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalSeconds < QuietSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        await Assert.That(seen.Reconnects + seen.Closes).IsEqualTo(0);
        proxy.Resume();
        await PumpUntil(window, () => seen.Reconnects > 0);
        await Assert.That(seen.Reconnects).IsEqualTo(1);
    }

    /// <summary>Another client's server grab does not cost the user the window, even when a call was waiting on the server.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ServerGrab_KeepsTheWindow()
    {
        var display = await Display();
        using var peer = new X11Peer(display);
        using var window = Open(display);
        using var seen = new Seen(window);
        window.Show();
        window.PumpEvents(PumpMilliseconds);

        peer.Grab();
        _ = window.IsMaximized;
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalSeconds < QuietSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        var whileGrabbed = seen.Closes;
        peer.Ungrab();
        await PumpUntil(window, () => seen.Reconnects > 0);

        await Assert.That(whileGrabbed).IsEqualTo(0);
        await Assert.That(seen.Reconnects).IsEqualTo(1);
        await Assert.That(seen.Closes).IsEqualTo(0);
    }

    /// <summary>A server that keeps dropping each new window has the window given up after a few tries.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ServerThatKeepsDropping_IsGivenUp()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);
        window.Show();

        var started = Stopwatch.GetTimestamp();
        var dropped = -1;
        while (seen.Closes == 0 && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
        {
            if (seen.Reconnects > dropped)
            {
                dropped = seen.Reconnects;
                proxy.HangUp();
            }

            window.PumpEvents(PumpMilliseconds);
        }

        window.PumpEvents(PumpMilliseconds);
        await Assert.That(seen.Closes).IsEqualTo(1);
        await Assert.That(seen.Reconnects).IsGreaterThan(0);
    }

    /// <summary>A server that takes one connection and not the next is looked for again, then given up.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ServerThatTakesOneConnection_IsGivenUp()
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        using var window = Open(proxy.DisplayName);
        using var seen = new Seen(window);

        proxy.Restart(1);
        await PumpUntil(window, () => seen.Closes > 0);

        await Assert.That(seen.Closes).IsEqualTo(1);
        await Assert.That(seen.Reconnects).IsEqualTo(0);
    }

    /// <summary>A window closed while it looks for its server, or as it is rebuilt, closes.</summary>
    /// <param name="whileRebuilt">Whether it is closed from the event that reports the new connection.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClosingDuringRecovery_Closes(bool whileRebuilt)
    {
        var display = await Display();
        using var proxy = new X11Proxy(display);
        var window = Open(proxy.DisplayName);
        var closed = false;
        using var following = window.Events.SubscribeSafe(
            found =>
            {
                if (found.Kind == WindowEventKind.Reconnected)
                {
                    closed = true;
                    window.Dispose();
                }
            },
            static _ => { });
        window.Show();
        window.PumpEvents(PumpMilliseconds);
        if (whileRebuilt)
        {
            proxy.Restart(int.MaxValue);
            await PumpUntil(window, () => closed);
        }
        else
        {
            proxy.Stall();
            _ = window.IsMaximized;
            window.PumpEvents(PumpMilliseconds);
            window.Dispose();
            proxy.Resume();
        }

        await Assert.That(closed).IsEqualTo(whileRebuilt);
    }

    /// <summary>A display whose server goes before anything watches it, or after the watch ends, is closed and the process goes on.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LostUnwatchedDisplay_Closes()
    {
        var server = await Display();
        using var proxy = new X11Proxy(server);
        var display = X11Display.Open(proxy.DisplayName);
        await Assert.That(display).IsNotEqualTo((nint)0);

        proxy.HangUp();
        X11Display.Close(display);
    }

    /// <summary>A server that goes while a display is being opened on it gives no display, and the process goes on.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ServerLostWhileOpening_GivesNoDisplay()
    {
        var server = await Display();
        using var proxy = new X11Proxy(server);
        var name = proxy.DisplayName;

        // The connection's greeting passes, and the first question Xlib asks after it does not.
        proxy.CutAfter(1);
        var display = X11Display.Open(() => X11Display.Connect(name), X11Display.Close, TimeSpan.FromSeconds(1));

        await Assert.That(display).IsEqualTo((nint)0);
    }

    /// <summary>A display that broke on another thread is left alone when the window closes, as Xlib keeps it locked to that thread.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DisplayBrokenElsewhere_IsLeftAlone()
    {
        var display = await Display();
        var window = Open(display);
        var link = window.Session.Watch.Link;
        var other = new Thread(link.Break);
        other.Start();
        other.Join();
        var closable = link.CanClose;
        var session = window.Session;

        window.Dispose();
        session.Dispose();

        await Assert.That(closable).IsFalse();
    }

    /// <summary>A search tries as often as allowed, and a connection nobody takes is closed.</summary>
    /// <param name="found">What opening gives.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(7)]
    public async Task Search_EndsAndClosesWhatIsNotTaken(int found)
    {
        const int Attempts = 3;
        var opened = 0;
        var closed = new List<nint>();
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var search = new X11Reconnect(
            () =>
            {
                opened++;
                return found;
            },
            closed.Add,
            () => finished.SetResult(),
            TimeSpan.FromMilliseconds(1),
            Attempts);
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(LongestSeconds));

        search.Dispose();
        search.Dispose();

        await Assert.That(search.IsFinished).IsTrue();
        await Assert.That(opened).IsEqualTo(found == 0 ? Attempts : 1);
        await Assert.That(closed).Count().IsEqualTo(found == 0 ? 0 : 1);
        await Assert.That(search.Take()).IsEqualTo((nint)0);
    }

    /// <summary>A connection that arrives after nobody waits for it is closed, and nothing is told.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AbandonedSearch_ClosesWhatArrivesLate()
    {
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var closed = new TaskCompletionSource<nint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var told = 0;
        var search = new X11Reconnect(
            () =>
            {
                entered.SetResult();
                release.Wait();
                return 1;
            },
            closed.SetResult,
            () => told++,
            TimeSpan.FromMilliseconds(1),
            1);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(LongestSeconds));
        search.Dispose();
        release.Set();

        await Assert.That(await closed.Task.WaitAsync(TimeSpan.FromSeconds(LongestSeconds))).IsEqualTo((nint)1);
        await Assert.That(told).IsEqualTo(0);
    }

    /// <summary>Gets the test server, or skips.</summary>
    /// <returns>The display.</returns>
    private static async Task<string> Display()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        return display!;
    }

    /// <summary>Opens a window with short limits.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The window.</returns>
    private static X11Window Open(string display) => new(
        RenderBackendPreference.Cpu,
        new RecordingAccessibilityBridge(),
        null,
        display,
        NullLogger.Instance,
        new(TimeSpan.FromMilliseconds(IntervalMilliseconds), Intervals));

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

    /// <summary>Draws one frame.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(X11Window window)
    {
        using var pass = window.Backend.BeginFrame();
        pass.Clear(White);
    }

    /// <summary>Counts what a window reports about its connection.</summary>
    private sealed class Seen : IDisposable
    {
        /// <summary>The subscription.</summary>
        private readonly IDisposable _following;

        /// <summary>Initializes a new instance of the <see cref="Seen"/> class.</summary>
        /// <param name="window">The window.</param>
        internal Seen(X11Window window) => _following = window.Events.SubscribeSafe(Count, static _ => { });

        /// <summary>Gets the times the window was rebuilt.</summary>
        internal int Reconnects { get; private set; }

        /// <summary>Gets the times the window asked to be closed.</summary>
        internal int Closes { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => _following.Dispose();

        /// <summary>Counts one event.</summary>
        /// <param name="found">The event.</param>
        private void Count(WindowEvent found)
        {
            Reconnects += found.Kind == WindowEventKind.Reconnected ? 1 : 0;
            Closes += found.Kind == WindowEventKind.CloseRequested ? 1 : 0;
        }
    }
}
