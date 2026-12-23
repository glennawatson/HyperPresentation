// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a headless window publishes the input it is sent, keeps what it is told and draws frames when pumped.</summary>
public sealed class HeadlessWindowTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 40;

    /// <summary>The window's height.</summary>
    private const int Height = 30;

    /// <summary>A wait long enough that only a wake or a frame ends it in time.</summary>
    private const int LongMilliseconds = 30_000;

    /// <summary>What a test notes when the window is asked to close.</summary>
    private const string CloseAsked = "close";

    /// <summary>The text put on the clipboard.</summary>
    private const string Copied = "copied";

    /// <summary>Verifies that a new window has the size and scale it was given and nothing else set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_SetsTheSizeAndScale()
    {
        const double scale = 1.5;
        using var window = new HeadlessWindow(Width, Height, scale);
        using var plain = new HeadlessWindow(Width, Height);

        await Assert.That(window.ClientSize.Width).IsEqualTo(Width);
        await Assert.That(window.ClientSize.Height).IsEqualTo(Height);
        await Assert.That(window.Scale).IsEqualTo(scale);
        await Assert.That(plain.Scale).IsEqualTo(1);
        await Assert.That(window.ScreenOrigin).IsEqualTo(default(ScreenPoint));
        await Assert.That(window.NativeHandle).IsEqualTo(0);
        await Assert.That(window.Traits).IsSameReferenceAs(HeadlessWindow.DefaultTraits);
        await Assert.That(window.Backend.Kind).IsEqualTo(RenderBackendKind.Cpu);
        await Assert.That(window.Accessibility).IsSameReferenceAs(window);
        await Assert.That(window.IsAssistiveTechnologyActive).IsTrue();
        await Assert.That(window.IsShown || window.IsActive || window.IsMaximized || window.IsFullScreen || window.IsFramePending).IsFalse();
        await Assert.That(window.FrameGrid.Width).IsEqualTo(Width);
        await Assert.That(window.FramePixels.Length).IsEqualTo(Width * Height * sizeof(uint));
    }

    /// <summary>Verifies that a window refuses a size or a scale that is not positive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_RefusesSizesThatAreNotPositive()
    {
        using var window = new HeadlessWindow(Width, Height);

        await Assert.That(static () => new HeadlessWindow(0, Height)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new HeadlessWindow(Width, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new HeadlessWindow(Width, Height, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => window.Resize(0, Height)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => window.Resize(Width, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that the window publishes being asked to close, and has input observables that a subscriber can follow though they publish nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_IsPublished_AndInputNeverIs()
    {
        using var window = new HeadlessWindow(Width, Height);
        var seen = new List<string>();
        using var keyDown = window.KeyDown.SubscribeSafe(value => seen.Add($"down {value.Key}"));
        using var keyUp = window.KeyUp.SubscribeSafe(value => seen.Add($"up {value.Key}"));
        using var text = window.TextInput.SubscribeSafe(value => seen.Add($"text {value.Character}"));
        using var pointerDown = window.PointerDown.SubscribeSafe(value => seen.Add($"press {value.X}"));
        using var pointerUp = window.PointerUp.SubscribeSafe(value => seen.Add($"release {value.Y}"));
        using var moved = window.PointerMoved.SubscribeSafe(value => seen.Add($"move {value.Buttons}"));
        using var cancelled = window.PointerCancelled.SubscribeSafe(_ => seen.Add("cancel"));
        using var left = window.PointerLeft.SubscribeSafe(_ => seen.Add("leave"));
        using var scrolled = window.Scrolled.SubscribeSafe(value => seen.Add($"scroll {value.Up}"));
        using var deleted = window.SurroundingDeleted.SubscribeSafe(_ => seen.Add("deleted"));
        using var selected = window.SurroundingSelected.SubscribeSafe(_ => seen.Add("selected"));
        using var reconnected = window.Reconnected.SubscribeSafe(_ => seen.Add("reconnected"));
        using var displays = window.DisplaysChanged.SubscribeSafe(_ => seen.Add("displays"));
        using var close = window.CloseRequested.SubscribeSafe(_ => seen.Add(CloseAsked));

        window.AskToClose();
        window.Close();

        await Assert.That(seen).IsEquivalentTo([CloseAsked, CloseAsked]);
    }

    /// <summary>Verifies that the window tells its states when it is shown, given or refused the keyboard, maximised or made to fill the screen, and only when they change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task States_AreToldWhenTheyChange()
    {
        using var window = new HeadlessWindow(Width, Height);
        var told = new List<WindowStates>();
        using var states = window.StateChanged.SubscribeSafe(told.Add);

        window.Show();
        window.Show();
        window.SetMaximized(true);
        window.SetMaximized(true);
        window.SetFullScreen(true);
        window.SetFullScreen(true);
        window.SetActive(false);
        window.SetFullScreen(false);
        window.SetMaximized(false);

        await Assert.That(window.IsShown).IsTrue();
        await Assert.That(told).IsEquivalentTo(
        [
            WindowStates.Active,
            WindowStates.Active | WindowStates.Maximized,
            WindowStates.Active | WindowStates.Maximized | WindowStates.FullScreen,
            WindowStates.Maximized | WindowStates.FullScreen,
            WindowStates.Maximized,
            WindowStates.None,
        ]);
    }

    /// <summary>Verifies that the window keeps its title, cursor, clipboard text and tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settings_AreKept()
    {
        using var window = new HeadlessWindow(Width, Height);
        var tree = new ListedTree();

        window.SetTitle("Reader");
        window.SetCursor(PointerCursor.Text);
        window.SetClipboardText(Copied);
        window.Attach(tree);

        await Assert.That(window.Title).IsEqualTo("Reader");
        await Assert.That(window.Cursor).IsEqualTo(PointerCursor.Text);
        await Assert.That(window.GetClipboardText()).IsEqualTo(Copied);
        await Assert.That(window.ClipboardText).IsEqualTo(Copied);
        await Assert.That(window.Tree).IsSameReferenceAs((IAccessibleTree)tree);
    }

    /// <summary>Verifies that a new size is published once, in device pixels, whether set directly or in logical units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_PublishesANewSizeOnce()
    {
        const double scale = 2;
        using var window = new HeadlessWindow(Width, Height, scale);
        var sizes = new List<SurfaceSize>();
        using var resized = window.Resized.SubscribeSafe(sizes.Add);

        window.Resize(Width, Height);
        window.Resize(Width + 1, Height + 1);
        window.SetSize(Width, Height);
        window.SetSize(0, 0);

        SurfaceSize[] expected = [new(Width + 1, Height + 1), new(Width * (int)scale, Height * (int)scale), new(1, 1)];
        await Assert.That(sizes).IsEquivalentTo(expected);
        await Assert.That(window.FramePixels.Length).IsEqualTo(sizeof(uint));
    }

    /// <summary>Verifies that a pump draws a frame only when one was asked for, and only once for each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpEvents_DrawsAFrameThatWasAskedFor()
    {
        using var window = new HeadlessWindow(Width, Height);
        var exposed = 0;
        using var frames = window.Exposed.SubscribeSafe(_ => exposed++);

        window.PumpEvents(0);
        window.PumpEvents(1);
        window.RequestFrame();
        var pending = window.IsFramePending;
        window.PumpEvents(LongMilliseconds);
        window.PumpEvents(0);

        await Assert.That(pending).IsTrue();
        await Assert.That(exposed).IsEqualTo(1);
        await Assert.That(window.FramesDrawn).IsEqualTo(1);
        await Assert.That(window.IsFramePending).IsFalse();
    }

    /// <summary>Verifies that a wake or a frame asked for from another thread ends a pump's wait.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpEvents_EndsItsWaitWhenWokenFromAnotherThread()
    {
        using var window = new HeadlessWindow(Width, Height);
        var started = Stopwatch.GetTimestamp();

        window.Wake();
        window.PumpEvents(LongMilliseconds);
        await using (new Timer(static state => ((HeadlessWindow)state!).RequestFrame(), window, 0, 1))
        {
            window.PumpEvents(LongMilliseconds);
        }

        await Assert.That(window.FramesDrawn).IsEqualTo(1);
        await Assert.That(Stopwatch.GetElapsedTime(started)).IsLessThan(TimeSpan.FromMilliseconds(LongMilliseconds));
    }

    /// <summary>Verifies that frames are kept apart by the delay asked for, and that a pump with too little time or a wake leaves the frame for later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpEvents_KeepsFramesApartByTheFrameDelay()
    {
        using var window = new HeadlessWindow(Width, Height);
        window.RequestFrame();
        window.PumpEvents(0);

        window.FrameDelay = TimeSpan.FromMilliseconds(Width);
        window.RequestFrame();
        window.PumpEvents(LongMilliseconds);
        var afterShortDelay = window.FramesDrawn;
        window.FrameDelay = TimeSpan.FromMilliseconds(LongMilliseconds);
        window.RequestFrame();
        window.PumpEvents(0);
        window.PumpEvents(1);
        await using (new Timer(static state => ((HeadlessWindow)state!).Wake(), window, 0, 1))
        {
            window.PumpEvents(LongMilliseconds + LongMilliseconds);
        }

        var afterWaits = window.FramesDrawn;
        window.FrameDelay = TimeSpan.FromMilliseconds(1);
        window.PumpEvents(LongMilliseconds);

        await Assert.That(afterShortDelay).IsEqualTo(1 + 1);
        await Assert.That(afterWaits).IsEqualTo(1 + 1);
        await Assert.That(window.FramesDrawn).IsEqualTo(1 + 1 + 1);
    }

    /// <summary>Verifies that a disposed window draws nothing more, and that disposing twice and waking afterwards are harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_StopsTheWindow()
    {
        var window = new HeadlessWindow(Width, Height);
        var completed = 0;
        using var frames = window.Exposed.SubscribeSafe(static _ => { }, static _ => { }, () => completed++);

        window.Dispose();
        window.Dispose();
        window.RequestFrame();
        window.Wake();
        window.PumpEvents(LongMilliseconds);

        await Assert.That(completed).IsEqualTo(1);
        await Assert.That(window.FramesDrawn).IsEqualTo(0);
        await Assert.That(window.Backend.IsAlive).IsFalse();
    }

    /// <summary>Verifies the wait a frame still owes at the ends of its range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FrameWait_IsWhatIsLeftOfTheDelay()
    {
        var delay = TimeSpan.FromMilliseconds(Width);
        var passed = TimeSpan.FromMilliseconds(Height);

        await Assert.That(HeadlessWindow.FrameWait(delay, passed)).IsEqualTo(delay - passed);
        await Assert.That(HeadlessWindow.FrameWait(delay, delay)).IsEqualTo(TimeSpan.Zero);
        await Assert.That(HeadlessWindow.FrameWait(TimeSpan.Zero, passed)).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Fuzzes the wait a frame still owes: it is never negative, never longer than the delay, and with the time passed it makes up the delay.</summary>
    [Test]
    [Category("Fuzz")]
    public void FrameWait_AnyTimes_StaysWithinTheDelay() =>
        Gen.Select(Gen.Long[0, TimeSpan.TicksPerHour], Gen.Long[0, TimeSpan.TicksPerHour]).Sample(
            static (delayTicks, passedTicks) =>
            {
                var delay = TimeSpan.FromTicks(delayTicks);
                var passed = TimeSpan.FromTicks(passedTicks);
                var wait = HeadlessWindow.FrameWait(delay, passed);
                return wait >= TimeSpan.Zero && wait <= delay && (wait == TimeSpan.Zero ? passed >= delay : wait + passed == delay);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes sizes and input in any order: the window keeps the last size, publishes each input once and never fails.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnySizesAndInput_AreKeptAndPublished() =>
        Gen.Select(Gen.Int[1, Width], Gen.Int[1, Height], Gen.Int[int.MinValue, int.MaxValue]).Array[0, Height].Sample(
            static steps =>
            {
                var window = new HeadlessWindow(Width, Height);
                using var driven = new DrivenWindow(window);
                var moves = 0;
                using var moved = driven.PointerMoved.SubscribeSafe(_ => moves++);
                var size = window.ClientSize;
                foreach (var (width, height, place) in steps)
                {
                    window.Resize(width, height);
                    driven.SendPointerMove(new(place, -place, PointerButtons.None, KeyModifiers.None));
                    driven.RequestFrame();
                    driven.PumpEvents(0);
                    size = new(width, height);
                }

                return window.ClientSize == size && moves == steps.Length && window.FramesDrawn == steps.Length
                    && window.FramePixels.Length == size.Width * size.Height * sizeof(uint);
            },
            iter: FuzzCounts.CostlyIterations);
}
