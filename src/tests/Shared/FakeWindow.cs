// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Testing;

/// <summary>A platform window that draws on the CPU backend and takes its events from the test.</summary>
[DebuggerDisplay("FakeWindow: {Title}")]
internal sealed class FakeWindow : IPlatformWindow, IAccessibilityBridge
{
    /// <summary>The input method's compositions.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>The backend.</summary>
    private CpuRenderBackend _backend = new(static (_, _, _) => { });

    /// <summary>Initializes a new instance of the <see cref="FakeWindow"/> class.</summary>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    internal FakeWindow(int width, int height)
    {
        ClientSize = new(width, height);
        _backend.Resize(ClientSize);
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize { get; set; }

    /// <inheritdoc/>
    public bool IsMaximized { get; set; }

    /// <inheritdoc/>
    public bool IsFullScreen { get; set; }

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin { get; set; }

    /// <inheritdoc/>
    public long NativeHandle { get; set; }

    /// <inheritdoc/>
    public bool IsActive { get; set; }

    /// <inheritdoc/>
    public double Scale { get; set; } = 1;

    /// <inheritdoc/>
    public PlatformTraits Traits { get; set; } = new(InputConventions.Gnome, RenderBackendKind.Vulkan);

    /// <inheritdoc/>
    public IRenderBackend Backend => ReportedKind is { } kind ? new KindedBackend(_backend, kind) : _backend;

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility => HasBridge ? this : null!;

    /// <inheritdoc/>
    public ISystemMonitor? SystemMonitor => Monitor;

    /// <inheritdoc/>
    public IObservable<TextComposition> Compositions => _compositions;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive { get; init; } = true;

    /// <summary>Gets the number of closes the window was told were refused.</summary>
    public int ClosesRefused { get; private set; }

    /// <inheritdoc/>
    public IObservable<RxVoid>? Turns => TurnsFromSystem;

    /// <summary>Gets the signal of the window needing to be drawn.</summary>
    internal Signal<RxVoid> Exposed { get; } = new();

    /// <summary>Gets the signal of a new size.</summary>
    internal Signal<SurfaceSize> Resized { get; } = new();

    /// <summary>Gets the signal of a request to close.</summary>
    internal Signal<RxVoid> CloseRequested { get; } = new();

    /// <summary>Gets the signal of new states.</summary>
    internal Signal<WindowStates> StateChanged { get; } = new();

    /// <summary>Gets the signal of the window rebuilt on a new connection.</summary>
    internal Signal<SurfaceSize> Reconnected { get; } = new();

    /// <summary>Gets the signal of a change of displays.</summary>
    internal Signal<RxVoid> DisplaysChanged { get; } = new();

    /// <summary>Gets the signal of a key going down.</summary>
    internal Signal<KeyInput> KeyDown { get; } = new();

    /// <summary>Gets the signal of a key coming up.</summary>
    internal Signal<KeyInput> KeyUp { get; } = new();

    /// <summary>Gets the signal of a character typed.</summary>
    internal Signal<TypedCharacter> TextInput { get; } = new();

    /// <summary>Gets the signal of a button going down.</summary>
    internal Signal<PointerInput> PointerDown { get; } = new();

    /// <summary>Gets the signal of a button coming up.</summary>
    internal Signal<PointerInput> PointerUp { get; } = new();

    /// <summary>Gets the signal of a move of the pointer.</summary>
    internal Signal<PointerInput> PointerMoved { get; } = new();

    /// <summary>Gets the signal of a press that ended without its button coming up.</summary>
    internal Signal<PointerInput> PointerCancelled { get; } = new();

    /// <summary>Gets the signal of the pointer leaving.</summary>
    internal Signal<RxVoid> PointerLeft { get; } = new();

    /// <summary>Gets the signal of a turn of the wheel.</summary>
    internal Signal<ScrollInput> Scrolled { get; } = new();

    /// <summary>Gets the signal of text an input method takes away.</summary>
    internal Signal<SurroundingDeletion> SurroundingDeleted { get; } = new();

    /// <summary>Gets the signal of text an input method selects.</summary>
    internal Signal<SurroundingSelection> SurroundingSelected { get; } = new();

    /// <summary>Gets or sets what hears the system, or <see langword="null"/> for a window that hears nothing.</summary>
    internal ISystemMonitor? Monitor { get; set; }

    /// <summary>Gets the turns of a window whose system calls the program, or <see langword="null"/> for a window that is pumped.</summary>
    internal Signal<RxVoid>? TurnsFromSystem { get; init; }

    /// <summary>Gets or sets the kind of backend the window says it has, which draws on the CPU backend either way, or <see langword="null"/> for the real kind.</summary>
    internal RenderBackendKind? ReportedKind { get; set; }

    /// <summary>Gets or sets a value indicating whether the window has an accessibility bridge.</summary>
    internal bool HasBridge { get; set; } = true;

    /// <summary>Gets the size last asked for with <see cref="SetSize"/>.</summary>
    internal SurfaceSize AskedSize { get; private set; }

    /// <summary>Gets or sets what happens when the event loop is pumped, such as raising events.</summary>
    internal Action? WhenPumped { get; set; }

    /// <summary>Gets the number of times the event loop was pumped.</summary>
    internal int Pumped { get; private set; }

    /// <summary>Gets the number of times a post woke the window's wait for events; the test drives the window, so nothing waits.</summary>
    internal int Woken { get; private set; }

    /// <summary>Gets a value indicating whether the window was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <summary>Gets the CPU backend, to read the frame.</summary>
    internal CpuRenderBackend Cpu => _backend;

    /// <summary>Gets or sets the text on the test window's clipboard.</summary>
    internal string? ClipboardText { get; set; }

    /// <summary>Gets what the input method was told: a state for each control, and <see langword="null"/> for each time it was switched off.</summary>
    internal List<TextInputState?> TextInputs { get; } = [];

    /// <summary>Gets or sets the answer a system message box gives, or <see langword="null"/> for a window with no system message box.</summary>
    internal MessageResult? SystemAnswer { get; set; }

    /// <summary>Gets or sets the colour a system colour chooser gives, or <see langword="null"/> for a window with no system chooser.</summary>
    internal uint? SystemColor { get; set; }

    /// <summary>Gets or sets a value indicating whether the window offers a system file chooser.</summary>
    internal bool HasSystemFilePicker { get; set; }

    /// <summary>Gets the paths a system file chooser returns when <see cref="HasSystemFilePicker"/> is set.</summary>
    internal List<string> SystemPaths { get; } = [];

    /// <summary>Gets the messages shown as system message boxes.</summary>
    internal List<MessageRequest> SystemMessages { get; } = [];

    /// <summary>Gets the requests shown as system file choosers.</summary>
    internal List<FilePickerRequest> SystemFileRequests { get; } = [];

    /// <summary>Gets the full screen states asked for, in order.</summary>
    internal List<bool> FullScreenAsked { get; } = [];

    /// <summary>Gets what the window was asked to do about being maximized.</summary>
    internal List<bool> MaximizedAsked { get; } = [];

    /// <summary>Gets the title last set.</summary>
    internal string Title { get; private set; } = string.Empty;

    /// <summary>Gets the cursor last set.</summary>
    internal PointerCursor Cursor { get; private set; }

    /// <summary>Gets the number of frames asked for.</summary>
    internal int FramesAsked { get; private set; }

    /// <summary>Gets a value indicating whether the window was shown.</summary>
    internal bool Shown { get; private set; }

    /// <summary>Gets the tree attached for screen readers.</summary>
    internal IAccessibleTree? Tree { get; private set; }

    /// <inheritdoc/>
    IObservable<RxVoid> IPlatformWindow.Exposed => Exposed;

    /// <inheritdoc/>
    IObservable<SurfaceSize> IPlatformWindow.Resized => Resized;

    /// <inheritdoc/>
    IObservable<RxVoid> IPlatformWindow.CloseRequested => CloseRequested;

    /// <inheritdoc/>
    IObservable<WindowStates> IPlatformWindow.StateChanged => StateChanged;

    /// <inheritdoc/>
    IObservable<SurfaceSize> IPlatformWindow.Reconnected => Reconnected;

    /// <inheritdoc/>
    IObservable<RxVoid> IPlatformWindow.DisplaysChanged => DisplaysChanged;

    /// <inheritdoc/>
    IObservable<KeyInput> IPlatformWindow.KeyDown => KeyDown;

    /// <inheritdoc/>
    IObservable<KeyInput> IPlatformWindow.KeyUp => KeyUp;

    /// <inheritdoc/>
    IObservable<TypedCharacter> IPlatformWindow.TextInput => TextInput;

    /// <inheritdoc/>
    IObservable<PointerInput> IPlatformWindow.PointerDown => PointerDown;

    /// <inheritdoc/>
    IObservable<PointerInput> IPlatformWindow.PointerUp => PointerUp;

    /// <inheritdoc/>
    IObservable<PointerInput> IPlatformWindow.PointerMoved => PointerMoved;

    /// <inheritdoc/>
    IObservable<PointerInput> IPlatformWindow.PointerCancelled => PointerCancelled;

    /// <inheritdoc/>
    IObservable<RxVoid> IPlatformWindow.PointerLeft => PointerLeft;

    /// <inheritdoc/>
    IObservable<ScrollInput> IPlatformWindow.Scrolled => Scrolled;

    /// <inheritdoc/>
    IObservable<SurroundingDeletion> IPlatformWindow.SurroundingDeleted => SurroundingDeleted;

    /// <inheritdoc/>
    IObservable<SurroundingSelection> IPlatformWindow.SurroundingSelected => SurroundingSelected;

    /// <inheritdoc/>
    public void SetTitle(string title) => Title = title;

    /// <inheritdoc/>
    public void SetFullScreen(bool on) => FullScreenAsked.Add(on);

    /// <inheritdoc/>
    public void SetMaximized(bool on) => MaximizedAsked.Add(on);

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor) => Cursor = cursor;

    /// <inheritdoc/>
    public void SetClipboardText(string text) => ClipboardText = text;

    /// <inheritdoc/>
    public void StartTextInput(in TextInputState state) => TextInputs.Add(state);

    /// <inheritdoc/>
    public void StopTextInput() => TextInputs.Add(null);

    /// <inheritdoc/>
    public IObservable<uint>? PickColor(uint initial) => SystemColor is { } color ? Signal.Return(color) : null;

    /// <inheritdoc/>
    public IObservable<string[]>? PickPaths(FilePickerRequest request)
    {
        if (!HasSystemFilePicker)
        {
            return null;
        }

        SystemFileRequests.Add(request);
        return Signal.Return(SystemPaths.ToArray());
    }

    /// <inheritdoc/>
    public IObservable<MessageResult>? ShowMessage(MessageRequest request)
    {
        if (SystemAnswer is not { } answer)
        {
            return null;
        }

        SystemMessages.Add(request);
        return Signal.Return(answer);
    }

    /// <inheritdoc/>
    public string? GetClipboardText() => ClipboardText;

    /// <inheritdoc/>
    public void RequestFrame() => FramesAsked++;

    /// <inheritdoc/>
    public void Wake() => Woken++;

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds)
    {
        Pumped++;
        WhenPumped?.Invoke();
    }

    /// <inheritdoc/>
    public void SetSize(int width, int height) => AskedSize = new(width, height);

    /// <inheritdoc/>
    public void Show() => Shown = true;

    /// <inheritdoc/>
    public void Close() => CloseRequested.OnNext(default);

    /// <inheritdoc/>
    public void CloseRefused() => ClosesRefused++;

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree) => Tree = tree;

    /// <inheritdoc/>
    public void Dispose()
    {
        IsDisposed = true;
        Exposed.Dispose();
        Resized.Dispose();
        CloseRequested.Dispose();
        StateChanged.Dispose();
        Reconnected.Dispose();
        DisplaysChanged.Dispose();
        KeyDown.Dispose();
        KeyUp.Dispose();
        TextInput.Dispose();
        PointerDown.Dispose();
        PointerUp.Dispose();
        PointerMoved.Dispose();
        PointerCancelled.Dispose();
        PointerLeft.Dispose();
        Scrolled.Dispose();
        SurroundingDeleted.Dispose();
        SurroundingSelected.Dispose();
        _compositions.Dispose();
        _backend.Dispose();
    }

    /// <summary>Replaces the backend with a new one, as a fall back from the GPU does.</summary>
    internal void SwapBackend()
    {
        _backend.Dispose();
        _backend = new(static (_, _, _) => { });
        _backend.Resize(ClientSize);
    }

    /// <summary>Raises a composition, as an input method does.</summary>
    /// <param name="composition">The composition.</param>
    internal void Compose(TextComposition composition) => _compositions.OnNext(composition);

    /// <summary>A backend that gives the surfaces and frames of another and says it is of a given kind.</summary>
    /// <param name="inner">The backend that does the work.</param>
    /// <param name="kind">The kind it reports.</param>
    private sealed class KindedBackend(IRenderBackend inner, RenderBackendKind kind) : IRenderBackend
    {
        /// <inheritdoc/>
        public RenderBackendKind Kind => kind;

        /// <inheritdoc/>
        public IRenderSurfaceFactory Surfaces => inner.Surfaces;

        /// <inheritdoc/>
        public bool IsAlive => inner.IsAlive;

        /// <inheritdoc/>
        public void Resize(in SurfaceSize size) => inner.Resize(size);

        /// <inheritdoc/>
        public IFramePass BeginFrame() => inner.BeginFrame();

        /// <inheritdoc/>
        public void Dispose()
        {
            // The window owns the backend this one stands for.
        }
    }
}
