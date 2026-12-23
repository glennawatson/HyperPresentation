// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Automation;

/// <summary>
/// A window that needs no display: it draws on the CPU backend into memory and reads no keyboard or pointer. Put a
/// <see cref="DrivenWindow"/> in front of it to send it input. Everything but <see cref="RequestFrame"/> and <see cref="Wake"/>
/// belongs to the thread that calls <see cref="PumpEvents"/>.
/// </summary>
[DebuggerDisplay("HeadlessWindow: {Title}, {ClientSize}")]
public sealed partial class HeadlessWindow : IPlatformWindow, IAccessibilityBridge
{
    /// <summary>The backend the window draws on.</summary>
    private readonly CpuRenderBackend _backend = new(static (_, _, _) => { });

    /// <summary>Set when a frame is asked for or the window is woken, which ends a wait for events.</summary>
    private readonly ManualResetEventSlim _wake = new(false);

    /// <summary>One while a frame is asked for and not yet drawn.</summary>
    private int _frameAsked;

    /// <summary>When the last frame was drawn.</summary>
    private long _lastFrame;

    /// <summary>One once the window has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="HeadlessWindow"/> class at a scale of 1.</summary>
    /// <param name="width">The width of the drawing area in device pixels.</param>
    /// <param name="height">The height of the drawing area in device pixels.</param>
    public HeadlessWindow(int width, int height)
        : this(width, height, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HeadlessWindow"/> class.</summary>
    /// <param name="width">The width of the drawing area in device pixels.</param>
    /// <param name="height">The height of the drawing area in device pixels.</param>
    /// <param name="scale">The device pixels per logical pixel.</param>
    public HeadlessWindow(int width, int height, double scale)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
        ClientSize = new(width, height);
        Scale = scale;
        _backend.Resize(ClientSize);
    }

    /// <summary>Gets what the window tells the controls about its platform unless it is told otherwise: GNOME's keys and button order, drawn on the CPU.</summary>
    public static PlatformTraits DefaultTraits { get; } = new(InputConventions.Gnome, RenderBackendKind.Cpu);

    /// <inheritdoc/>
    public SurfaceSize ClientSize { get; private set; }

    /// <summary>Gets or sets where the window says its drawing area is on the screen: the screen's corner unless a test moves it.</summary>
    public ScreenPoint ScreenOrigin { get; set; }

    /// <inheritdoc/>
    public long NativeHandle => 0;

    /// <inheritdoc/>
    public double Scale { get; }

    /// <summary>Gets what the window tells the controls about its platform; set it to try another platform's keys and button order.</summary>
    public PlatformTraits Traits { get; init; } = DefaultTraits;

    /// <inheritdoc/>
    public IRenderBackend Backend => _backend;

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility => this;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive => true;

    /// <inheritdoc/>
    public bool IsMaximized { get; private set; }

    /// <inheritdoc/>
    public bool IsFullScreen { get; private set; }

    /// <inheritdoc/>
    public bool IsActive { get; private set; }

    /// <summary>Gets a value indicating whether the window was shown.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Gets the title last set.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Gets the pointer shape last set.</summary>
    public PointerCursor Cursor { get; private set; }

    /// <summary>Gets or sets the text on the window's own clipboard, which stands for the system's.</summary>
    public string? ClipboardText { get; set; }

    /// <summary>Gets the tree the window was given for screen readers, or <see langword="null"/> before it is attached.</summary>
    public IAccessibleTree? Tree { get; private set; }

    /// <summary>Gets a value indicating whether a frame is asked for and not yet drawn.</summary>
    public bool IsFramePending => Volatile.Read(ref _frameAsked) != 0;

    /// <summary>Gets the number of frames drawn so far.</summary>
    public int FramesDrawn { get; private set; }

    /// <summary>
    /// Gets or sets the least time between two frames, as a display's refresh gives a real window. Zero, the default, draws each
    /// frame as soon as it is asked for.
    /// </summary>
    public TimeSpan FrameDelay { get; set; }

    /// <summary>Gets the size of the frame and its line length.</summary>
    public PixelGrid FrameGrid => _backend.Grid;

    /// <summary>Gets the last frame drawn, as premultiplied BGRA.</summary>
    public ReadOnlySpan<byte> FramePixels => _backend.FramePixels;

    /// <inheritdoc/>
    public partial IObservable<RxVoid> Exposed { get; }

    /// <inheritdoc/>
    public partial IObservable<SurfaceSize> Resized { get; }

    /// <inheritdoc/>
    public partial IObservable<RxVoid> CloseRequested { get; }

    /// <inheritdoc/>
    public partial IObservable<WindowStates> StateChanged { get; }

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Reconnected => ImmutableNeverSignal<SurfaceSize>.Instance;

    /// <inheritdoc/>
    public IObservable<RxVoid> DisplaysChanged => ImmutableNeverSignal<RxVoid>.Instance;

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyDown => ImmutableNeverSignal<KeyInput>.Instance;

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyUp => ImmutableNeverSignal<KeyInput>.Instance;

    /// <inheritdoc/>
    public IObservable<TypedCharacter> TextInput => ImmutableNeverSignal<TypedCharacter>.Instance;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerDown => ImmutableNeverSignal<PointerInput>.Instance;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerUp => ImmutableNeverSignal<PointerInput>.Instance;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerMoved => ImmutableNeverSignal<PointerInput>.Instance;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerCancelled => ImmutableNeverSignal<PointerInput>.Instance;

    /// <inheritdoc/>
    public IObservable<RxVoid> PointerLeft => ImmutableNeverSignal<RxVoid>.Instance;

    /// <inheritdoc/>
    public IObservable<ScrollInput> Scrolled => ImmutableNeverSignal<ScrollInput>.Instance;

    /// <inheritdoc/>
    public IObservable<SurroundingDeletion> SurroundingDeleted => ImmutableNeverSignal<SurroundingDeletion>.Instance;

    /// <inheritdoc/>
    public IObservable<SurroundingSelection> SurroundingSelected => ImmutableNeverSignal<SurroundingSelection>.Instance;

    /// <summary>Gives the window the keyboard or takes it away, as a person does by choosing another window.</summary>
    /// <param name="active"><see langword="true"/> to give it the keyboard.</param>
    public void SetActive(bool active)
    {
        if (active == IsActive)
        {
            return;
        }

        IsActive = active;
        TellStates();
    }

    /// <summary>Changes the size of the drawing area, as a person does by dragging the window's edge.</summary>
    /// <param name="width">The new width in device pixels.</param>
    /// <param name="height">The new height in device pixels.</param>
    public void Resize(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var size = new SurfaceSize(width, height);
        if (size == ClientSize)
        {
            return;
        }

        ClientSize = size;
        _backend.Resize(size);
        _resized.OnNext(size);
    }

    /// <inheritdoc/>
    public void SetTitle(string title) => Title = title;

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        if (on == IsFullScreen)
        {
            return;
        }

        IsFullScreen = on;
        TellStates();
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on)
    {
        if (on == IsMaximized)
        {
            return;
        }

        IsMaximized = on;
        TellStates();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetSize(int width, int height) => Resize(Math.Max(1, (int)Math.Round(width * Scale)), Math.Max(1, (int)Math.Round(height * Scale)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AskToClose() => _closeRequested.OnNext(default);

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor) => Cursor = cursor;

    /// <inheritdoc/>
    public void SetClipboardText(string text) => ClipboardText = text;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => ClipboardText;

    /// <inheritdoc/>
    public void RequestFrame()
    {
        Volatile.Write(ref _frameAsked, 1);
        _wake.Set();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Wake() => _wake.Set();

    /// <summary>Waits for a frame to be asked for or the window to be woken, then draws the frame that is asked for by publishing <see cref="Exposed"/>.</summary>
    /// <param name="timeoutMilliseconds">The longest to wait, or 0 to only draw what is asked for.</param>
    public void PumpEvents(int timeoutMilliseconds)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        if (!IsFramePending && timeoutMilliseconds > 0)
        {
            _ = _wake.Wait(timeoutMilliseconds);
        }

        // Work posted after this reset is still run: the window's loop drains what is posted after each pump.
        _wake.Reset();
        if (!IsFramePending || !WaitUntilFrameIsDue(timeoutMilliseconds))
        {
            return;
        }

        Volatile.Write(ref _frameAsked, 0);
        _lastFrame = Stopwatch.GetTimestamp();
        FramesDrawn++;
        _exposed.OnNext(default);
    }

    /// <inheritdoc/>
    public void Show()
    {
        IsShown = true;
        SetActive(true);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => AskToClose();

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree) => Tree = tree;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        CompleteObservables();
        _backend.Dispose();

        // Setting a disposed event is harmless, so a late wake from another thread needs no guard.
        _wake.Dispose();
    }

    /// <summary>Works out how long a frame must still wait to keep <see cref="FrameDelay"/> from the frame before.</summary>
    /// <param name="delay">The least time between frames.</param>
    /// <param name="sinceLast">The time since the last frame.</param>
    /// <returns>The wait, or zero when the frame is due.</returns>
    internal static TimeSpan FrameWait(TimeSpan delay, TimeSpan sinceLast) => delay > sinceLast ? delay - sinceLast : TimeSpan.Zero;

    /// <summary>Waits out what is left of <see cref="FrameDelay"/>, for no longer than the pump may wait.</summary>
    /// <param name="timeoutMilliseconds">The longest the pump may wait.</param>
    /// <returns><see langword="true"/> when the frame is due; <see langword="false"/> when the pump ran out of time or was woken first.</returns>
    private bool WaitUntilFrameIsDue(int timeoutMilliseconds)
    {
        var wait = FrameWait(FrameDelay, Stopwatch.GetElapsedTime(_lastFrame));
        if (wait == TimeSpan.Zero)
        {
            return true;
        }

        // A pump with less time than the frame needs waits its whole time, so the window's loop does not spin until the frame is due.
        var patience = TimeSpan.FromMilliseconds(timeoutMilliseconds);
        return !_wake.Wait(patience < wait ? patience : wait) && patience >= wait;
    }

    /// <summary>Publishes the states the window is in.</summary>
    private void TellStates()
    {
        var states = IsMaximized ? WindowStates.Maximized : WindowStates.None;
        states |= IsFullScreen ? WindowStates.FullScreen : WindowStates.None;
        states |= IsActive ? WindowStates.Active : WindowStates.None;
        _stateChanged.OnNext(states);
    }
}
