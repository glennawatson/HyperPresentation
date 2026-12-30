// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// A canvas of a browser page as a window. A page cannot wait for events, so the window is not pumped by a loop: the page calls it
/// each time something waits, it publishes <see cref="Turned"/>, and whoever runs it answers with <see cref="PumpEvents"/>, as
/// <c>UiWindow.RunAsync</c> does. The runtime has one thread, the page's, and everything but <see cref="RequestFrame"/> and
/// <see cref="Wake"/> belongs to it. Those two may come from any thread a later runtime adds: off the page's thread they are posted to
/// the context the window was made on.
/// </summary>
[DebuggerDisplay("BrowserWindow: {ClientSize} at {Scale}")]
public sealed partial class BrowserWindow : IPlatformWindow
{
    /// <summary>The event records read from the page in one call.</summary>
    private const int RecordsPerRead = 64;

    /// <summary>The page's canvas.</summary>
    private readonly IBrowserCanvas _canvas;

    /// <summary>What the page tells the app of its person's preferences.</summary>
    private readonly BrowserSystemMonitor _monitor;

    /// <summary>The context of the page's thread when the window was made, or <see langword="null"/> where the runtime has one thread and so needs none.</summary>
    private readonly SynchronizationContext? _pageContext;

    /// <summary>The managed id of the page's thread.</summary>
    private readonly int _pageThread;

    /// <summary>The render backend the app's settings ask for, which a device made again is chosen by.</summary>
    private readonly RenderBackendPreference _preference;

    /// <summary>The text last copied or pasted, which stands for the clipboard a page may not read when it likes.</summary>
    private string? _clipboard;

    /// <summary>Whether the page is hidden.</summary>
    private bool _hidden;

    /// <summary>One while a frame is asked for and the page has not yet said the display is ready.</summary>
    private int _frameAsked;

    /// <summary>One once the window has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="BrowserWindow"/> class on the page's thread.</summary>
    /// <param name="canvas">The page's canvas, which the window now owns.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="accessibility">The bridge the window publishes through, which the caller owns.</param>
    public BrowserWindow(IBrowserCanvas canvas, RenderBackendPreference preference, IAccessibilityBridge accessibility)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(accessibility);
        _canvas = canvas;
        Accessibility = accessibility;
        _pageContext = SynchronizationContext.Current;
        _pageThread = Environment.CurrentManagedThreadId;
        Traits = BrowserTraits.For(canvas.IsApple);
        _monitor = new(canvas.ReadPreferences());
        var metrics = canvas.Measure();
        ClientSize = metrics.Size;
        Scale = metrics.Scale;
        _preference = preference;
        var choice = BrowserBackends.Choose(canvas, preference);
        Backend = choice.Backend;
        FellBack = choice.FellBack;
        Backend.Resize(ClientSize);
        canvas.Listen(OnTurn);
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize { get; private set; }

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin => default;

    /// <inheritdoc/>
    public long NativeHandle => 0;

    /// <inheritdoc/>
    public double Scale { get; private set; }

    /// <inheritdoc/>
    public PlatformTraits Traits { get; }

    /// <inheritdoc/>
    public IRenderBackend Backend { get; private set; }

    /// <summary>Gets a value indicating whether the GPU was asked for but the browser had none, so the CPU draws the window.</summary>
    public bool FellBack { get; private set; }

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility { get; }

    /// <inheritdoc/>
    public ISystemMonitor SystemMonitor => _monitor;

    /// <inheritdoc/>
    public bool IsFullScreen { get; private set; }

    /// <inheritdoc/>
    public bool IsActive { get; private set; }

    /// <summary>Gets each time the page has given the window something to read. Answer each one with <c>PumpEvents(0)</c>.</summary>
    public partial IObservable<RxVoid> Turned { get; }

    /// <inheritdoc/>
    public IObservable<RxVoid> Turns => Turned;

    /// <inheritdoc/>
    public partial IObservable<RxVoid> Exposed { get; }

    /// <inheritdoc/>
    public partial IObservable<SurfaceSize> Resized { get; }

    /// <inheritdoc/>
    public partial IObservable<RxVoid> CloseRequested { get; }

    /// <inheritdoc/>
    public partial IObservable<WindowStates> StateChanged { get; }

    /// <inheritdoc/>
    public partial IObservable<SurfaceSize> Reconnected { get; }

    /// <inheritdoc/>
    public IObservable<RxVoid> DisplaysChanged => ImmutableNeverSignal<RxVoid>.Instance;

    /// <inheritdoc/>
    public partial IObservable<KeyInput> KeyDown { get; }

    /// <inheritdoc/>
    public partial IObservable<KeyInput> KeyUp { get; }

    /// <inheritdoc/>
    public partial IObservable<TypedCharacter> TextInput { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerDown { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerUp { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerMoved { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerCancelled { get; }

    /// <inheritdoc/>
    public partial IObservable<RxVoid> PointerLeft { get; }

    /// <inheritdoc/>
    public partial IObservable<ScrollInput> Scrolled { get; }

    /// <inheritdoc/>
    public IObservable<SurroundingDeletion> SurroundingDeleted => ImmutableNeverSignal<SurroundingDeletion>.Instance;

    /// <inheritdoc/>
    public partial IObservable<TextComposition> Compositions { get; }

    /// <inheritdoc/>
    public IObservable<SurroundingSelection> SurroundingSelected => ImmutableNeverSignal<SurroundingSelection>.Instance;

    /// <inheritdoc/>
    public partial IObservable<string[]> FileDrops { get; }

    /// <inheritdoc/>
    public partial IObservable<DroppedFiles> Drops { get; }

    /// <inheritdoc/>
    public partial IObservable<string> PlaceChanged { get; }

    /// <inheritdoc/>
    public string Place => _canvas.Place;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTitle(string title) => _canvas.SetTitle(title);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetFullScreen(bool on) => _canvas.SetFullScreen(on);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Raise() => _canvas.Focus();

    /// <inheritdoc/>
    public void SetPlace(string place)
    {
        ArgumentNullException.ThrowIfNull(place);
        _canvas.SetPlace(place);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CloseRefused() => _canvas.KeepOpen();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AskToClose() => _closeRequested.OnNext(default);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetCursor(PointerCursor cursor) => _canvas.SetCursor(BrowserInput.CursorOf(cursor));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTextInputArea(in TextInputArea area) => _canvas.MoveTextInput(area);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StartTextInput(in TextInputState state) =>
        _canvas.StartTextInput(state.Caret, state.IsReadOnly ? string.Empty : BrowserInput.InputModeOf(state.Purpose));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => _canvas.StopTextInput();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]>? PickPaths(FilePickerRequest request) =>
        BrowserFilePicker.Pick(_canvas, request, Path.Combine(Path.GetTempPath(), "hyperpresentation-picked"));

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _clipboard = text;
        _canvas.SetClipboardText(text);
    }

    /// <summary>Reads the text last pasted into the page or copied by the app. A page may read the system clipboard only as a person pastes, so that is when the text is taken.</summary>
    /// <returns>The text, or <see langword="null"/> when nothing was pasted or copied yet.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => _clipboard;

    /// <inheritdoc/>
    public void RequestFrame()
    {
        if (Volatile.Read(ref _disposed) == 0 && Interlocked.Exchange(ref _frameAsked, 1) == 0)
        {
            OnPage(static canvas => canvas.RequestFrame());
        }
    }

    /// <inheritdoc/>
    public void Wake()
    {
        if (Volatile.Read(ref _disposed) == 0)
        {
            OnPage(static canvas => canvas.Wake());
        }
    }

    /// <summary>Reads what the page has for the window and publishes each thing on its observable. A page cannot wait, so this never does.</summary>
    /// <param name="timeoutMilliseconds">Not used: the page calls again when more waits.</param>
    public void PumpEvents(int timeoutMilliseconds)
    {
        Span<double> records = stackalloc double[BrowserEvent.Length * RecordsPerRead];
        while (Volatile.Read(ref _disposed) == 0)
        {
            var count = _canvas.ReadEvents(records);
            if (count <= 0)
            {
                break;
            }

            for (var at = 0; at + BrowserEvent.Length <= count && Volatile.Read(ref _disposed) == 0; at += BrowserEvent.Length)
            {
                Publish(BrowserEvent.Read(records.Slice(at, BrowserEvent.Length)));
            }
        }

        if (Volatile.Read(ref _disposed) == 0)
        {
            _canvas.ReleaseTexts();
        }
    }

    /// <inheritdoc/>
    public void Show()
    {
        _canvas.Focus();
        RequestFrame();
    }

    /// <summary>Does nothing: a page's tab is closed by its person, and the canvas is let go when the window is disposed.</summary>
    public void Close()
    {
        // The tab belongs to the browser.
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        CompleteObservables();
        _monitor.Dispose();
        Backend.Dispose();
        _canvas.Dispose();
    }

    /// <summary>Runs a call on the page's thread: at once when this is that thread, and otherwise through the context the window was made on.</summary>
    /// <param name="call">The call.</param>
    private void OnPage(Action<IBrowserCanvas> call)
    {
        if (Environment.CurrentManagedThreadId == _pageThread)
        {
            call(_canvas);
            return;
        }

        // A runtime with one thread never gets here. One with more gives the page's thread a context, which carries the call across.
        _pageContext?.Post(static state => ((PageCall)state!).Run(), new PageCall(call, _canvas));
    }

    /// <summary>Tells whoever runs the window that the page has something for it.</summary>
    private void OnTurn()
    {
        if (Volatile.Read(ref _disposed) == 0)
        {
            _turned.OnNext(default);
        }
    }

    /// <summary>Publishes one thing the page said happened.</summary>
    /// <param name="happened">The event.</param>
    private void Publish(in BrowserEvent happened)
    {
        var held = BrowserInput.Modifiers(happened.Fourth);
        var x = (int)happened.First;
        var y = (int)happened.Second;
        switch (happened.Kind)
        {
            case BrowserEventKind.Resize:
            {
                Resize(BrowserMetrics.From(happened.First, happened.Second, happened.Third));
                break;
            }

            case BrowserEventKind.PointerDown:
            {
                _pointerDown.OnNext(new(x, y, BrowserInput.Button(happened.Third), held));
                break;
            }

            case BrowserEventKind.PointerUp:
            {
                _pointerUp.OnNext(new(x, y, BrowserInput.Button(happened.Third), held));
                break;
            }

            case BrowserEventKind.PointerMove:
            {
                _pointerMoved.OnNext(new(x, y, BrowserInput.Held(happened.Third), held));
                break;
            }

            case BrowserEventKind.PointerLeave:
            {
                _pointerLeft.OnNext(default);
                break;
            }

            case BrowserEventKind.PointerCancel:
            {
                _pointerCancelled.OnNext(new(x, y, PointerButtons.None, KeyModifiers.None));
                break;
            }

            case BrowserEventKind.Wheel:
            {
                _scrolled.OnNext(new(happened.First, happened.Second, held));
                break;
            }

            default:
            {
                PublishState(happened, held);
                break;
            }
        }
    }

    /// <summary>Publishes a key, a frame or a change of the page's state.</summary>
    /// <param name="happened">The event.</param>
    /// <param name="held">The modifier keys held.</param>
    private void PublishState(in BrowserEvent happened, KeyModifiers held)
    {
        var on = happened.First > 0;
        switch (happened.Kind)
        {
            case BrowserEventKind.KeyDown:
            {
                PressKey(_canvas.TextOf((int)happened.First), held);
                break;
            }

            case BrowserEventKind.KeyUp:
            {
                _keyUp.OnNext(new(BrowserInput.KeyOf(_canvas.TextOf((int)happened.First)), held));
                break;
            }

            case BrowserEventKind.Frame:
            {
                Volatile.Write(ref _frameAsked, 0);
                _exposed.OnNext(default);
                break;
            }

            case BrowserEventKind.Active:
            {
                IsActive = on;
                TellStates();
                break;
            }

            case BrowserEventKind.Hidden:
            {
                _hidden = on;
                TellStates();
                break;
            }

            case BrowserEventKind.FullScreen:
            {
                IsFullScreen = on;
                TellStates();
                break;
            }

            case BrowserEventKind.Paste:
            {
                _clipboard = _canvas.TextOf((int)happened.First);
                break;
            }

            case BrowserEventKind.Preferences:
            {
                _monitor.Update(BrowserPreferences.From(on, happened.Second > 0, happened.Third > 0, _monitor.Preferences.Locale));
                break;
            }

            default:
            {
                PublishTextOrDevice(happened);
                break;
            }
        }
    }

    /// <summary>Publishes text an input method is building, text that arrived whole, or the GPU coming back.</summary>
    /// <param name="happened">The event.</param>
    private void PublishTextOrDevice(in BrowserEvent happened)
    {
        switch (happened.Kind)
        {
            case BrowserEventKind.ContextRestored:
            {
                Rebuild();
                break;
            }

            case BrowserEventKind.Composition:
            {
                _compositions.OnNext(new(_canvas.TextOf((int)happened.First), (int)happened.Second, (int)happened.Third));
                break;
            }

            case BrowserEventKind.TextCommitted:
            {
                foreach (var character in _canvas.TextOf((int)happened.First).EnumerateRunes())
                {
                    _textInput.OnNext(new(character, KeyModifiers.None));
                }

                break;
            }

            case BrowserEventKind.CloseAsked:
            {
                // Whoever runs the window answers before this returns: it closes, or it calls CloseRefused.
                _closeRequested.OnNext(default);
                break;
            }

            case BrowserEventKind.Drop:
            {
                // A page is never told where a dropped file is, so each is copied where the app can open it.
                var paths = BrowserFilePicker.Keep(_canvas.TakeDroppedFiles(), Path.Combine(Path.GetTempPath(), "hyperpresentation-dropped"));
                if (paths.Length > 0)
                {
                    _fileDrops.OnNext(paths);
                    _drops.OnNext(new(paths, new((int)happened.First, (int)happened.Second)));
                }

                break;
            }

            case BrowserEventKind.Place:
            {
                _placeChanged.OnNext(_canvas.Place);
                break;
            }

            default:
            {
                // A kind a later page writes is skipped.
                break;
            }
        }
    }

    /// <summary>
    /// Makes the backend again after the browser took the GPU away and gave it back, then tells whoever draws the window, who makes
    /// again what the old backend held.
    /// </summary>
    private void Rebuild()
    {
        // A canvas has one context, which the old device lets go of before the new one takes it.
        Backend.Dispose();
        var choice = BrowserBackends.Choose(_canvas, _preference);
        Backend = choice.Backend;
        FellBack = choice.FellBack;
        Backend.Resize(ClientSize);
        _reconnected.OnNext(ClientSize);
        _exposed.OnNext(default);
    }

    /// <summary>Publishes a key that went down, and the character it types when it types one.</summary>
    /// <param name="name">The page's name for the key.</param>
    /// <param name="held">The modifier keys held.</param>
    private void PressKey(string name, KeyModifiers held)
    {
        _keyDown.OnNext(new(BrowserInput.KeyOf(name), held));
        if (BrowserInput.TryTyped(name, held, out var character))
        {
            _textInput.OnNext(new(character, held));
        }
    }

    /// <summary>Takes the canvas's new size and scale, and publishes the size when it changed.</summary>
    /// <param name="metrics">The canvas as the page measured it.</param>
    private void Resize(BrowserMetrics metrics)
    {
        Scale = metrics.Scale;
        if (metrics.Size == ClientSize)
        {
            // A change of scale alone still needs a frame, which shows the controls at their new size.
            _exposed.OnNext(default);
            return;
        }

        ClientSize = metrics.Size;
        Backend.Resize(metrics.Size);
        _resized.OnNext(metrics.Size);
    }

    /// <summary>Publishes the states the window is in.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void TellStates() => _stateChanged.OnNext(WindowStateFlags.Of(maximized: false, IsFullScreen, IsActive, _hidden));

    /// <summary>A call waiting to run on the page's thread.</summary>
    /// <param name="Call">The call.</param>
    /// <param name="Canvas">The canvas it is made on.</param>
    private sealed record PageCall(Action<IBrowserCanvas> Call, IBrowserCanvas Canvas)
    {
        /// <summary>Makes the call.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Run() => Call(Canvas);
    }
}
