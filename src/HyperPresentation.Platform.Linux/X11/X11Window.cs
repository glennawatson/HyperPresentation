// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// A native X11 window that draws the app's canvas through a render backend and reports its input as observables.
/// Dispose the window to close its connection to the X server. A window that is never disposed keeps the connection open until the process ends,
/// because closing it from a finalizer could free the display before the Vulkan surface that was made on it.
/// </summary>
[DebuggerDisplay("X11Window: {ClientSize}")]
public sealed class X11Window : IPlatformWindow
{
    /// <summary>The X11 event type for a changed property.</summary>
    private const int PropertyNotifyType = 28;

    /// <summary>The offset of the key code in an XKeyEvent.</summary>
    private const int KeyCodeOffset = 84;

    /// <summary>The offset of the window in an XPropertyEvent.</summary>
    private const int PropertyWindowOffset = 32;

    /// <summary>The offset of the atom in an XPropertyEvent.</summary>
    private const int PropertyAtomOffset = 40;

    /// <summary>The most of the resource text read, in 32-bit units.</summary>
    private const nint MaxResourceUnits = 1 << 16;

    /// <summary>The bits of one element of a property that holds text.</summary>
    private const int ByteFormat = 8;

    /// <summary>The smallest change of scale that is followed.</summary>
    private const double ScaleStep = 0.01;

    /// <summary>The numbers of an XSizeHints: its flags as two, and the rest.</summary>
    private const int SizeHintsInts = 20;

    /// <summary>The XSizeHints flags USPosition, PPosition and PWinGravity.</summary>
    private const int UserAndProgramPositionGravity = 1 | (1 << 2) | (1 << 9);

    /// <summary>Where the gravity is in an XSizeHints.</summary>
    private const int GravityPlace = 18;

    /// <summary>The gravity that places a window's drawing area, not its frame, where it is asked.</summary>
    private const int StaticGravity = 10;

    /// <summary>The size of an XEvent union in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The connections tried before a lost window is given up.</summary>
    private const int ReconnectAttempts = 3;

    /// <summary>The sessions that may fail one after another before a lost window is given up.</summary>
    private const int MostFailedRebuilds = 3;

    /// <summary>Signals that part of the window needs drawing again.</summary>
    private readonly Signal<RxVoid> _exposed = new();

    /// <summary>Signals the drawing area's new size.</summary>
    private readonly Signal<SurfaceSize> _resized = new();

    /// <summary>Signals that the user asked to close the window.</summary>
    private readonly Signal<RxVoid> _closeRequested = new();

    /// <summary>Signals the window's new states.</summary>
    private readonly Signal<WindowStates> _stateChanged = new();

    /// <summary>Signals that the window was rebuilt, with its size.</summary>
    private readonly Signal<SurfaceSize> _reconnected = new();

    /// <summary>Signals that a display was added, removed or rearranged.</summary>
    private readonly Signal<RxVoid> _displaysChanged = new();

    /// <summary>Signals each key going down.</summary>
    private readonly Signal<KeyInput> _keyDown = new();

    /// <summary>Signals each key coming up.</summary>
    private readonly Signal<KeyInput> _keyUp = new();

    /// <summary>Signals each character typed.</summary>
    private readonly Signal<TypedCharacter> _textInput = new();

    /// <summary>Signals each pointer button going down.</summary>
    private readonly Signal<PointerInput> _pointerDown = new();

    /// <summary>Signals each pointer button coming up.</summary>
    private readonly Signal<PointerInput> _pointerUp = new();

    /// <summary>Signals each move of the pointer.</summary>
    private readonly Signal<PointerInput> _pointerMoved = new();

    /// <summary>Signals each press that ended without its button coming up.</summary>
    private readonly Signal<PointerInput> _pointerCancelled = new();

    /// <summary>Signals the pointer leaving the drawing area.</summary>
    private readonly Signal<RxVoid> _pointerLeft = new();

    /// <summary>Signals each turn of the wheel.</summary>
    private readonly Signal<ScrollInput> _scrolled = new();

    /// <summary>Signals the text an input method takes away beside the cursor.</summary>
    private readonly Signal<SurroundingDeletion> _surroundingDeleted = new();

    /// <summary>Signals the text an input method selects.</summary>
    private readonly Signal<SurroundingSelection> _surroundingSelected = new();

    /// <summary>Makes the backend that replaces a lost one.</summary>
    private readonly BackendRecovery _recovery = new();

    /// <summary>Carries the files dropped on the window, on the thread that pumps it.</summary>
    private readonly Signal<string[]> _drops = new();

    /// <summary>Carries the files dropped on the window with the place they were dropped, on the thread that pumps it.</summary>
    private readonly Signal<DroppedFiles> _droppedFiles = new();

    /// <summary>The wake-up that ends a wait for events.</summary>
    private readonly EventWake _wake;

    /// <summary>Carries the input method's compositions, whichever session made them.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>The app's id, which names the class of each session's window.</summary>
    private readonly string _applicationId;

    /// <summary>The display's name, or <see langword="null"/> for the one the environment names.</summary>
    private readonly string? _displayName;

    /// <summary>Where errors go.</summary>
    private readonly ILogger _logger;

    /// <summary>How long the server and the input method may take.</summary>
    private readonly X11Patience _patience;

    /// <summary>The render backend the settings ask for.</summary>
    private readonly RenderBackendPreference _preference;

    /// <summary>The pointer press, which a rebuilt window takes up again.</summary>
    private readonly X11Press _press = new();

    /// <summary>Everything of the window that is on the connection.</summary>
    private X11Session _session;

    /// <summary>Forwards the session's compositions.</summary>
    private IDisposable _composing;

    /// <summary>Looks for a server after the connection is lost.</summary>
    private X11Reconnect? _reconnect;

    /// <summary>The sessions that have failed one after another.</summary>
    private int _failedRebuilds;

    /// <summary>When the session was made.</summary>
    private long _sessionStarted;

    /// <summary>The size to make the window again: the last one while neither maximised nor full screen.</summary>
    private SurfaceSize _restoreSize;

    /// <summary>The maximised and full screen states the window is to have.</summary>
    private WindowStates _wanted;

    /// <summary>The title last set.</summary>
    private string? _title;

    /// <summary>Whether the window has been shown.</summary>
    private bool _shown;

    /// <summary>Where the window was when it was last neither maximised nor full screen.</summary>
    private ScreenPoint? _restorePosition;

    /// <summary>The pointer shape last set.</summary>
    private PointerCursor _cursor;

    /// <summary>Where the input method was last told to draw.</summary>
    private TextInputArea? _textArea;

    /// <summary>The device pixels of one layout unit, from the desktop's text scaling setting, which is followed while the window is open.</summary>
    private double _scale;

    /// <summary>The states the window was last reported to be in.</summary>
    private WindowStates _states;

    /// <summary>Where the drag was when the last position step arrived.</summary>
    private DropPosition _dropPoint;

    /// <summary>The size the platform layer last reported or was created with.</summary>
    private SurfaceSize _size;

    /// <summary>Where the drawing area is on the screen. Asking the server waits for its answer, so it is asked only when the server reports a move or a new size.</summary>
    private ScreenPoint _origin;

    /// <summary>The drag that is over the window now, or none.</summary>
    private X11DropOffer _offer;

    /// <summary>One when a frame was asked for and not yet reported.</summary>
    private int _frameWanted;

    /// <summary>A Vulkan context handed to the constructor, until the backend takes it.</summary>
    private VulkanContext? _gpu;

    /// <summary>Hears the system, made when first asked for.</summary>
    private LinuxSystemMonitor? _systemMonitor;

    /// <summary>One once the window is disposed.</summary>
    private int _disposed;

    /// <summary>Whether the loss of the connection has been reported.</summary>
    private bool _lossReported;

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to AT-SPI.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    public X11Window(RenderBackendPreference preference, IAccessibilityBridge accessibility)
        : this(preference, accessibility, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to AT-SPI.</param>
    /// <param name="gpu">A Vulkan context already made for a window, which the window owns from here on, or <see langword="null"/> to make one when the GPU is asked for.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    public X11Window(RenderBackendPreference preference, IAccessibilityBridge accessibility, VulkanContext? gpu)
        : this(preference, accessibility, gpu, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class on a named X server.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to AT-SPI.</param>
    /// <param name="gpu">A Vulkan context already made for a window, or <see langword="null"/>.</param>
    /// <param name="displayName">The name of the X server, such as <c>:0</c>, or <see langword="null"/> for the one the environment names.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    public X11Window(RenderBackendPreference preference, IAccessibilityBridge accessibility, VulkanContext? gpu, string? displayName)
        : this(preference, accessibility, gpu, displayName, NullLogger.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class on a named X server, reporting the errors the server sends to a logger.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to AT-SPI.</param>
    /// <param name="gpu">A Vulkan context already made for a window, or <see langword="null"/>.</param>
    /// <param name="displayName">The name of the X server, such as <c>:0</c>, or <see langword="null"/> for the one the environment names.</param>
    /// <param name="logger">Where the errors the X server reports for the window's requests go.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    public X11Window(RenderBackendPreference preference, IAccessibilityBridge accessibility, VulkanContext? gpu, string? displayName, ILogger logger)
        : this(preference, accessibility, gpu, displayName, logger, X11Patience.Standard)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class with its own limits on waiting.</summary>
    /// <param name="preference">How to choose the render backend.</param>
    /// <param name="accessibility">The accessibility bridge.</param>
    /// <param name="gpu">A Vulkan context to draw with, or <see langword="null"/>.</param>
    /// <param name="displayName">The display, or <see langword="null"/> for the one the environment names.</param>
    /// <param name="logger">Receives errors.</param>
    /// <param name="patience">How long the server and the input method may take.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    internal X11Window(RenderBackendPreference preference, IAccessibilityBridge accessibility, VulkanContext? gpu, string? displayName, ILogger logger, X11Patience patience)
        : this(preference, accessibility, gpu, displayName, logger, patience, LinuxPlatform.ReadApplicationId(Assembly.GetEntryAssembly()))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11Window"/> class for a named app.</summary>
    /// <param name="preference">How to choose the render backend.</param>
    /// <param name="accessibility">The accessibility bridge.</param>
    /// <param name="gpu">A Vulkan context to draw with, or <see langword="null"/>.</param>
    /// <param name="displayName">The display, or <see langword="null"/> for the one the environment names.</param>
    /// <param name="logger">Receives errors.</param>
    /// <param name="patience">How long the server and the input method may take.</param>
    /// <param name="applicationId">The app's id, which names the window's class.</param>
    /// <exception cref="PlatformNotSupportedException">No X server could be reached.</exception>
    internal X11Window(
        RenderBackendPreference preference,
        IAccessibilityBridge accessibility,
        VulkanContext? gpu,
        string? displayName,
        ILogger logger,
        X11Patience patience,
        string applicationId)
    {
        ArgumentNullException.ThrowIfNull(accessibility);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        _applicationId = applicationId;
        Accessibility = accessibility;
        _gpu = gpu;
        _displayName = displayName;
        _logger = logger;
        _patience = patience;
        _wake = new();
        var opened = X11Display.Open(displayName);
        if (opened == 0)
        {
            _wake.Dispose();
            throw new PlatformNotSupportedException("No X server could be reached.");
        }

        _session = new(opened, displayName, default, logger, patience, applicationId);
        _sessionStarted = Stopwatch.GetTimestamp();
        _preference = preference;
        _scale = _session.Scale;
        _size = _session.Size;
        _restoreSize = _size;
        _composing = _session.InputMethod.Compositions.Subscribe(_compositions);
        Backend = MakeBackend();
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize => _size;

    /// <inheritdoc/>
    public double Scale => _scale;

    /// <inheritdoc/>
    public bool IsMaximized => IsReachable && X11WindowState.HasBoth(
        Display,
        (nint)_session.Ids.Window,
        (nint)_session.StateAtoms.State,
        (nint)_session.StateAtoms.MaximizedHorizontal,
        (nint)_session.StateAtoms.MaximizedVertical);

    /// <inheritdoc/>
    public bool IsFullScreen => IsReachable && (X11WindowState.Read(Display, (nint)_session.Ids.Window, in _session.StateAtoms) & WindowStates.FullScreen) != 0;

    /// <inheritdoc/>
    public bool IsActive => (_states & WindowStates.Active) != 0;

    /// <inheritdoc/>
    public long NativeHandle => _session.Ids.Window;

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin => _origin;

    /// <inheritdoc/>
    public PlatformTraits Traits { get; } = LinuxTraits.FromEnvironment();

    /// <inheritdoc/>
    public IRenderBackend Backend { get; private set; }

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility { get; }

    /// <inheritdoc/>
    public ISystemMonitor SystemMonitor => _systemMonitor ??= LinuxSystemMonitor.ForSession();

    /// <inheritdoc/>
    public IObservable<RxVoid> Exposed => _exposed;

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Resized => _resized;

    /// <inheritdoc/>
    public IObservable<RxVoid> CloseRequested => _closeRequested;

    /// <inheritdoc/>
    public IObservable<WindowStates> StateChanged => _stateChanged;

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Reconnected => _reconnected;

    /// <inheritdoc/>
    public IObservable<RxVoid> DisplaysChanged => _displaysChanged;

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyDown => _keyDown;

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyUp => _keyUp;

    /// <inheritdoc/>
    public IObservable<TypedCharacter> TextInput => _textInput;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerDown => _pointerDown;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerUp => _pointerUp;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerMoved => _pointerMoved;

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerCancelled => _pointerCancelled;

    /// <inheritdoc/>
    public IObservable<RxVoid> PointerLeft => _pointerLeft;

    /// <inheritdoc/>
    public IObservable<ScrollInput> Scrolled => _scrolled;

    /// <inheritdoc/>
    public IObservable<SurroundingDeletion> SurroundingDeleted => _surroundingDeleted;

    /// <inheritdoc/>
    public IObservable<SurroundingSelection> SurroundingSelected => _surroundingSelected;

    /// <inheritdoc/>
    public IObservable<string[]> FileDrops => _drops;

    /// <inheritdoc/>
    public IObservable<DroppedFiles> Drops => _droppedFiles;

    /// <inheritdoc/>
    public IObservable<TextComposition> Compositions => _compositions;

    /// <summary>Gets what is on the current connection.</summary>
    internal X11Session Session => _session;

    /// <summary>
    /// Gets the shape numbers in the standard X cursor font, by <see cref="PointerCursor"/> value:
    /// none, left pointer, hand, crosshair, text beam, four arrows, and the two-headed arrows across and down.
    /// </summary>
    private static ReadOnlySpan<uint> CursorShapes => [0x00, 0x44, 0x3C, 0x22, 0x98, 0x34, 0x6C, 0x74];

    /// <summary>
    /// Gets whether requests can be made. Xlib never empties the buffer of a lost connection, so requests made on one fill it, and the
    /// one that does not fit ends the process. What the app sets meanwhile is kept, and given to the next connection.
    /// </summary>
    private bool IsReachable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => !_session.Watch.Link.IsLost;
    }

    /// <summary>Gets the display connection.</summary>
    private nint Display
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _session.Display;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]>? PickPaths(FilePickerRequest request) => PortalFileChooser.Pick(request, string.Create(CultureInfo.InvariantCulture, $"x11:{NativeHandle:x}"));

    /// <inheritdoc/>
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _title = title;
        if (!IsReachable)
        {
            return;
        }

        _ = NativeMethods.XStoreName(Display, (nint)_session.Ids.Window, Encoding.UTF8.GetBytes($"{title}\0"));
        _ = NativeMethods.XFlush(Display);
    }

    /// <inheritdoc/>
    public void Raise()
    {
        if (IsReachable)
        {
            X11WindowState.Activate(Display, _session.Root, (nint)_session.Ids.Window, (nint)_session.StateAtoms.ActiveWindow);
        }
    }

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        Want(WindowStates.FullScreen, on);
        if (IsReachable)
        {
            X11WindowState.Change(Display, _session.Root, (nint)_session.Ids.Window, (nint)_session.StateAtoms.State, (nint)_session.StateAtoms.FullScreen, on);
        }
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on)
    {
        Want(WindowStates.Maximized, on);
        if (!IsReachable)
        {
            return;
        }

        // The window manager takes the two directions as two states.
        X11WindowState.Change(Display, _session.Root, (nint)_session.Ids.Window, (nint)_session.StateAtoms.State, (nint)_session.StateAtoms.MaximizedHorizontal, on);
        X11WindowState.Change(Display, _session.Root, (nint)_session.Ids.Window, (nint)_session.StateAtoms.State, (nint)_session.StateAtoms.MaximizedVertical, on);
    }

    /// <inheritdoc/>
    public void SetSize(int width, int height)
    {
        if (width <= 0 || height <= 0 || !IsReachable)
        {
            return;
        }

        // The server reports the new size back as a configure event, which resizes the drawing area the way a drag of the edge does.
        _ = NativeMethods.XResizeWindow(Display, (nint)_session.Ids.Window, (uint)Math.Round(width * _scale), (uint)Math.Round(height * _scale));
        _ = NativeMethods.XFlush(Display);
    }

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor)
    {
        _cursor = cursor;
        if (!IsReachable)
        {
            return;
        }

        _ = NativeMethods.XDefineCursor(Display, (nint)_session.Ids.Window, CursorFor(cursor));
        _ = NativeMethods.XFlush(Display);
    }

    /// <inheritdoc/>
    public void RequestFrame()
    {
        Volatile.Write(ref _frameWanted, 1);
        _wake.Signal();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Wake() => _wake.Signal();

    /// <inheritdoc/>
    public void Show()
    {
        _shown = true;
        if (!IsReachable)
        {
            return;
        }

        _ = NativeMethods.XMapWindow(Display, (nint)_session.Ids.Window);
        _ = NativeMethods.XFlush(Display);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Dispose();

    /// <summary>Handles every queued event. X11 events are read without waiting, so the timeout is not used.</summary>
    /// <param name="timeoutMilliseconds">Not used.</param>
    public void PumpEvents(int timeoutMilliseconds)
    {
        if (_session.Watch.Link.IsLost)
        {
            Recover(timeoutMilliseconds);
            return;
        }

        _session.Watch.Link.Progress();
        ReplaceLostBackend();

        WaitForServer(timeoutMilliseconds);

        if (Interlocked.Exchange(ref _frameWanted, 0) != 0)
        {
            _exposed.OnNext(default);
        }

        TakeEvents();

        if (_session.Watch.Link.IsLost)
        {
            // The search starts at once, without using up any of the caller's wait.
            Recover(0);
        }
    }

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Offer(X11ClipboardText.TextPayload(text));
    }

    /// <inheritdoc/>
    public string? GetClipboardText() => CanPaste() ? _session.Clipboard.GetText() : null;

    /// <inheritdoc/>
    public void SetTextInputArea(in TextInputArea area)
    {
        _textArea = area;

        // The spot the input method draws at is the baseline, so it is the bottom of the text cursor.
        _ = _session.InputMethod.SetSpot(area.X, area.Y + area.Height);
    }

    /// <inheritdoc/>
    public bool SetClipboardFiles(string[] paths)
    {
        if (paths.Length == 0)
        {
            return false;
        }

        Offer(SelectionPayload.Files(paths));
        return true;
    }

    /// <inheritdoc/>
    public string[]? GetClipboardFiles() => CanPaste() ? _session.Clipboard.GetFiles() : null;

    /// <inheritdoc/>
    public bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken)
    {
        Offer(SelectionPayload.Picture(ClipboardPictures.ToPng(image, cancellationToken)));
        return true;
    }

    /// <inheritdoc/>
    public ClipboardImage? GetClipboardImage(CancellationToken cancellationToken) =>
        CanPaste() && _session.Clipboard.Read(SelectionPayload.ImageType) is { } png ? ClipboardPictures.FromEncoded(png, cancellationToken) : null;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool StartFileDrag(string[] paths) => paths.Length > 0 && IsReachable && _session.Drag.Start(SelectionPayload.Files(paths));

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _reconnect?.Dispose();
        Backend.Dispose();
        Interlocked.Exchange(ref _gpu, null)?.Dispose();
        Accessibility.Dispose();
        _systemMonitor?.Dispose();
        EndSignals();
        _drops.Dispose();
        _droppedFiles.Dispose();
        _composing.Dispose();
        _session.Dispose();
        _wake.Dispose();
        _compositions.Dispose();
    }

    /// <summary>Puts a window that is not yet shown where the one before it was. Static gravity places the drawing area there, not the frame.</summary>
    /// <param name="place">The top left of the drawing area on the screen.</param>
    internal void Place(ScreenPoint place)
    {
        Span<int> hints = stackalloc int[SizeHintsInts];
        hints.Clear();
        hints[0] = UserAndProgramPositionGravity;
        hints[GravityPlace] = StaticGravity;
        var window = (nint)_session.Ids.Window;
        NativeMethods.XSetWMNormalHints(Display, window, hints);
        _ = NativeMethods.XMoveWindow(Display, window, place.X, place.Y);
    }

    /// <summary>Offers something on the clipboard, or keeps it for the next connection while there is none.</summary>
    /// <param name="payload">What is offered.</param>
    private void Offer(SelectionPayload payload)
    {
        if (IsReachable)
        {
            _session.Clipboard.SetPayload(payload);
            return;
        }

        _session.Clipboard.Keep(payload);
    }

    /// <summary>Gets whether the clipboard can be read: the window's own content needs no server.</summary>
    /// <returns><see langword="true"/> when it can.</returns>
    private bool CanPaste() => IsReachable || _session.Clipboard.Payload is not null;

    /// <summary>Waits for something to do, when there is nothing yet.</summary>
    /// <param name="timeoutMilliseconds">The longest to wait.</param>
    private void WaitForServer(int timeoutMilliseconds)
    {
        if (timeoutMilliseconds == 0 || Volatile.Read(ref _frameWanted) != 0 || NativeMethods.XPending(Display) != 0)
        {
            return;
        }

        // XPending flushed the requests, so the wait is only for the server or a wake-up, and nothing is owed by the server.
        var link = _session.Watch.Link;
        link.Rest();
        _ = _wake.Wait(NativeMethods.XConnectionNumber(Display), timeoutMilliseconds);
        link.Resume();
    }

    /// <summary>Replaces a backend whose graphics device was lost, and asks the app to draw with the new one.</summary>
    private void ReplaceLostBackend()
    {
        if (Backend.IsAlive || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        Backend = _recovery.Replace(Backend, this, static window => window.StartGpu(), static window => new CpuRenderBackend(window.Present));
        Backend.Resize(_size);
        _exposed.OnNext(default);
    }

    /// <summary>Starts the Vulkan backend on the context the window was given, or on a new one.</summary>
    /// <returns>The backend, or <see langword="null"/> for the CPU.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private VulkanRenderBackend? StartGpu() => X11Vulkan.Start(Display, (nuint)_session.Ids.Window, Interlocked.Exchange(ref _gpu, null));

    /// <summary>Makes the render backend the settings ask for, on the current connection.</summary>
    /// <returns>The backend, sized to the window.</returns>
    private IRenderBackend MakeBackend()
    {
        var backend = RenderBackendSelector.Choose(_preference, this, static window => window.StartGpu(), static window => new CpuRenderBackend(window.Present)).Backend;
        backend.Resize(_size);
        return backend;
    }

    /// <summary>Records a state the app asked for, so that a rebuilt window gets it whether or not a window manager reported it.</summary>
    /// <param name="state">The state.</param>
    /// <param name="on">Whether it is wanted.</param>
    private void Want(WindowStates state, bool on) => _wanted = on ? _wanted | state : _wanted & ~state;

    /// <summary>Waits for a server to connect to again, and rebuilds the window on it.</summary>
    /// <param name="timeoutMilliseconds">The longest to wait.</param>
    private void Recover(int timeoutMilliseconds)
    {
        if (_reconnect is null && !_lossReported)
        {
            Search();
        }

        // No socket is left to wait on, so the wait is for a wake-up alone.
        _ = _wake.Wait(-1, timeoutMilliseconds);
        if (_reconnect is not { IsFinished: true } search || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        _reconnect = null;
        Rebuild(search.Take());
    }

    /// <summary>Starts looking for a server, or gives the window up when rebuilding it keeps failing.</summary>
    private void Search()
    {
        // A session that outlasted the time a server is given to answer is not part of a run of failures.
        if (Stopwatch.GetElapsedTime(_sessionStarted) > _patience.Interval * _patience.Intervals)
        {
            _failedRebuilds = 0;
        }

        if (_failedRebuilds == MostFailedRebuilds)
        {
            ReportLoss();
            return;
        }

        _failedRebuilds++;
        var displayName = _displayName;
        _reconnect = new(() => X11Display.Open(displayName), X11Display.Close, _wake.Signal, _patience.Interval, ReconnectAttempts);
    }

    /// <summary>Rebuilds the window on a new connection.</summary>
    /// <param name="opened">The connection, or 0 when no server could be reached.</param>
    private void Rebuild(nint opened)
    {
        if (opened == 0)
        {
            ReportLoss();
            return;
        }

        X11Session session;
        try
        {
            session = new(opened, _displayName, _restoreSize, _logger, _patience, _applicationId);
        }
        catch (PlatformNotSupportedException)
        {
            // The server took one connection and not the next, so it is looked for again.
            Search();
            return;
        }

        var lost = _session;
        var lostBackend = Backend;
        lost.InputMethod.EndComposition();
        _press.Lose(lost.Drag.Undropped);
        _composing.Dispose();
        _session = session;
        _sessionStarted = Stopwatch.GetTimestamp();
        _composing = session.InputMethod.Compositions.Subscribe(_compositions);
        _offer = default;
        _origin = default;
        _scale = session.Scale;
        _size = session.Size;
        Backend = MakeBackend();
        Replay(lost.Clipboard.Payload, (nint)lost.Ids.Window);

        // The new window has no states until the window manager reports them.
        if (_states != WindowStates.None)
        {
            _states = WindowStates.None;
            _stateChanged.OnNext(_states);
        }

        _reconnected.OnNext(_size);

        // A window that is not shown gets no pointer, so the press ends here.
        if (!_shown)
        {
            _press.Cancel(_pointerCancelled);
        }

        // Whoever drew with the old backend has let go of its surfaces by now, and it goes while its display is still open.
        lostBackend.Dispose();
        lost.Dispose();
    }

    /// <summary>Gives a rebuilt window what the app had given the old one.</summary>
    /// <param name="clipboard">What the old window offered on the clipboard, or <see langword="null"/>.</param>
    /// <param name="lost">The old window.</param>
    private void Replay(SelectionPayload? clipboard, nint lost)
    {
        var wanted = _wanted;
        if (_title is { } title)
        {
            SetTitle(title);
        }

        SetCursor(_cursor);
        if (_textArea is { } area)
        {
            SetTextInputArea(area);
        }

        _session.Clipboard.Restore(clipboard, lost);
        if (!_shown)
        {
            return;
        }

        if (_restorePosition is { } place)
        {
            Place(place);
        }

        Show();
        if ((wanted & WindowStates.Maximized) != 0)
        {
            SetMaximized(true);
        }

        if ((wanted & WindowStates.FullScreen) != 0)
        {
            SetFullScreen(true);
        }
    }

    /// <summary>Asks the app to close a window that no server can be reached for, once.</summary>
    private void ReportLoss()
    {
        _lossReported = true;
        _closeRequested.OnNext(default);
    }

    /// <summary>Handles the events that have arrived.</summary>
    private void TakeEvents()
    {
        Span<byte> buffer = stackalloc byte[XEventSize];

        // XNextEvent reads nothing from a lost connection and takes what is not there, so the loss is looked for after XPending.
        while (Volatile.Read(ref _disposed) == 0 && NativeMethods.XPending(Display) > 0 && !_session.Watch.Link.IsLost)
        {
            _ = NativeMethods.XNextEvent(Display, buffer);
            var taken = _session.InputMethod.Filter(buffer);

            // The input method's callbacks run inside the filter, and what they changed is published once Xlib has returned.
            _session.InputMethod.PublishComposition();
            if (taken)
            {
                continue;
            }

            Dispatch(buffer);

            // Handling a key or a change of focus can run the callbacks too.
            _session.InputMethod.PublishComposition();
        }
    }

    /// <summary>Handles one event from the server.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    private void Dispatch(ReadOnlySpan<byte> raw)
    {
        var type = MemoryMarshal.Read<int>(raw);
        if (TryFollowExchange(type, raw) || TryFollowStates(raw) || TryFollowDisplays(raw))
        {
            return;
        }

        if (type == PropertyNotifyType)
        {
            FollowTransfers(raw);
            FollowScale(raw);
            return;
        }

        if (TryFollowDrops(raw))
        {
            return;
        }

        if (type is X11EventReader.ButtonPressType or X11EventReader.ButtonReleaseType or X11EventReader.MotionNotifyType)
        {
            TakePointer(type, raw);
            return;
        }

        TakeWindowChange(type, raw);
    }

    /// <summary>Reports a key, a new size, a request to close, or the window needing to be drawn.</summary>
    /// <param name="type">The event's type.</param>
    /// <param name="raw">The XEvent bytes.</param>
    private void TakeWindowChange(int type, ReadOnlySpan<byte> raw)
    {
        switch (type)
        {
            case X11EventReader.KeyPressType:
            {
                PressKey(raw);
                break;
            }

            case X11EventReader.KeyReleaseType:
            {
                _keyUp.OnNext(X11EventReader.ReadKey(raw, false));
                break;
            }

            case X11EventReader.LeaveNotifyType:
            {
                _pointerLeft.OnNext(default);
                break;
            }

            case X11EventReader.ExposeType:
            {
                // A rebuilt window takes its press up again once it shows.
                _press.Resume(_session.Pointer, _pointerMoved, _pointerCancelled);
                _exposed.OnNext(default);
                break;
            }

            case X11EventReader.ConfigureNotifyType when TryResize(X11EventReader.ReadSize(raw)):
            {
                _resized.OnNext(_size);
                break;
            }

            case X11EventReader.ClientMessageType when X11EventReader.IsCloseRequest(raw, (nint)_session.Ids.CloseAtom):
            {
                _closeRequested.OnNext(default);
                break;
            }

            default:
            {
                // The app has no use for any other event.
                break;
            }
        }
    }

    /// <summary>Reports a pointer button, a move or the wheel.</summary>
    /// <param name="type">The event's type.</param>
    /// <param name="raw">The XEvent bytes.</param>
    private void TakePointer(int type, ReadOnlySpan<byte> raw)
    {
        if (type == X11EventReader.MotionNotifyType)
        {
            var moved = X11EventReader.ReadMotion(raw);
            _press.Move(in moved);
            _pointerMoved.OnNext(moved);
            return;
        }

        var pressed = type == X11EventReader.ButtonPressType;
        if (X11EventReader.TryReadWheel(raw, out var scroll))
        {
            // Each notch comes as a press and a release of a button, and only the press counts.
            if (pressed)
            {
                _scrolled.OnNext(scroll);
            }

            return;
        }

        if (!X11EventReader.TryReadButton(raw, out var pointer))
        {
            return;
        }

        if (pressed)
        {
            _press.Press(in pointer);
            _pointerDown.OnNext(pointer);
            return;
        }

        _press.Release(in pointer, _session.Pointer);
        _pointerUp.OnNext(pointer);
    }

    /// <summary>Follows an event of a drag or of the clipboard.</summary>
    /// <param name="type">The event's type.</param>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event was one of theirs.</returns>
    private bool TryFollowExchange(int type, ReadOnlySpan<byte> raw) => TryFollowDrag(type, raw) || TryFollowClipboard(type, raw);

    /// <summary>Takes the size a configure event reports.</summary>
    /// <param name="size">The size in pixels.</param>
    /// <returns><see langword="false"/> when no window can have that size.</returns>
    private bool TryResize(SurfaceSize size)
    {
        // Any program may send this event, so a size no window can have is ignored.
        if (!WindowSizes.CanDraw(size.Width, size.Height))
        {
            return false;
        }

        // The server reports a move with the same event as a new size.
        _origin = ReadOrigin();
        _size = size;
        _restoreSize = _wanted == WindowStates.None ? _size : _restoreSize;
        _restorePosition = _wanted == WindowStates.None ? _origin : _restorePosition;
        Backend.Resize(_size);
        return true;
    }

    /// <summary>Writes the next piece of a large clipboard or drag answer when another program deleted the last.</summary>
    /// <param name="raw">The XPropertyEvent bytes.</param>
    private void FollowTransfers(ReadOnlySpan<byte> raw)
    {
        if (!X11EventBytes.TryReadPropertyDeleted(raw, out var requestor, out var property) || _session.Clipboard.Continue((nint)requestor, (nint)property))
        {
            return;
        }

        _ = _session.Drag.Sends.Continue((nint)requestor, (nint)property);
    }

    /// <summary>Reports a key press and then the text it types, which the input method gives when one is open.</summary>
    /// <param name="raw">The XKeyEvent bytes.</param>
    private void PressKey(ReadOnlySpan<byte> raw)
    {
        // The input method commits text as a press of no key, which is no key event of its own.
        if (MemoryMarshal.Read<uint>(raw[KeyCodeOffset..]) != 0)
        {
            _keyDown.OnNext(X11EventReader.ReadKey(raw, true));
        }

        // The key may have closed the window, which then types nothing.
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        _session.InputMethod.Type(raw, _textInput);
    }

    /// <summary>Takes a step of the drag and drop protocol, and ignores any other event.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event belonged to a drop.</returns>
    /// <remarks>Source: the X Drag-and-Drop protocol (XDND) version 5. XdndPosition carries the pointer in root window coordinates.</remarks>
    private bool TryFollowDrops(ReadOnlySpan<byte> raw)
    {
        if (!X11EventBytes.TryReadDropMessage(raw, _session.DropAtoms, out var message))
        {
            return false;
        }

        if (message.Kind == X11DropMessageKind.Position)
        {
            _dropPoint = new(message.X - _origin.X, message.Y - _origin.Y);
        }

        if (!X11Drops.Handle(Display, (nint)_session.Ids.Window, _session.DropAtoms, ref _offer, in message, _session.Drag.Sends, out var dropped))
        {
            return false;
        }

        if (dropped.Length > 0)
        {
            _drops.OnNext(dropped);
            _droppedFiles.OnNext(new(dropped, _dropPoint));
        }

        return true;
    }

    /// <summary>Takes the pointer, answers and data requests of a drag out of the window, and ignores any other event.</summary>
    /// <param name="type">The XEvent type.</param>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event belonged to the drag.</returns>
    private bool TryFollowDrag(int type, ReadOnlySpan<byte> raw)
    {
        if (type == X11Clipboard.SelectionRequestType)
        {
            // An event of this type and size always reads; a request left empty names no selection, so the drag does not answer it.
            _ = X11EventBytes.TryReadSelectionRequest(raw, out var request);
            return _session.Drag.TryAnswer(in request);
        }

        if (!_session.Drag.IsActive || !X11EventBytes.TryReadRootPoint(raw, out var x, out var y))
        {
            return false;
        }

        if (type == X11EventReader.MotionNotifyType)
        {
            _session.Drag.Move(x, y);
            return true;
        }

        if (type != X11EventReader.ButtonReleaseType)
        {
            return _session.Drag.TryHandle(raw);
        }

        _press.Release(PointerButtons.Left, _session.Pointer);
        _session.Drag.Release();
        return true;
    }

    /// <summary>Takes a request for the clipboard, or the loss of it, and ignores any other event.</summary>
    /// <param name="type">The XEvent type.</param>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event was one of those.</returns>
    private bool TryFollowClipboard(int type, ReadOnlySpan<byte> raw)
    {
        if (type == X11Clipboard.SelectionRequestType)
        {
            _ = _session.Clipboard.Answer(raw);
            return true;
        }

        if (type != X11Clipboard.SelectionClearType)
        {
            return false;
        }

        _session.Clipboard.Clear();
        return true;
    }

    /// <summary>Tells of the displays changing when the root window does. Its size is not this window's, so no resize is made of it.</summary>
    /// <param name="raw">The event.</param>
    /// <returns><see langword="true"/> when the event was the root window's.</returns>
    private bool TryFollowDisplays(ReadOnlySpan<byte> raw)
    {
        if (!X11EventBytes.IsConfigureOf(raw, _session.Root))
        {
            return false;
        }

        _displaysChanged.OnNext(default);
        return true;
    }

    /// <summary>Takes a focus change or a change of the window manager's state list for this window, and ignores any other event.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event was one of those.</returns>
    private bool TryFollowStates(ReadOnlySpan<byte> raw)
    {
        if (X11EventBytes.TryReadFocus(raw, out var gained))
        {
            _session.InputMethod.SetFocus(gained);
            ReportStates(gained);
            return true;
        }

        if (!X11EventBytes.TryReadPropertyChange(raw, out var changed, out var property) || changed != _session.Ids.Window || property != _session.StateAtoms.State)
        {
            return false;
        }

        ReportStates((_states & WindowStates.Active) != 0);
        return true;
    }

    /// <summary>Reads the window's states and reports them when they differ from the ones last reported.</summary>
    /// <param name="active">Whether the window has the keyboard focus.</param>
    private void ReportStates(bool active)
    {
        var states = X11WindowState.Read(Display, (nint)_session.Ids.Window, in _session.StateAtoms) | (active ? WindowStates.Active : WindowStates.None);
        if (states == _states)
        {
            return;
        }

        _states = states;
        _wanted = states & (WindowStates.Maximized | WindowStates.FullScreen);
        _stateChanged.OnNext(states);
    }

    /// <summary>Copies a finished frame to the window.</summary>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes per line.</param>
    private void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        if (!FramePresentation.CanPresent(Volatile.Read(ref _disposed) != 0, IsReachable, size))
        {
            return;
        }

        // Flushing first finds a lost connection before the frame's requests need room in its buffer.
        _ = NativeMethods.XFlush(Display);
        if (!IsReachable)
        {
            return;
        }

        // The image only wraps the frame for the length of the call, so the frame is sent without being copied first.
        _ = X11FrameCalls.PutFrame(Display, _session.Ids, _session.Depth, pixels, size, stride);
        _ = NativeMethods.XFlush(Display);
    }

    /// <summary>Takes the new display scale when the desktop rewrote its resource text, and has the window laid out again.</summary>
    /// <param name="raw">The XPropertyEvent bytes.</param>
    private void FollowScale(ReadOnlySpan<byte> raw)
    {
        if (MemoryMarshal.Read<nint>(raw[PropertyWindowOffset..]) != _session.Root || MemoryMarshal.Read<nint>(raw[PropertyAtomOffset..]) != _session.ResourcesAtom)
        {
            return;
        }

        if (X11Property.Read(Display, _session.Root, _session.ResourcesAtom, MaxResourceUnits, false, 0) is not { } resources)
        {
            return;
        }

        var dpi = resources.Format == ByteFormat ? X11Resources.ReadDpi(resources.Data) : 0;
        var scale = DisplayScale.FromDpi(dpi);
        if (dpi <= 0 || Math.Abs(scale - _scale) < ScaleStep)
        {
            return;
        }

        // The window keeps its size in pixels; the app reads the new scale when it lays out again.
        _scale = scale;
        _resized.OnNext(_size);
    }

    /// <summary>Asks the server where the top left of the window is on the screen.</summary>
    /// <returns>The place, or the screen's corner when the server cannot say.</returns>
    private ScreenPoint ReadOrigin()
    {
        var root = NativeMethods.XRootWindow(Display, NativeMethods.XDefaultScreen(Display));
        return X11Display.OriginOf(NativeMethods.XTranslateCoordinates(Display, (nint)_session.Ids.Window, root, 0, 0, out var x, out var y, out _), x, y);
    }

    /// <summary>Gets the cursor of a shape from the standard cursor font, making it on first use.</summary>
    /// <param name="cursor">The shape.</param>
    /// <returns>The cursor, or 0 for the window manager's own.</returns>
    private nint CursorFor(PointerCursor cursor)
    {
        var index = (int)cursor;
        if ((uint)index >= (uint)_session.Cursors.Length || CursorShapes[index] == 0)
        {
            return 0;
        }

        if (_session.Cursors[index] == 0)
        {
            _session.Cursors[index] = NativeMethods.XCreateFontCursor(Display, CursorShapes[index]);
        }

        return _session.Cursors[index];
    }

    /// <summary>Tells everything that follows the window that it has ended.</summary>
    private void EndSignals()
    {
        _exposed.CompleteAndDispose();
        _resized.CompleteAndDispose();
        _closeRequested.CompleteAndDispose();
        _stateChanged.CompleteAndDispose();
        _reconnected.CompleteAndDispose();
        _displaysChanged.CompleteAndDispose();
        _keyDown.CompleteAndDispose();
        _keyUp.CompleteAndDispose();
        _textInput.CompleteAndDispose();
        _pointerDown.CompleteAndDispose();
        _pointerUp.CompleteAndDispose();
        _pointerMoved.CompleteAndDispose();
        _pointerCancelled.CompleteAndDispose();
        _pointerLeft.CompleteAndDispose();
        _scrolled.CompleteAndDispose();
        _surroundingDeleted.CompleteAndDispose();
        _surroundingSelected.CompleteAndDispose();
    }
}
