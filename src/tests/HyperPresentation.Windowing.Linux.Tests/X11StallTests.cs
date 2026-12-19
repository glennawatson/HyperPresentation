// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>An X11 window whose server or input method stops answering gives the program its thread back.</summary>
[NotInParallel]
public sealed class X11StallTests
{
    /// <summary>The bytes of an XEvent.</summary>
    private const int EventSize = 192;

    /// <summary>The XEvent type of a key press.</summary>
    private const int KeyPress = 2;

    /// <summary>The key code of the A key.</summary>
    private const int KeyA = 38;

    /// <summary>The pumps measured.</summary>
    private const int Pumps = 200;

    /// <summary>The XEvent type of a client message.</summary>
    private const int ClientMessage = 33;

    /// <summary>Where a client message holds its window.</summary>
    private const int WindowOffset = 32;

    /// <summary>Where a client message holds its type.</summary>
    private const int TypeOffset = 40;

    /// <summary>Where a client message holds its first value.</summary>
    private const int FirstValueOffset = 56;

    /// <summary>Where a client message holds its second value.</summary>
    private const int SecondValueOffset = 64;

    /// <summary>The time between the questions a test window asks.</summary>
    private const int IntervalMilliseconds = 200;

    /// <summary>The intervals a test window allows.</summary>
    private const int Intervals = 4;

    /// <summary>A delay on each chunk that a live but slow server might show.</summary>
    private const int SlowMilliseconds = 60;

    /// <summary>How long a slow server is watched for, well past the limit.</summary>
    private const int WatchedSeconds = 4;

    /// <summary>The longest a test waits.</summary>
    private const int LongestSeconds = 30;

    /// <summary>One wait for events.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>A frame large enough to fill the socket of a server that reads nothing.</summary>
    private const int LargeSide = 2000;

    /// <summary>The frames drawn at a server that reads nothing.</summary>
    private const int Frames = 4;

    /// <summary>More calls than Xlib's 16 KB request buffer has room for.</summary>
    private const int CallsPastTheBuffer = 2000;

    /// <summary>The colour of those frames.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>A server that has gone for good has the window ask to be closed, and every call still returns.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GoneServer_GivesControlBack()
    {
        using var proxy = await Proxy();
        var closes = 0;
        using (var window = Open(proxy.DisplayName))
        using (window.Events.SubscribeSafe(found => closes += found.Kind == WindowEventKind.CloseRequested ? 1 : 0, static _ => { }))
        {
            window.Show();
            window.PumpEvents(PumpMilliseconds);
            proxy.Restart(0);

            var started = Stopwatch.GetTimestamp();
            while (closes == 0 && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
            {
                window.SetTitle("still here");
                window.PumpEvents(PumpMilliseconds);
            }

            window.PumpEvents(PumpMilliseconds);
            window.SetSize(LargeSide, LargeSide);
            window.SetClipboardText("lost");
            _ = window.GetClipboardText();
            window.SetTextInputArea(default);
            _ = window.IsMaximized;
            Draw(window);
        }

        await Assert.That(closes).IsEqualTo(1);
    }

    /// <summary>A window whose server has gone takes any number of calls: none is sent, as Xlib has no room for them, and what was set is kept.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GoneServer_TakesAnyNumberOfCalls()
    {
        using var proxy = await Proxy();
        using var window = Open(proxy.DisplayName);
        window.Show();
        window.PumpEvents(PumpMilliseconds);
        proxy.Restart(0);
        var link = window.Session.Watch.Link;
        var started = Stopwatch.GetTimestamp();
        while (!link.IsLost && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        for (var call = 0; call < CallsPastTheBuffer; call++)
        {
            window.SetTitle("still here");
            window.SetSize(LargeSide, LargeSide);
            window.SetCursor(PointerCursor.Hand);
            window.SetMaximized(true);
            window.SetFullScreen(true);
            window.Raise();
            window.Show();
            window.SetTextInputArea(default);
            Draw(window);
        }

        var pasted = window.GetClipboardText();
        var dragged = window.StartFileDrag(["/home/someone/file.txt"]);
        window.SetClipboardText("kept");

        await Assert.That(link.IsLost).IsTrue();
        await Assert.That(window.IsMaximized || window.IsFullScreen || dragged).IsFalse();
        await Assert.That(pasted).IsNull();
        await Assert.That(window.GetClipboardText()).IsEqualTo("kept");
        await Assert.That(window.GetClipboardFiles()).IsNull();
        await Assert.That(window.GetClipboardImage(CancellationToken.None)).IsNull();
    }

    /// <summary>Drawing at a server that reads nothing fills the socket, and the write is ended.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FullSocket_IsGivenUp()
    {
        using var proxy = await Proxy();
        using var window = Open(proxy.DisplayName);
        window.SetSize(LargeSide, LargeSide);
        window.Show();
        window.PumpEvents(PumpMilliseconds);
        window.Backend.Resize(new(LargeSide, LargeSide));
        proxy.Stall();

        var started = Stopwatch.GetTimestamp();
        for (var frame = 0; frame < Frames; frame++)
        {
            Draw(window);
        }

        await Assert.That(Stopwatch.GetElapsedTime(started).TotalSeconds).IsLessThan(LongestSeconds);
    }

    /// <summary>Closing a window while the server says nothing returns.</summary>
    /// <param name="intervals">The intervals to stall for first, so a question is or is not waiting.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(2)]
    public async Task StalledServer_LetsTheWindowClose(int intervals)
    {
        using var proxy = await Proxy();
        var window = Open(proxy.DisplayName);
        window.Show();
        proxy.Stall();
        await Task.Delay(intervals * IntervalMilliseconds);

        var started = Stopwatch.GetTimestamp();
        window.Dispose();

        await Assert.That(Stopwatch.GetElapsedTime(started).TotalSeconds).IsLessThan(LongestSeconds);
    }

    /// <summary>Watching adds no allocation to a pump with nothing to do.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task IdlePump_AllocatesNothing()
    {
        using var proxy = await Proxy();
        using var window = Open(proxy.DisplayName);
        for (var pump = 0; pump < Pumps; pump++)
        {
            window.PumpEvents(0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var pump = 0; pump < Pumps; pump++)
        {
            window.PumpEvents(0);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>A second connection the server does not take stops the window from opening.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SecondConnectionRefused_IsReported()
    {
        using var proxy = await Proxy();

        await Assert.That(static () => new X11Watch(0, "127.0.0.1:1", 0, TimeSpan.FromSeconds(1), Intervals)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>A server that is slow but answers is not cut off.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SlowServer_IsKept()
    {
        using var proxy = await Proxy();
        using var window = Open(proxy.DisplayName);
        var closes = 0;
        using var following = window.Events.SubscribeSafe(found => closes += found.Kind == WindowEventKind.CloseRequested ? 1 : 0, static _ => { });
        proxy.Slow(SlowMilliseconds);

        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started).TotalSeconds < WatchedSeconds)
        {
            _ = window.IsFullScreen;
            window.PumpEvents(PumpMilliseconds);
        }

        proxy.Slow(0);
        await Assert.That(closes).IsEqualTo(0);
    }

    /// <summary>An input method that stops answering, before or after a client connects, is given up, and the window goes on without it.</summary>
    /// <param name="connects">Whether the client gets as far as connecting.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SilentInputMethod_IsGivenUp(bool connects)
    {
        using var proxy = await Proxy();
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        using var server = new SilentInputMethodServer(display!, connects);
        using var modifiers = new EnvironmentVariableScope("XMODIFIERS", SilentInputMethodServer.Modifiers);
        var closes = 0;
        var keys = 0;
        var started = Stopwatch.GetTimestamp();
        using (var window = Open(proxy.DisplayName))
        using (window.Events.SubscribeSafe(
            found =>
            {
                closes += found.Kind == WindowEventKind.CloseRequested ? 1 : 0;
                keys += found.Kind == WindowEventKind.KeyDown ? 1 : 0;
            },
            static _ => { }))
        {
            window.Show();
            window.SetTextInputArea(default);
            using var peer = new X11Peer(display!);
            peer.SendInput((nint)window.NativeHandle, new(KeyPress, 0, 0, 0, KeyA));
            while (keys == 0 && Stopwatch.GetElapsedTime(started).TotalSeconds < LongestSeconds)
            {
                window.PumpEvents(PumpMilliseconds);
            }
        }

        await Assert.That(keys).IsEqualTo(1);

        await Assert.That(server.Connections).IsEqualTo(connects ? 1 : 0);
        await Assert.That(Stopwatch.GetElapsedTime(started).TotalSeconds).IsLessThan(LongestSeconds);
        await Assert.That(closes).IsEqualTo(0);
    }

    /// <summary>A server that stops while the window waits for the input method still gives control back.</summary>
    /// <param name="connects">Whether the window gets as far as connecting to the input method.</param>
    /// <param name="replies">Whether the input method answers that connection.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ServerLostDuringAnInputMethodWait_GivesControlBack(bool connects, bool replies)
    {
        using var proxy = await Proxy();
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        using var server = new SilentInputMethodServer(display!, connects, replies);
        using var modifiers = new EnvironmentVariableScope("XMODIFIERS", SilentInputMethodServer.Modifiers);
        var opening = Task.Run(() => Open(proxy.DisplayName));
        using var pace = new PeriodicTimer(TimeSpan.FromMilliseconds(PumpMilliseconds));
        while ((connects ? server.Connections : server.Requests) == 0 && !opening.IsCompleted && await pace.WaitForNextTickAsync())
        {
            // Until the window waits on the input method.
        }

        proxy.Stall();
        using var window = await opening.WaitAsync(TimeSpan.FromSeconds(LongestSeconds));
        var closes = 0;
        using var following = window.Events.SubscribeSafe(found => closes += found.Kind == WindowEventKind.CloseRequested ? 1 : 0, static _ => { });
        proxy.Restart(0);
        var waiting = Stopwatch.GetTimestamp();
        while (closes == 0 && Stopwatch.GetElapsedTime(waiting).TotalSeconds < LongestSeconds)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        await Assert.That(closes).IsEqualTo(1);
    }

    /// <summary>A call is overdue only when it is the same call at more ticks than allowed, and never when none runs.</summary>
    [Test]
    public void Stall_CountsOnlyOneCallsTicks() =>
        Gen.Select(Gen.Int[0, 5], Gen.Int[0, 6].Array[0, 40]).Sample(static (allowed, calls) =>
        {
            var stall = new X11Stall(allowed);
            var last = 0;
            var seen = 0;
            foreach (var call in calls)
            {
                seen = (call & 1) == 1 && call == last ? seen + 1 : 0;
                last = call;
                if (stall.Tick(call) != seen > allowed)
                {
                    return false;
                }
            }

            return true;
        });

    /// <summary>The refusal is a client message of the type asked for that names no property, whatever the values.</summary>
    [Test]
    public void Refusal_IsAClientMessage() =>
        Gen.Select(Gen.Long, Gen.Long, Gen.Long).Sample(static (window, type, property) =>
        {
            Span<byte> raw = stackalloc byte[EventSize];
            raw.Fill(byte.MaxValue);
            X11IOErrors.WriteRefusal(raw, (nint)window, (nint)type, (nint)property);
            return MemoryMarshal.Read<int>(raw) == ClientMessage && MemoryMarshal.Read<long>(raw[WindowOffset..]) == window && MemoryMarshal.Read<long>(raw[TypeOffset..]) == type
                && MemoryMarshal.Read<long>(raw[FirstValueOffset..]) == 0 && MemoryMarshal.Read<long>(raw[SecondValueOffset..]) == property;
        });

    /// <summary>Starts a proxy in front of the test server.</summary>
    /// <returns>The proxy.</returns>
    private static async Task<X11Proxy> Proxy()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        return new(display!);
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

    /// <summary>Draws one frame.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(X11Window window)
    {
        using var pass = window.Backend.BeginFrame();
        pass.Clear(White);
    }
}
