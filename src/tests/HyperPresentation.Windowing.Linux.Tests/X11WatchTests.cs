// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Platform.Linux.X11;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The watch's own life, and the handling of broken connections it does not watch.</summary>
[NotInParallel]
public sealed class X11WatchTests
{
    /// <summary>A short time between questions.</summary>
    private const int IntervalMilliseconds = 100;

    /// <summary>Why a test is skipped without a server.</summary>
    private const string NoServer = "This machine has no headless X server.";

    /// <summary>An event type a client may send itself.</summary>
    private const int PlainType = 12;

    /// <summary>The answers left for a waiting call: one for each id it may wait on, and the two messages.</summary>
    private const int Refusals = 66;

    /// <summary>The longest a test waits.</summary>
    private const int LongestSeconds = 30;

    /// <summary>The intervals allowed.</summary>
    private const int Intervals = 3;

    /// <summary>The connections reported to the handler that was in place before.</summary>
    private static int _forwarded;

    /// <summary>A watch that never started closes, and closes only once.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Dispose_BeforeStartAndTwice_Returns()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var peer = new X11Peer(display!);
        var watch = new X11Watch(peer.Display, display, peer.Window, TimeSpan.FromSeconds(1), Intervals);

        watch.Dispose();
        watch.Dispose();
        watch.Tick();

        await Assert.That(watch.Link.IsLost).IsFalse();
    }

    /// <summary>A watch closes while its question still waits on a server that says nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Dispose_WithAQuestionWaiting_Returns()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var proxy = new X11Proxy(display!);
        using var peer = new X11Peer(display!);
        var interval = TimeSpan.FromMilliseconds(IntervalMilliseconds);
        var watch = new X11Watch(peer.Display, proxy.DisplayName, peer.Window, interval, int.MaxValue);
        watch.Start();
        proxy.Stall();

        // Long enough for a question to have been asked and left unanswered.
        await Task.Delay(interval + interval + interval);
        watch.Dispose();

        await Assert.That(watch.Link.IsLost).IsFalse();
    }

    /// <summary>A server that stops while an overdue input method call is being refused is still found silent.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ServerLostWhileRefusing_IsStillLost()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var proxy = new X11Proxy(display!);
        using var peer = new X11Peer(display!);
        var interval = TimeSpan.FromMilliseconds(IntervalMilliseconds);
        using var watch = new X11Watch(peer.Display, proxy.DisplayName, peer.Window, interval, Intervals);

        // A window thread inside one call, waiting on an input method that is overdue before the watch first asks the server.
        watch.Link.EnterInput();
        for (var tick = 0; tick <= Intervals + 1; tick++)
        {
            watch.Tick();
        }

        proxy.Stall();
        watch.Start();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(LongestSeconds));
        using var pace = new PeriodicTimer(interval);
        while (!watch.Link.IsLost)
        {
            _ = await pace.WaitForNextTickAsync(limit.Token);
        }

        await Assert.That(watch.Link.IsInputAbandoned).IsTrue();
    }

    /// <summary>Shutting a socket that is not connected, or is gone, does nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Shut_TakesASocketAlreadyGone()
    {
        using var unconnected = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        X11ServerState.Shut(unconnected);
        var gone = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        gone.Dispose();

        await Assert.That(() => X11ServerState.Shut(gone)).ThrowsNothing();
        await Assert.That(X11ServerState.IsGone(new SocketException())).IsTrue();
        await Assert.That(X11ServerState.IsGone(new ObjectDisposedException(nameof(Socket)))).IsTrue();
        await Assert.That(X11ServerState.IsGone(new InvalidOperationException())).IsFalse();
    }

    /// <summary>A lost connection is left with the refusals as its queued events, however many waited.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task QueueRefusal_ReplacesWhatWaited()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var peer = new X11Peer(display!);
        peer.SendPlain(peer.Window, PlainType);
        peer.SendPlain(peer.Window, PlainType);
        var waiting = LinuxNative.XPending(peer.Display);

        X11IOErrors.QueueRefusal(peer.Display, peer.Window, 1, 1, 1);

        await Assert.That(waiting).IsGreaterThan(1);
        await Assert.That(LinuxNative.XQLength(peer.Display)).IsEqualTo(Refusals);
    }

    /// <summary>The input method opens a second time as it did the first.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InputMethod_OpensAgain()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var peer = new X11Peer(display!);
        using var first = new X11InputMethod(peer.Display, peer.Window);
        using var second = new X11InputMethod(peer.Display, peer.Window);

        await Assert.That(second.IsOpen).IsEqualTo(first.IsOpen);
    }

    /// <summary>A display nobody watches still reports to the handler that was there before.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UnwatchedDisplay_ReportsToThePreviousHandler()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, NoServer);
        using var proxy = new X11Proxy(display!);
        using var peer = new X11Peer(display!);
        var unwatched = LinuxNative.XOpenDisplay(Encoding.ASCII.GetBytes($"{proxy.DisplayName}\0"));

        // The handler in place when a watch is first made is the one passed to.
        SetHandlers(unwatched);
        _ = X11IOErrors.Watch(peer.Display, peer.Window, new(false), 0, 0, 0);
        _ = X11IOErrors.Watch(peer.Display, peer.Window, new(false), 0, 0, 0);
        proxy.HangUp();
        _ = LinuxNative.XSync(unwatched, 0);

        await Assert.That(Volatile.Read(ref _forwarded)).IsEqualTo(1);
    }

    /// <summary>Puts a counting handler in place, and keeps the process when a display breaks.</summary>
    /// <param name="display">The display that will break.</param>
    private static unsafe void SetHandlers(nint display)
    {
        LinuxNative.XSetIOErrorExitHandler(display, (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&Stay, 0);
        _ = LinuxNative.XSetIOErrorHandler((nint)(delegate* unmanaged[Cdecl]<nint, int>)&Count);
    }

    /// <summary>Stands for another library's handler of broken connections.</summary>
    /// <param name="display">The display.</param>
    /// <returns>Zero.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Count(nint display)
    {
        _ = Interlocked.Increment(ref _forwarded);
        return 0;
    }

    /// <summary>Keeps the process running when the unwatched display breaks.</summary>
    /// <param name="display">The display.</param>
    /// <param name="data">Not used.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Stay(nint display, nint data)
    {
        // Returning is all that is needed.
    }
}
