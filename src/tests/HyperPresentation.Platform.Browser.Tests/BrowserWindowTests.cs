// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that a browser window publishes what its page writes, asks the page for what it is told, and is run by the page's turns.</summary>
public sealed class BrowserWindowTests
{
    /// <summary>The x of a pointer event.</summary>
    private const int X = 10;

    /// <summary>The y of a pointer event.</summary>
    private const int Y = 20;

    /// <summary>The page's number for the second pointer button.</summary>
    private const double SecondButton = 2;

    /// <summary>The page's bits for the left and middle buttons held together.</summary>
    private const double LeftAndMiddleHeld = 5;

    /// <summary>The page's bits for Shift.</summary>
    private const double Shift = 1;

    /// <summary>The page's bits for Control.</summary>
    private const double Control = 2;

    /// <summary>A kind of event no version of the page writes.</summary>
    private const BrowserEventKind UnknownKind = (BrowserEventKind)99;

    /// <summary>A width the canvas is resized to.</summary>
    private const int NewWidth = 320;

    /// <summary>A height the canvas is resized to.</summary>
    private const int NewHeight = 240;

    /// <summary>A scale of a dense display.</summary>
    private const double DenseScale = 2;

    /// <summary>More events than one read of the page takes.</summary>
    private const int ManyEvents = 150;

    /// <summary>What the canvas notes when the window asks the page for a frame.</summary>
    private const string FrameCall = "frame";

    /// <summary>What a test notes when the window asks to be drawn.</summary>
    private const string ExposedNote = "exposed";

    /// <summary>How far a wheel turned.</summary>
    private const double Notches = -1.5;

    /// <summary>Verifies that a new window measures its canvas, draws on the GPU the canvas gives and listens to the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_MeasuresAndListens()
    {
        var device = new RecordingQuadDevice();
        var canvas = new FakeCanvas { Device = device, IsApple = true, Metrics = new(new(NewWidth, NewHeight), DenseScale) };
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Gpu, bridge);

        await Assert.That(window.ClientSize).IsEqualTo(canvas.Metrics.Size);
        await Assert.That(window.Scale).IsEqualTo(DenseScale);
        await Assert.That(window.Backend).IsTypeOf<WebQuadBackend>();
        await Assert.That(window.FellBack).IsFalse();
        await Assert.That(device.Calls).Contains("resize 320 240");
        await Assert.That(canvas.IsListening).IsTrue();
        await Assert.That(window.Traits.Conventions).IsEqualTo(InputConventions.MacOS);
        await Assert.That(window.Traits.GpuBackend).IsEqualTo(RenderBackendKind.WebGl);
        await Assert.That(window.Accessibility).IsSameReferenceAs(bridge);
        await Assert.That(window.SystemMonitor.Preferences).IsEqualTo(canvas.Preferences);
        await Assert.That(window.NativeHandle).IsEqualTo(0);
        await Assert.That(window.ScreenOrigin).IsEqualTo(default(ScreenPoint));
        await Assert.That(window.IsActive || window.IsFullScreen).IsFalse();
        await Assert.That(((IPlatformWindow)window).HasSystemFrame).IsTrue();
    }

    /// <summary>Verifies that the CPU draws a window that asks for it, and one whose browser has no GPU, which is a fall back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_FallsBackToTheCpu()
    {
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var asked = new BrowserWindow(new FakeCanvas { Device = new() }, RenderBackendPreference.Cpu, bridge);
        var bare = new FakeCanvas();
        using var fell = new BrowserWindow(bare, RenderBackendPreference.Gpu, bridge);
        using (var pass = fell.Backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
        }

        await Assert.That(asked.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(asked.FellBack).IsFalse();
        await Assert.That(fell.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(fell.FellBack).IsTrue();
        await Assert.That(bare.Presented).Contains(bare.Metrics.Size);
        await Assert.That(fell.Traits.Conventions).IsEqualTo(InputConventions.Windows);
        await Assert.That(() => new BrowserWindow(null!, RenderBackendPreference.Gpu, bridge)).Throws<ArgumentNullException>();
        await Assert.That(static () => new BrowserWindow(new FakeCanvas(), RenderBackendPreference.Gpu, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that each call from the page is published as a turn, on the same observable the window contract names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Turn_IsPublished()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var turns = 0;
        using var following = window.Turns.SubscribeSafe(_ => turns++);
        canvas.Turn();
        canvas.Turn();
        var before = turns;
        window.Dispose();
        canvas.Turn();

        await Assert.That(before).IsEqualTo(1 + 1);
        await Assert.That(turns).IsEqualTo(before);
        await Assert.That(window.Turns).IsSameReferenceAs(window.Turned);
    }

    /// <summary>Verifies that pointer events are published with their place, button and modifiers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_PublishesPointerEvents()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var seen = new List<string>();
        using var down = window.PointerDown.SubscribeSafe(input => seen.Add($"down {input}"));
        using var up = window.PointerUp.SubscribeSafe(input => seen.Add($"up {input}"));
        using var moved = window.PointerMoved.SubscribeSafe(input => seen.Add($"move {input}"));
        using var cancelled = window.PointerCancelled.SubscribeSafe(input => seen.Add($"cancel {input}"));
        using var left = window.PointerLeft.SubscribeSafe(_ => seen.Add("left"));
        canvas.Queue(BrowserEventKind.PointerMove, X, Y, LeftAndMiddleHeld, Control);
        canvas.Queue(BrowserEventKind.PointerDown, X, Y, 0, Shift);
        canvas.Queue(BrowserEventKind.PointerUp, X, Y, SecondButton, 0);
        canvas.Queue(BrowserEventKind.PointerCancel, X, Y);
        canvas.Queue(BrowserEventKind.PointerLeave);
        window.PumpEvents(0);

        await Assert.That(seen[0]).IsEqualTo($"move {new PointerInput(X, Y, PointerButtons.Left | PointerButtons.Middle, KeyModifiers.Control)}");
        await Assert.That(seen[1]).IsEqualTo($"down {new PointerInput(X, Y, PointerButtons.Left, KeyModifiers.Shift)}");
        await Assert.That(seen).Contains($"up {new PointerInput(X, Y, PointerButtons.Right, KeyModifiers.None)}");
        await Assert.That(seen).Contains($"cancel {new PointerInput(X, Y, PointerButtons.None, KeyModifiers.None)}");
        await Assert.That(seen[^1]).IsEqualTo("left");
    }

    /// <summary>Verifies that a key is published by name, and as a typed character only when it types one with no shortcut key held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_PublishesKeysAndTypedCharacters()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var keys = new List<KeyInput>();
        var released = new List<KeyInput>();
        var typed = new StringBuilder();
        using var down = window.KeyDown.SubscribeSafe(keys.Add);
        using var up = window.KeyUp.SubscribeSafe(released.Add);
        using var text = window.TextInput.SubscribeSafe(character => typed.Append(character.Character.ToString()));
        canvas.Queue(BrowserEventKind.KeyDown, canvas.Text("a"), 0, 0, Shift);
        canvas.Queue(BrowserEventKind.KeyDown, canvas.Text("ArrowLeft"));
        canvas.Queue(BrowserEventKind.KeyDown, canvas.Text("c"), 0, 0, Control);
        canvas.Queue(BrowserEventKind.KeyUp, canvas.Text("c"), 0, 0, Control);
        window.PumpEvents(0);

        await Assert.That(keys).IsEquivalentTo([new KeyInput(Key.A, KeyModifiers.Shift), new KeyInput(Key.Left, KeyModifiers.None), new KeyInput(Key.C, KeyModifiers.Control)]);
        await Assert.That(released).IsEquivalentTo([new KeyInput(Key.C, KeyModifiers.Control)]);
        await Assert.That(typed.ToString()).IsEqualTo("a");
        await Assert.That(canvas.TextOf(0)).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a frame is asked of the page once until the page says the display is ready, which exposes the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestFrame_AsksOnceUntilTheFrameComes()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var exposed = 0;
        using var following = window.Exposed.SubscribeSafe(_ => exposed++);
        window.RequestFrame();
        window.RequestFrame();
        var asked = canvas.Calls.Count(static call => call == FrameCall);
        canvas.Queue(BrowserEventKind.Frame);
        window.PumpEvents(0);
        window.RequestFrame();

        await Assert.That(asked).IsEqualTo(1);
        await Assert.That(exposed).IsEqualTo(1);
        await Assert.That(canvas.Calls.Count(static call => call == FrameCall)).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a new size reaches the backend and is published, and that a new scale alone asks for a frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_PublishesANewSizeAndScale()
    {
        var device = new RecordingQuadDevice();
        var canvas = new FakeCanvas { Device = device };
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Gpu, bridge);
        var sizes = new List<SurfaceSize>();
        var exposed = 0;
        using var resized = window.Resized.SubscribeSafe(sizes.Add);
        using var following = window.Exposed.SubscribeSafe(_ => exposed++);
        canvas.Queue(BrowserEventKind.Resize, NewWidth, NewHeight, 1);
        canvas.Queue(BrowserEventKind.Resize, NewWidth, NewHeight, DenseScale);
        window.PumpEvents(0);

        await Assert.That(sizes).IsEquivalentTo([new SurfaceSize(NewWidth, NewHeight)]);
        await Assert.That(window.ClientSize).IsEqualTo(sizes[0]);
        await Assert.That(window.Scale).IsEqualTo(DenseScale);
        await Assert.That(exposed).IsEqualTo(1);
        await Assert.That(device.Calls[^1]).IsEqualTo("resize 320 240");
    }

    /// <summary>Verifies that the page is told of the control that takes text, and that what an input method builds and commits is published.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInput_GoesThroughThePagesInputMethod()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var heard = new List<string>();
        using var composing = window.Compositions.SubscribeSafe(composition => heard.Add($"composing [{composition.Text}] {composition.CursorStart} {composition.CursorEnd}"));
        using var typed = window.TextInput.SubscribeSafe(character => heard.Add($"typed {character.Character}"));
        var caret = new TextInputArea(X, Y, 1, Y);
        window.StartTextInput(new(caret, TextContentPurpose.Email, TextContentHints.None));
        window.StartTextInput(new(caret, TextContentPurpose.Normal, TextContentHints.None) { IsReadOnly = true });
        window.SetTextInputArea(caret);
        window.StopTextInput();
        canvas.Queue(BrowserEventKind.Composition, canvas.Text("ni"), 1 + 1, 1 + 1);
        canvas.Queue(BrowserEventKind.Composition, canvas.Text(string.Empty), -1, -1);
        canvas.Queue(BrowserEventKind.TextCommitted, canvas.Text("你😀"));
        window.PumpEvents(0);

        await Assert.That(canvas.Calls).Contains("text at 10 20 20 [email]");
        await Assert.That(canvas.Calls).Contains("text at 10 20 20 []");
        await Assert.That(canvas.Calls).Contains("caret at 10 20 20");
        await Assert.That(canvas.Calls).Contains("text stopped");
        await Assert.That(heard).IsEquivalentTo(["composing [ni] 2 2", "composing [] -1 -1", "typed 你", "typed 😀"]);
    }

    /// <summary>Verifies that a GPU the browser took away and gave back gets a new backend, which is told of before a frame is asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_MakesTheBackendAgainWhenTheGpuComesBack()
    {
        var lost = new RecordingQuadDevice();
        var canvas = new FakeCanvas { Device = lost };
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Gpu, bridge);
        var before = window.Backend;
        var told = new List<string>();
        using var reconnected = window.Reconnected.SubscribeSafe(size => told.Add($"reconnected {size.Width} {size.Height} {!ReferenceEquals(window.Backend, before)}"));
        using var exposed = window.Exposed.SubscribeSafe(_ => told.Add(ExposedNote));
        var restored = new RecordingQuadDevice();
        canvas.Device = restored;
        canvas.Queue(BrowserEventKind.ContextRestored);
        window.PumpEvents(0);
        canvas.Device = null;
        canvas.Queue(BrowserEventKind.ContextRestored);
        window.PumpEvents(0);

        await Assert.That(told).IsEquivalentTo(["reconnected 200 100 True", ExposedNote, "reconnected 200 100 True", ExposedNote]);
        await Assert.That(lost.IsDisposed && restored.IsDisposed).IsTrue();
        await Assert.That(restored.Calls).Contains("resize 200 100");
        await Assert.That(window.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(window.FellBack).IsTrue();
    }

    /// <summary>Verifies that the keyboard, the page being hidden and the full screen are published as the window's states.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_PublishesStates()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var states = new List<WindowStates>();
        using var following = window.StateChanged.SubscribeSafe(states.Add);
        canvas.Queue(BrowserEventKind.Active, 1);
        canvas.Queue(BrowserEventKind.FullScreen, 1);
        canvas.Queue(BrowserEventKind.Hidden, 1);
        canvas.Queue(BrowserEventKind.Active, 0);
        window.PumpEvents(0);

        var never = 0;
        using var reconnected = window.Reconnected.SubscribeSafe(_ => never++);
        using var displays = window.DisplaysChanged.SubscribeSafe(_ => never++);
        using var deleted = window.SurroundingDeleted.SubscribeSafe(_ => never++);
        using var selected = window.SurroundingSelected.SubscribeSafe(_ => never++);

        await Assert.That(never).IsEqualTo(0);
        await Assert.That(states).IsEquivalentTo(
        [
            WindowStates.Active,
            WindowStates.Active | WindowStates.FullScreen,
            WindowStates.Active | WindowStates.FullScreen | WindowStates.Hidden,
            WindowStates.FullScreen | WindowStates.Hidden,
        ]);
        await Assert.That(window.IsActive).IsFalse();
        await Assert.That(window.IsFullScreen).IsTrue();
    }

    /// <summary>Verifies that a paste, a copy, the wheel and the person's preferences all reach the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_TakesPasteWheelAndPreferences()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var scrolls = new List<ScrollInput>();
        var preferences = new List<SystemPreferences>();
        using var scrolled = window.Scrolled.SubscribeSafe(scrolls.Add);
        using var preferred = window.SystemMonitor.PreferencesChanged.SubscribeSafe(preferences.Add);
        var before = window.GetClipboardText();
        window.SetClipboardText("copied");
        var copied = window.GetClipboardText();
        canvas.Queue(BrowserEventKind.Paste, canvas.Text("pasted"));
        canvas.Queue(BrowserEventKind.Wheel, 0, Notches, 0, Shift);
        canvas.Queue(BrowserEventKind.Preferences, 1, 0, 1);
        canvas.Queue(BrowserEventKind.Preferences, 1, 0, 1);
        canvas.Queue(UnknownKind, 1, 1, 1);
        window.PumpEvents(0);

        await Assert.That(before).IsNull();
        await Assert.That(copied).IsEqualTo("copied");
        await Assert.That(canvas.Calls).Contains("copy copied");
        await Assert.That(window.GetClipboardText()).IsEqualTo("pasted");
        await Assert.That(scrolls).IsEquivalentTo([new ScrollInput(0, Notches, KeyModifiers.Shift)]);
        await Assert.That(preferences).IsEquivalentTo([BrowserPreferences.From(dark: true, contrast: false, reducedMotion: true, "en-AU")]);
        await Assert.That(window.SystemMonitor.Preferences.Theme).IsEqualTo(SystemTheme.Dark);
        await Assert.That(() => window.SetClipboardText(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that more events than one read takes are all published by one pump.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_ReadsUntilThePageHasNoMore()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var moves = 0;
        using var moved = window.PointerMoved.SubscribeSafe(_ => moves++);
        for (var at = 0; at < ManyEvents; at++)
        {
            canvas.Queue(BrowserEventKind.PointerMove, at, at);
        }

        window.PumpEvents(0);

        await Assert.That(moves).IsEqualTo(ManyEvents);
    }

    /// <summary>Verifies that what the window is told goes to the page: its title, cursor, full screen, focus and wake.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_AskThePage()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var closes = 0;
        using var closing = window.CloseRequested.SubscribeSafe(_ => closes++);
        window.SetTitle("Title");
        window.SetCursor(PointerCursor.Hand);
        window.SetFullScreen(true);
        window.Raise();
        window.Wake();
        window.Show();
        window.AskToClose();
        window.Close();

        await Assert.That(string.Join(' ', canvas.Calls)).IsEqualTo("title Title cursor pointer fullscreen True focus wake focus frame");
        await Assert.That(closes).IsEqualTo(1);
    }

    /// <summary>Verifies that a disposed window lets go of its canvas and backend once, and asks the page for nothing more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LetsGoOnce()
    {
        var device = new RecordingQuadDevice();
        var canvas = new FakeCanvas { Device = device };
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        var window = new BrowserWindow(canvas, RenderBackendPreference.Gpu, bridge);
        window.Dispose();
        window.Dispose();
        canvas.Queue(BrowserEventKind.Frame);
        window.RequestFrame();
        window.Wake();
        window.PumpEvents(0);

        await Assert.That(canvas.IsDisposed).IsTrue();
        await Assert.That(device.IsDisposed).IsTrue();
        await Assert.That(canvas.Calls).IsEmpty();
    }

    /// <summary>Verifies that a frame asked for from another thread is carried to the page's thread by the context the window was made on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestFrame_FromAnotherThreadIsPosted()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        var context = new PostedCalls();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        BrowserWindow window;
        try
        {
            window = new(canvas, RenderBackendPreference.Cpu, bridge);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        using var plain = new BrowserWindow(new FakeCanvas(), RenderBackendPreference.Cpu, bridge);

        // A long running task gets a thread of its own, which is never the one the windows were made on.
        await Task.Factory.StartNew(
            static state =>
            {
                var (posts, drops) = ((BrowserWindow, BrowserWindow))state!;
                posts.RequestFrame();
                drops.Wake();
            },
            (window, plain),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        var before = canvas.Calls.Count;
        context.RunAll();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(canvas.Calls).IsEquivalentTo([FrameCall]);
        window.Dispose();
    }

    /// <summary>
    /// A context that keeps what is posted to it until a test runs it, as the page's thread would. It derives from
    /// <see cref="SynchronizationContext"/>, which .NET requires of a context.
    /// </summary>
    private sealed class PostedCalls : SynchronizationContext
    {
        /// <summary>The calls posted so far.</summary>
        private readonly List<(SendOrPostCallback Call, object? State)> _posted = [];

        /// <inheritdoc/>
        public override void Post(SendOrPostCallback d, object? state)
        {
            lock (_posted)
            {
                _posted.Add((d, state));
            }
        }

        /// <summary>Runs every call posted so far.</summary>
        public void RunAll()
        {
            (SendOrPostCallback Call, object? State)[] calls;
            lock (_posted)
            {
                calls = [.. _posted];
                _posted.Clear();
            }

            foreach (var (call, state) in calls)
            {
                call(state);
            }
        }
    }
}
