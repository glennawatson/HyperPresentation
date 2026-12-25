// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.BrowserRun;

/// <summary>
/// Runs a real window on a canvas of the page, as an app does with <c>UiWindow.RunAsync</c>, and sends it a person's presses and keys
/// through the page's own events. The checks share one window and run in order.
/// </summary>
internal sealed class WindowChecks : IDisposable
{
    /// <summary>The id of the canvas the GPU window draws.</summary>
    private const string Canvas = "window";

    /// <summary>The id of the canvas the CPU window draws.</summary>
    private const string CpuCanvas = "window-cpu";

    /// <summary>The id of the canvas the WebGPU window draws.</summary>
    private const string WebGpuCanvas = "window-webgpu";

    /// <summary>The id of the canvas of the window whose WebGL context is taken away.</summary>
    private const string RecoverCanvas = "window-recover";

    /// <summary>The text an input method builds, and the text it settles on.</summary>
    private const string Building = "ni";

    /// <summary>The text an input method settles on.</summary>
    private const string Settled = "你";

    /// <summary>The selector that finds the window's button in the ARIA mirror.</summary>
    private const string GoButton = "[role=button][aria-label=Go]";

    /// <summary>The canvas's width in CSS pixels.</summary>
    private const int Width = 320;

    /// <summary>The canvas's height in CSS pixels.</summary>
    private const int Height = 200;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The colours a frame has when it shows nothing but a background and one flat shape. A drawn button with text has more.</summary>
    private const int FlatColours = 2;

    /// <summary>What a length is divided by to find its middle.</summary>
    private const double Halves = 2;

    /// <summary>The pixels between the places of a frame that are sampled.</summary>
    private const int SampleStep = 2;

    /// <summary>The pixels one notch of a wheel scrolls in the page.</summary>
    private const int NotchPixels = 100;

    /// <summary>How far a scroll may be from a whole notch.</summary>
    private const double NotchTolerance = 0.001;

    /// <summary>The alpha of an opaque pixel, in the low byte of a 0xRRGGBBAA number.</summary>
    private const int OpaqueAlpha = 0xFF;

    /// <summary>The text pasted into the window.</summary>
    private const string Pasted = "pasted text";

    /// <summary>The page's event for a finger going down.</summary>
    private const string PointerDownEvent = "pointerdown";

    /// <summary>The page's event for a finger moving.</summary>
    private const string PointerMoveEvent = "pointermove";

    /// <summary>The page's event for a finger lifting.</summary>
    private const string PointerUpEvent = "pointerup";

    /// <summary>The first finger down.</summary>
    private const int FirstFinger = 1;

    /// <summary>The second finger down.</summary>
    private const int SecondFinger = 2;

    /// <summary>The fingers of a pinch, which is also how many times as far apart they end.</summary>
    private const int FingerCount = 2;

    /// <summary>Where the first finger goes down, across the canvas.</summary>
    private const int FingerLeft = 100;

    /// <summary>Where the second finger goes down, across the canvas.</summary>
    private const int FingerRight = 180;

    /// <summary>Where both fingers go down, down the canvas.</summary>
    private const int FingerTop = 60;

    /// <summary>Where both fingers move to, down the canvas.</summary>
    private const int FingerLower = 120;

    /// <summary>What one wheel notch with Control held zooms a view by.</summary>
    private const double NotchZoom = 1.1;

    /// <summary>The keys pressed, in order.</summary>
    private static readonly Key[] PressedKeys = [Key.A, Key.Left];

    /// <summary>What the window logs.</summary>
    private readonly ListLogger _logger = new();

    /// <summary>Cancels the window's run.</summary>
    private readonly CancellationTokenSource _closing = new();

    /// <summary>The platform window.</summary>
    private readonly BrowserWindow _platform;

    /// <summary>The window.</summary>
    private readonly UiWindow _window;

    /// <summary>The button of the tree.</summary>
    private readonly Button _button = new() { Text = "Go" };

    /// <summary>The window's run.</summary>
    private readonly Task _run;

    /// <summary>The frames the page asked the window to draw.</summary>
    private int _frames;

    /// <summary>The times the button was clicked.</summary>
    private int _clicks;

    /// <summary>Initializes a new instance of the <see cref="WindowChecks"/> class, with its window open and running.</summary>
    /// <param name="preference">The render backend the window asks for.</param>
    internal WindowChecks(RenderBackendPreference preference)
    {
        PageMethods.AddCanvas(Canvas, Width, Height);
        var opened = BrowserPlatform.Open(PageCanvas.Attach(Canvas, keepsFrame: true), preference, _logger);
        _platform = (BrowserWindow)opened.Window;
        var column = new Column();
        column.Add(_button);
        _ = _button.Clicked.SubscribeSafe(_ => _clicks++);
        _ = _platform.Exposed.SubscribeSafe(_ => _frames++);
        _window = UiWindow.Attach(opened.Window, column, new("Browser run", 0, 0) { Logger = _logger }, opened);
        _run = _window.RunAsync(_closing.Token);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _window.Dispose();
        _closing.Dispose();
    }

    /// <summary>Opens the window and runs every check on it, in order. A window that cannot open is reported with its reason.</summary>
    /// <param name="report">The report each check writes its line in.</param>
    /// <returns>A task that completes when the checks have run.</returns>
    internal static async Task RunAllAsync(BrowserRunReport report)
    {
        try
        {
            // In a browser with no WebGL 2 the window is drawn on the CPU, so what does not need a GPU is still checked.
            var noWebGl = await DeviceChecks.MissingOfAsync(RenderBackendKind.WebGl);
            using var window = new WindowChecks(noWebGl.Length > 0 ? RenderBackendPreference.Cpu : RenderBackendPreference.Gpu);
            await Expect.EventuallyAsync(() => window._frames > 0, "the page should ask the window for a frame");
            await RunOrMissAsync(report, BrowserRunChecks.WindowDraws, noWebGl, window.DrawsAsync);
            await report.RunAsync(BrowserRunChecks.WindowClicks, window.ClicksAsync);
            await report.RunAsync(BrowserRunChecks.WindowMirrorsAria, window.MirrorsAriaAsync);
            await report.RunAsync(BrowserRunChecks.WindowKeys, window.KeysAsync);
            await report.RunAsync(BrowserRunChecks.WindowScrollsAndPastes, window.ScrollsAndPastesAsync);
            await report.RunAsync(BrowserRunChecks.WindowReadsTwoFingers, window.ReadsTwoFingersAsync);
            await report.RunAsync(BrowserRunChecks.WindowComposesText, window.ComposesTextAsync);
            await new RealInputChecks(Canvas, window._platform, window._button).RunAllAsync(report);
            await new PageEventChecks(Canvas, window._platform, window._window).RunAllAsync(report);
            await report.RunAsync(BrowserRunChecks.WindowDrawsOnCpu, DrawsOnCpuAsync);
            await RunOrMissAsync(report, BrowserRunChecks.WindowRecoversWebGl, noWebGl, RecoversWebGlAsync);
            await RunOrMissAsync(report, BrowserRunChecks.WindowDrawsOnWebGpu, await DeviceChecks.MissingOfAsync(RenderBackendKind.WebGpu), DrawsOnWebGpuAsync);

            await report.RunAsync(BrowserRunChecks.WindowCloses, window.ClosesAsync);
        }
        catch (Exception error)
        {
            // The window checks then have no line of their own, and this one says why.
            await report.RunAsync("window opens", () => Task.FromException(error));
        }
    }

    /// <summary>Opens a second window that asks for the CPU, and finds its frame on the 2D canvas.</summary>
    /// <returns>A task that completes when the frame was read.</returns>
    internal static Task DrawsOnCpuAsync() => DrawsOnAsync(CpuCanvas, RenderBackendPreference.Cpu, CheckCpuFrame);

    /// <summary>Opens a second window on WebGL, takes its context away and gives it back, and finds the window drawing again on a new device.</summary>
    /// <returns>A task that completes when the frame was read.</returns>
    internal static Task RecoversWebGlAsync() => DrawsOnAsync(RecoverCanvas, RenderBackendPreference.Gpu, CheckRecoveredFrame);

    /// <summary>Opens a second window that asks for WebGPU, and finds the button and its text in the frame it drew.</summary>
    /// <returns>A task that completes when the frame was read.</returns>
    internal static Task DrawsOnWebGpuAsync() => DrawsOnAsync(WebGpuCanvas, RenderBackendPreference.WebGpu, CheckWebGpuFrame);

    /// <summary>Waits for the page to call the window for a frame, and finds the button and its text in it.</summary>
    /// <returns>A task that completes when the frame was read.</returns>
    internal async Task DrawsAsync()
    {
        await Expect.EventuallyAsync(() => _frames > 0, "the page should ask the window for a frame");
        _logger.ExpectNone();
        Expect.That(_platform.Backend is WebQuadBackend { IsAlive: true }, "The window should draw on the GPU.");
        Expect.That(_platform.Turns is not null && !_run.IsCompleted, "The window should be run by the page's turns.");
        var size = _platform.ClientSize;
        var frame = new byte[size.Width * size.Height * BytesPerPixel];
        ((WebQuadBackend)_platform.Backend).ReadPixels(frame);
        var colours = Colours(frame);
        Expect.That(colours > FlatColours, $"The frame should show the button and its text, but has {colours} colours.");
        Expect.That(_button.Bounds is { Width: > 0, Height: > 0 }, "The button should have been laid out.");
    }

    /// <summary>Presses the button through the page's pointer events.</summary>
    /// <returns>A task that completes when the button was clicked.</returns>
    internal async Task ClicksAsync()
    {
        var bounds = _button.Bounds;
        PageMethods.Click(Canvas, (int)(bounds.X + (bounds.Width / Halves)), (int)(bounds.Y + (bounds.Height / Halves)));
        await Expect.EventuallyAsync(() => _clicks == 1, "the press should click the button");
        _logger.ExpectNone();
    }

    /// <summary>Finds the button in the ARIA mirror a screen reader is shown, and uses it there as a screen reader does.</summary>
    /// <returns>A task that completes when the button was clicked.</returns>
    internal async Task MirrorsAriaAsync()
    {
        var before = _clicks;
        Expect.That(PageMethods.AttributeOf(Canvas, "role") == "application", "The canvas should be an application to a screen reader.");
        Expect.That(PageMethods.CountInside(Canvas, GoButton) == 1, "The mirror should hold the button, named as it is drawn.");
        Expect.That(PageMethods.UseInside(Canvas, GoButton), "The mirror's button should be there to use.");
        await Expect.EventuallyAsync(() => _clicks == before + 1, "using the mirror's button should click the button");
        await Expect.EventuallyAsync(static () => PageMethods.AttributeOf(Canvas, "aria-activedescendant").Length > 0, "the canvas should say which element has the focus");
        _logger.ExpectNone();
    }

    /// <summary>
    /// Says a control takes text, and finds the keyboard in the page's text box, where an input method works. Then builds and settles
    /// text there as an input method does, and finds both in the window.
    /// </summary>
    /// <returns>A task that completes when the text arrived.</returns>
    internal async Task ComposesTextAsync()
    {
        var heard = new List<string>();
        using var composing = _platform.Compositions.SubscribeSafe(composition => heard.Add($"[{composition.Text}]"));
        using var typed = _platform.TextInput.SubscribeSafe(character => heard.Add(character.Character.ToString()));
        var bounds = _button.Bounds;
        PageMethods.Click(Canvas, (int)(bounds.X + (bounds.Width / Halves)), (int)(bounds.Y + (bounds.Height / Halves)));
        Expect.That(PageMethods.KeyboardOwner() == Canvas, $"A press should give the canvas the keyboard, not '{PageMethods.KeyboardOwner()}'.");

        // A headless browser whose own window has no focus tells the page of none, so the window may be active or not here.
        _platform.PumpEvents(0);
        var active = _platform.IsActive;
        var changes = 0;
        using var states = _platform.StateChanged.SubscribeSafe(_ => changes++);
        _platform.StartTextInput(new(new(0, 0, 1, 1), TextContentPurpose.Normal, TextContentHints.None));
        Expect.That(PageMethods.KeyboardOwner() == $"{Canvas}-text", $"A control that takes text should move the keyboard to the text box, not '{PageMethods.KeyboardOwner()}'.");
        PageMethods.Compose(Canvas, Building, Settled);
        await Expect.EventuallyAsync(() => heard.Count > 0 && heard[^1] == Settled, "the settled text should be typed");
        Expect.That(string.Join(' ', heard) == $"[] [{Building}] [] {Settled}", $"The text should be built, ended and typed, but was: {string.Join(' ', heard)}.");
        _platform.StopTextInput();
        Expect.That(PageMethods.KeyboardOwner() == Canvas, $"The canvas should have the keyboard back, not '{PageMethods.KeyboardOwner()}'.");
        _platform.PumpEvents(0);
        Expect.That(_platform.IsActive == active && changes == 0, $"Moving the keyboard to and from the text box should leave the window as active as it was, but its state changed {changes} times.");
        _logger.ExpectNone();
    }

    /// <summary>Presses keys through the page's key events, and finds each as a key and the letter as a typed character too.</summary>
    /// <returns>A task that completes when the keys arrived.</returns>
    internal async Task KeysAsync()
    {
        var keys = new List<Key>();
        var typed = new StringBuilder();
        using var down = _platform.KeyDown.SubscribeSafe(key => keys.Add(key.Key));
        using var text = _platform.TextInput.SubscribeSafe(character => typed.Append(character.Character.ToString()));
        PageMethods.PressKey(Canvas, "a");
        PageMethods.PressKey(Canvas, "ArrowLeft");
        await Expect.EventuallyAsync(() => keys.Count == PressedKeys.Length, "both keys should arrive");
        Expect.That(keys.SequenceEqual(PressedKeys), $"The keys were {string.Join(", ", keys)}.");
        Expect.That(typed.ToString() == "a", $"The typed text was \"{typed}\".");
    }

    /// <summary>Turns the wheel and pastes through the page's events.</summary>
    /// <returns>A task that completes when both arrived.</returns>
    internal async Task ScrollsAndPastesAsync()
    {
        var scrolls = new List<ScrollInput>();
        using var scrolled = _platform.Scrolled.SubscribeSafe(scrolls.Add);
        PageMethods.TurnWheel(Canvas, NotchPixels);
        await Expect.EventuallyAsync(() => scrolls.Count == 1, "the wheel should arrive");
        Expect.That(Math.Abs(scrolls[0].Up + 1) < NotchTolerance, $"One notch down should be -1 up, not {scrolls[0].Up}.");
        PageMethods.Paste(Canvas, Pasted);
        await Expect.EventuallyAsync(() => _platform.GetClipboardText() == Pasted, "the pasted text should be on the window's clipboard");
    }

    /// <summary>
    /// Puts two fingers on the canvas, moves them down together and then apart, and lifts them. The first finger's press is taken
    /// back, the move scrolls, the spread zooms as a wheel with Control held, and neither lift is a click. One finger alone is
    /// still a press.
    /// </summary>
    /// <returns>A task that completes when each arrived.</returns>
    internal async Task ReadsTwoFingersAsync()
    {
        var scrolls = new List<ScrollInput>();
        var (downs, ups, cancels) = (0, 0, 0);
        using var scrolled = _platform.Scrolled.SubscribeSafe(scrolls.Add);
        using var pressed = _platform.PointerDown.SubscribeSafe(_ => downs++);
        using var released = _platform.PointerUp.SubscribeSafe(_ => ups++);
        using var cancelled = _platform.PointerCancelled.SubscribeSafe(_ => cancels++);

        PageMethods.Touch(Canvas, PointerDownEvent, FirstFinger, FingerLeft, FingerTop);
        await Expect.EventuallyAsync(() => downs == 1, "one finger should be a press");
        PageMethods.Touch(Canvas, PointerDownEvent, SecondFinger, FingerRight, FingerTop);
        await Expect.EventuallyAsync(() => cancels == 1, "a second finger should take the first one's press back");
        Expect.That(downs == 1, "The second finger should not be a press.");

        PageMethods.Touch(Canvas, PointerMoveEvent, FirstFinger, FingerLeft, FingerLower);
        PageMethods.Touch(Canvas, PointerMoveEvent, SecondFinger, FingerRight, FingerLower);

        // The fingers move one after the other, so each move also changes how far apart they are, and the second undoes the first.
        await Expect.EventuallyAsync(() => scrolls.FindAll(IsPlain).Count == FingerCount, "two fingers moving together should scroll");
        Expect.That(scrolls.FindAll(IsPlain).TrueForAll(static scroll => scroll is { Up: > 0, Left: 0 }), "Fingers moving down should scroll up and not across.");
        var spread = 0.0;
        foreach (var scroll in scrolls.FindAll(IsZoom))
        {
            spread += scroll.Up;
        }

        Expect.That(Math.Abs(spread) < NotchTolerance, $"Fingers that end as far apart as they began should not have zoomed, but zoomed by {spread} notches.");

        var together = scrolls.Count;
        PageMethods.Touch(Canvas, PointerMoveEvent, SecondFinger, FingerLeft + ((FingerRight - FingerLeft) * FingerCount), FingerLower);
        await Expect.EventuallyAsync(() => scrolls.FindIndex(together, IsZoom) >= 0, "two fingers moving apart should zoom");
        var zoom = scrolls[scrolls.FindIndex(together, IsZoom)];
        Expect.That(Math.Abs(Math.Pow(NotchZoom, zoom.Up) - FingerCount) < NotchTolerance, $"Fingers twice as far apart should zoom by two, not by {Math.Pow(NotchZoom, zoom.Up)}.");

        PageMethods.Touch(Canvas, PointerUpEvent, SecondFinger, FingerRight, FingerLower);
        PageMethods.Touch(Canvas, PointerMoveEvent, FirstFinger, FingerLeft, FingerTop);
        PageMethods.Touch(Canvas, PointerUpEvent, FirstFinger, FingerLeft, FingerTop);
        PageMethods.Touch(Canvas, PointerDownEvent, FirstFinger, FingerLeft, FingerTop);
        PageMethods.Touch(Canvas, PointerUpEvent, FirstFinger, FingerLeft, FingerTop);
        await Expect.EventuallyAsync(() => ups == 1, "one finger lifting should be a release");
        Expect.That(downs == FingerCount, "Only the fingers that were alone should be presses.");
        _logger.ExpectNone();
    }

    /// <summary>Cancels the run, and finds the task complete and the window closed.</summary>
    /// <returns>A task that completes when the run ended.</returns>
    internal async Task ClosesAsync()
    {
        await _closing.CancelAsync();

        // The token that closes the window is cancelled by now, so the wait takes none.
        await _run.WaitAsync(Expect.Patience, CancellationToken.None);
        Expect.That(!_window.IsOpen, "The window should be closed.");
        _logger.ExpectNone();
    }

    /// <summary>Tells whether a scroll has no key held, as two fingers moving together scroll.</summary>
    /// <param name="scroll">The scroll.</param>
    /// <returns><see langword="true"/> when no key is held.</returns>
    private static bool IsPlain(ScrollInput scroll) => scroll.Held == KeyModifiers.None;

    /// <summary>Tells whether a scroll has Control held, as two fingers moving apart zoom.</summary>
    /// <param name="scroll">The scroll.</param>
    /// <returns><see langword="true"/> when Control is held.</returns>
    private static bool IsZoom(ScrollInput scroll) => scroll.Held == KeyModifiers.Control;

    /// <summary>Opens a window of one button on a canvas of its own, waits for its first frame, checks it and closes the window.</summary>
    /// <param name="canvas">The id of the canvas to add.</param>
    /// <param name="preference">What the window asks to be drawn with.</param>
    /// <param name="check">Checks the window once it has drawn a frame.</param>
    /// <returns>A task that completes when the window closed.</returns>
    private static async Task DrawsOnAsync(string canvas, RenderBackendPreference preference, Func<IPlatformWindow, Task> check)
    {
        PageMethods.AddCanvas(canvas, Width, Height);
        var logger = new ListLogger();
        var opened = BrowserPlatform.Open(PageCanvas.Attach(canvas, keepsFrame: true), preference, logger);
        var frames = 0;
        _ = opened.Window.Exposed.SubscribeSafe(_ => frames++);
        var column = new Column();
        column.Add(new Button { Text = "Go" });
        using var closing = new CancellationTokenSource();
        using var window = UiWindow.Attach(opened.Window, column, new($"Browser run on {preference}", 0, 0) { Logger = logger }, opened);
        var run = window.RunAsync(closing.Token);
        await Expect.EventuallyAsync(() => frames > 0, $"the page should ask the {preference} window for a frame");
        logger.ExpectNone();
        await check(opened.Window);
        await closing.CancelAsync();
        await run.WaitAsync(Expect.Patience);
    }

    /// <summary>Finds a window drawn by the CPU, with its frame on the 2D canvas.</summary>
    /// <param name="window">The window.</param>
    /// <returns>A completed task.</returns>
    private static Task CheckCpuFrame(IPlatformWindow window)
    {
        Expect.That(window.Backend is CpuRenderBackend, "The window should draw on the CPU.");
        var size = window.ClientSize;
        var corner = PageMethods.PixelOf(CpuCanvas, size.Width - 1, size.Height - 1);
        Expect.That((corner & OpaqueAlpha) == OpaqueAlpha, $"The 2D canvas should hold an opaque frame, but its corner is {corner:X8}.");
        var distinct = new HashSet<int>();
        for (var x = 0; x < size.Width; x += SampleStep)
        {
            for (var y = 0; y < size.Height; y += SampleStep)
            {
                _ = distinct.Add(PageMethods.PixelOf(CpuCanvas, x, y));
            }
        }

        Expect.That(distinct.Count > FlatColours, $"The CPU frame should show the button and its text, but has {distinct.Count} colours.");
        return Task.CompletedTask;
    }

    /// <summary>Finds a window drawn with WebGPU, with the button and its text in its frame.</summary>
    /// <param name="window">The window.</param>
    /// <returns>A task that completes when the frame was read back.</returns>
    private static async Task CheckWebGpuFrame(IPlatformWindow window)
    {
        Expect.That(window.Backend is WebQuadBackend { Kind: RenderBackendKind.WebGpu, IsAlive: true }, $"The window should draw with WebGPU, not {window.Backend.Kind}.");
        var size = window.ClientSize;
        var frame = new byte[size.Width * size.Height * BytesPerPixel];
        await ((WebQuadBackend)window.Backend).ReadPixelsAsync(frame, CancellationToken.None);
        var colours = Colours(frame);
        Expect.That(colours > FlatColours, $"The WebGPU frame should show the button and its text, but has {colours} colours.");
    }

    /// <summary>Runs a check, or notes why the browser cannot run it.</summary>
    /// <param name="report">The report the check writes its line in.</param>
    /// <param name="name">The check's name.</param>
    /// <param name="missing">Why the browser cannot run the check, or empty when it can.</param>
    /// <param name="check">The check.</param>
    /// <returns>A task that completes when the check has run or was noted.</returns>
    private static async Task RunOrMissAsync(BrowserRunReport report, string name, string missing, Func<Task> check)
    {
        if (missing.Length > 0)
        {
            report.Missing(name, missing);
            return;
        }

        await report.RunAsync(name, check);
    }

    /// <summary>Takes a window's WebGL context away and gives it back, and finds the window drawing again on a new device.</summary>
    /// <param name="window">The window.</param>
    /// <returns>A task that completes when the new frame was read.</returns>
    private static async Task CheckRecoveredFrame(IPlatformWindow window)
    {
        var before = window.Backend;
        var reconnects = 0;
        using var following = window.Reconnected.SubscribeSafe(_ => reconnects++);
        Expect.That(PageMethods.LoseAndRestoreWebGl(RecoverCanvas), "The browser should be able to take a WebGL context away.");
        await Expect.EventuallyAsync(() => reconnects == 1, "the window should make its backend again when the context comes back");
        Expect.That(!ReferenceEquals(window.Backend, before), "The window should have a new backend.");
        Expect.That(window.Backend is WebQuadBackend { Kind: RenderBackendKind.WebGl, IsAlive: true }, $"The new backend should draw with WebGL, not {window.Backend.Kind}.");
        var size = window.ClientSize;
        var frame = new byte[size.Width * size.Height * BytesPerPixel];
        await Expect.EventuallyAsync(
            () =>
            {
                ((WebQuadBackend)window.Backend).ReadPixels(frame);
                return Colours(frame) > FlatColours;
            },
            "the window should draw the button and its text on the new device");
    }

    /// <summary>Counts the different colours of a frame.</summary>
    /// <param name="frame">The frame as four bytes for each pixel.</param>
    /// <returns>The number of colours.</returns>
    private static int Colours(ReadOnlySpan<byte> frame)
    {
        var colours = new HashSet<uint>();
        foreach (var pixel in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(frame))
        {
            _ = colours.Add(pixel);
        }

        return colours.Count;
    }
}
