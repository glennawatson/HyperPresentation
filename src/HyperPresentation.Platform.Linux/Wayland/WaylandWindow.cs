// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>A native Wayland window: an xdg toplevel that shows CPU frames through shared memory and reports its input as observables.</summary>
[DebuggerDisplay("WaylandWindow: {ClientSize}")]
public sealed class WaylandWindow : IPlatformWindow, IDmabufWindow
{
    /// <summary>The wl_display object id.</summary>
    private const uint DisplayId = 1;

    /// <summary>How long the first setup steps may wait for the compositor.</summary>
    private const int SetupTimeoutMilliseconds = 2000;

    /// <summary>The first window width in pixels.</summary>
    private const int InitialWidth = 1024;

    /// <summary>The first window height in pixels.</summary>
    private const int InitialHeight = 768;

    /// <summary>
    /// The environment variable that, when set, keeps the window from asking the compositor for a title bar, so the app draws its
    /// own buttons as it does on a compositor that offers none.
    /// </summary>
    private const string OwnFrameVariable = "HYPERPRESENTATION_OWN_WINDOW_FRAME";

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

    /// <summary>The window's icon, whose buffers live as long as the window.</summary>
    private readonly WaylandToplevelIcon _icon = new();

    /// <summary>The application id compositors use to find the app's desktop file and icon.</summary>
    private readonly string _applicationId;

    /// <summary>The connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>The wake-up that ends a wait for events.</summary>
    private readonly EventWake _wake;

    /// <summary>The global names and versions found in the registry.</summary>
    private readonly WaylandGlobals _globals = new();

    /// <summary>The object ids of this window's protocol objects.</summary>
    private readonly WaylandObjects _objects = new();

    /// <summary>The keyboard layout and the modifier keys held.</summary>
    private readonly WaylandKeyboard _keyboard = new();

    /// <summary>The window's side of the clipboard.</summary>
    private readonly WaylandClipboard _clipboard;

    /// <summary>The window's side of the input method protocol.</summary>
    private readonly WaylandTextInput _inputMethod;

    /// <summary>Repeats a held key.</summary>
    private readonly WaylandKeyRepeat _repeat = new();

    /// <summary>Turns touches into pointer events.</summary>
    private readonly WaylandTouch _touch;

    /// <summary>Draws the pointer on a compositor that cannot be asked for one by shape.</summary>
    private readonly WaylandThemeCursor _themeCursor;

    /// <summary>Brings the window to the front.</summary>
    private readonly WaylandActivation _activation;

    /// <summary>The frame memory.</summary>
    private WaylandShmPool? _pool;

    /// <summary>The size of the drawing area.</summary>
    private SurfaceSize _size = new(InitialWidth, InitialHeight);

    /// <summary>The last pointer position.</summary>
    private PointerInput _pointer;

    /// <summary>The modifier keys the keyboard last reported.</summary>
    private KeyModifiers _modifiers;

    /// <summary>The size the compositor gave the window, in its own units.</summary>
    private SurfaceSize _logical = new(InitialWidth, InitialHeight);

    /// <summary>The device pixels of one compositor unit on the display the window is on.</summary>
    private int _bufferScale = 1;

    /// <summary>The buffer scale the compositor was last told, so it is only told again when it changes.</summary>
    private int _sentScale = 1;

    /// <summary>The scale the compositor reports as a fraction, or 0 when it only reports whole numbers.</summary>
    private double _fraction;

    /// <summary>The size in the compositor's units the viewport was last told, so it is only told again when it changes.</summary>
    private SurfaceSize _sentDestination;

    /// <summary>The serial of the last key or button event, which the compositor asks for when the clipboard is set.</summary>
    private uint _serial;

    /// <summary>The serial of the pointer's last entry into the window, which a shape request must carry; 0 while it is outside.</summary>
    private uint _enterSerial;

    /// <summary>The pointer shape the app asked for.</summary>
    private PointerCursor _cursor;

    /// <summary>The pointer buttons held.</summary>
    private PointerButtons _held;

    /// <summary>Whether the backend is chosen. Sizes that arrive before are given to it once it is.</summary>
    private bool _hasBackend;

    /// <summary>One when a frame was asked for and not yet reported.</summary>
    private int _frameWanted;

    /// <summary>Whether a close was asked for while nothing followed the events, so it is still to be reported.</summary>
    private bool _closeKept;

    /// <summary>Whether the first xdg_surface configure arrived.</summary>
    private bool _configured;

    /// <summary>The exported surface that reports the portal's parent handle.</summary>
    private uint _exported;

    /// <summary>The window identifier for portal dialogs, empty on compositors without an exporter.</summary>
    private string _portalParent = string.Empty;

    /// <summary>The states the compositor last said the window is in.</summary>
    private WindowStates _states;

    /// <summary>Whether the compositor draws the window's title bar and frame.</summary>
    private bool _systemFrame;

    /// <summary>Whether the sync callback arrived.</summary>
    private bool _synced;

    /// <summary>The buffers of GPU frames, or <see langword="null"/> when the compositor takes no dmabufs.</summary>
    private WaylandDmabufPool? _dmabuf;

    /// <summary>Hears the system, made when first asked for.</summary>
    private LinuxSystemMonitor? _systemMonitor;

    /// <summary>One once the window is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="WaylandWindow"/> class.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to AT-SPI.</param>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <exception cref="PlatformNotSupportedException">No Wayland compositor could be reached or it lacks a required protocol.</exception>
    public WaylandWindow(RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId)
    {
        ArgumentNullException.ThrowIfNull(accessibility);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        Accessibility = accessibility;
        _applicationId = applicationId;
        _connection = WaylandConnection.TryConnect() ?? throw new PlatformNotSupportedException("No Wayland compositor could be reached.");
        _clipboard = new(_connection);
        _inputMethod = new(_connection, _textInput, _surroundingDeleted);
        _touch = new(_pointerMoved, _pointerDown, _pointerUp, _pointerLeft);
        _activation = new(_connection);
        _themeCursor = new(_connection, XcursorTheme.FromEnvironment());
        _wake = new();

        // The compositor says what it can take before the backend is chosen: the GPU needs it to accept dmabufs.
        Setup();
        Backend = RenderBackendSelector.Choose(preference, this, static window => window.StartGpu(), static window => new CpuRenderBackend(window.Present)).Backend;
        Backend.Resize(_size);
        _hasBackend = true;
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize => _size;

    /// <inheritdoc/>
    public double Scale => _fraction > 0 ? _fraction : _bufferScale;

    /// <inheritdoc/>
    public bool IsMaximized => (_states & WindowStates.Maximized) != 0;

    /// <inheritdoc/>
    public bool IsFullScreen => (_states & WindowStates.FullScreen) != 0;

    /// <inheritdoc/>
    public bool IsActive => (_states & WindowStates.Active) != 0;

    /// <inheritdoc/>
    public bool HasSystemFrame => _systemFrame;

    /// <inheritdoc/>
    public long NativeHandle => 0;

    /// <summary>Gets the corner of the screen, because a Wayland compositor does not tell a window where it is.</summary>
    public ScreenPoint ScreenOrigin => default;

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
    public IObservable<string[]> FileDrops => _clipboard.Drops;

    /// <inheritdoc/>
    public IObservable<DroppedFiles> Drops => _clipboard.Dropped;

    /// <inheritdoc/>
    public IObservable<TextComposition> Compositions => _inputMethod.Compositions;

    /// <summary>Gets the GPU buffers the window shows, or <see langword="null"/> when the compositor has no zwp_linux_dmabuf_v1.</summary>
    public WaylandDmabufPool? Dmabuf => _dmabuf;

    /// <summary>Tells whether a Wayland compositor looks reachable, without opening a window.</summary>
    /// <returns><see langword="true"/> when WAYLAND_DISPLAY names a socket that exists.</returns>
    public static bool IsAvailable()
    {
        var name = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        var path = Path.IsPathRooted(name) ? name : Path.Combine(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") ?? string.Empty, name);
        return File.Exists(path);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]>? PickPaths(FilePickerRequest request) => PortalFileChooser.Pick(request, _portalParent);

    /// <inheritdoc/>
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _connection.Writer.Begin(_objects.Toplevel, WaylandProtocol.ToplevelSetTitle);
        _connection.Writer.WriteString(title);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on)
    {
        _connection.Writer.Begin(_objects.Toplevel, on ? WaylandProtocol.ToplevelSetMaximized : WaylandProtocol.ToplevelUnsetMaximized);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginMove() => SendFromPress(WaylandProtocol.ToplevelMove, null);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginResize(WindowEdges edges) => SendFromPress(WaylandProtocol.ToplevelResize, (uint)edges);

    /// <inheritdoc/>
    public void Minimize()
    {
        _connection.Writer.Begin(_objects.Toplevel, WaylandProtocol.ToplevelSetMinimized);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AskToClose() => ReportClose();

    /// <inheritdoc/>
    public void SetSize(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        // A Wayland client chooses its own size until the compositor says otherwise, so the size is taken as a compositor would give it.
        _logical = new(width, height);
        ApplySize();
    }

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        // The compositor picks the screen the window is on when no output is named.
        _connection.Writer.Begin(_objects.Toplevel, on ? WaylandProtocol.ToplevelSetFullscreen : WaylandProtocol.ToplevelUnsetFullscreen);
        if (on)
        {
            _connection.Writer.WriteUInt(0);
        }

        _connection.Writer.End();
        _connection.Flush();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Raise() => _activation.Request(_objects.Surface, _objects.Seat, _serial);

    /// <inheritdoc/>
    public void Raise(string activationToken)
    {
        if (string.IsNullOrEmpty(activationToken))
        {
            Raise();
            return;
        }

        _activation.Use(activationToken, _objects.Surface);
    }

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor)
    {
        if (cursor == _cursor)
        {
            return;
        }

        _cursor = cursor;
        ShowCursor();
    }

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _ = _clipboard.SetSelection(SelectionPayload.Text(text), _serial);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => _clipboard.GetText();

    /// <inheritdoc/>
    public bool SetClipboardFiles(string[] paths) => paths.Length > 0 && _clipboard.SetSelection(SelectionPayload.Files(paths), _serial);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string[]? GetClipboardFiles() => _clipboard.GetFiles();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken) =>
        _clipboard.SetSelection(SelectionPayload.Picture(ClipboardPictures.ToPng(image, cancellationToken)), _serial);

    /// <inheritdoc/>
    public ClipboardImage? GetClipboardImage(CancellationToken cancellationToken) =>
        _clipboard.Read(SelectionPayload.ImageType) is { } png ? ClipboardPictures.FromEncoded(png, cancellationToken) : null;

    /// <inheritdoc/>
    public bool StartFileDrag(string[] paths) => paths.Length > 0 && _clipboard.StartDrag(SelectionPayload.Files(paths), _objects.Surface, _serial);

    /// <inheritdoc/>
    public void SetTextInputArea(in TextInputArea area)
    {
        var logical = WaylandCoordinates.ToSurface(area, Scale);
        _inputMethod.SetArea(logical.X, logical.Y, logical.Width, logical.Height);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StartTextInput(in TextInputState state) => _inputMethod.Start(state with { Caret = WaylandCoordinates.ToSurface(state.Caret, Scale) });

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => _inputMethod.Stop();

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
        // An xdg toplevel is shown by its first buffer commit, which the render backend makes when it presents a frame.
    }

    /// <summary>Starts the Vulkan backend on a context, drawing into images the compositor reads as dmabufs.</summary>
    /// <param name="made">The context, which this now owns, or <see langword="null"/> when the machine has no GPU Vulkan can use.</param>
    /// <returns>The backend, or <see langword="null"/> when the GPU or the compositor cannot share frames, so the CPU backend is used.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VulkanRenderBackend? StartVulkan(VulkanContext? made) => WaylandVulkan.Start(this, made);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Dispose();

    /// <summary>Waits for and handles queued events.</summary>
    /// <param name="timeoutMilliseconds">How long to wait for the first event, 0 to not wait.</param>
    public void PumpEvents(int timeoutMilliseconds)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        // A close that arrived while the window was opening, before anything could follow it, is reported now.
        if (_closeKept && _closeRequested.HasObservers)
        {
            ReportClose();
            return;
        }

        if (_connection.Ended)
        {
            return;
        }

        ReplaceLostBackend();
        var wait = Volatile.Read(ref _frameWanted) != 0 ? 0 : _repeat.Limit(timeoutMilliseconds, Environment.TickCount64);
        _ = _connection.Pump(wait, _wake, Dispatch);
        if (_repeat.TryTake(Environment.TickCount64, out var held))
        {
            TypeKey(held, true);
        }

        var wanted = Interlocked.Exchange(ref _frameWanted, 0);
        if (_connection.Ended)
        {
            ReportClose();
        }
        else if (wanted != 0)
        {
            _exposed.OnNext(default);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Backend.Dispose();
        Accessibility.Dispose();
        _systemMonitor?.Dispose();
        EndSignals();
        _clipboard.Dispose();
        _inputMethod.Dispose();
        _themeCursor.Dispose();
        _icon.Dispose();
        _dmabuf?.Release();
        _pool?.Dispose();
        _wake.Dispose();
        _connection.Dispose();
    }

    /// <inheritdoc/>
    bool IDmabufWindow.SetFrames(ReadOnlySpan<DmabufFrame> frames)
    {
        if (_dmabuf is not { } buffers)
        {
            return false;
        }

        buffers.SetFrames(frames);
        return true;
    }

    /// <inheritdoc/>
    int IDmabufWindow.TakeFreeFrame() => Volatile.Read(ref _disposed) == 0 && _connection.CanSend && _dmabuf is { } buffers ? buffers.TakeFree() : -1;

    /// <inheritdoc/>
    void IDmabufWindow.ShowFrame(int index)
    {
        if (_dmabuf is { } buffers)
        {
            Commit(buffers.BufferId(index), buffers.Size);
        }
    }

    /// <summary>Handles events until a condition holds.</summary>
    /// <param name="done">The condition.</param>
    /// <exception cref="TimeoutException">The compositor did not answer in time.</exception>
    /// <exception cref="EndOfStreamException">The compositor disconnected before setup completed.</exception>
    internal void WaitUntil(Func<bool> done)
    {
        var start = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds > SetupTimeoutMilliseconds)
            {
                throw new TimeoutException("The Wayland compositor did not answer in time.");
            }

            _ = _connection.Pump(SetupTimeoutMilliseconds, _wake, Dispatch);
            if (_connection.Ended)
            {
                throw new EndOfStreamException("The compositor closed the connection before setup completed.");
            }
        }
    }

    /// <summary>Waits until the compositor has handled every request sent so far and its events have been read.</summary>
    internal void Roundtrip()
    {
        _synced = false;
        _objects.Callback = _connection.NewId();
        Send(DisplayId, WaylandProtocol.DisplaySync, _objects.Callback);
        WaitUntil(() => _synced);
    }

    /// <summary>Starts the Vulkan backend when the compositor takes dmabufs; no GPU is looked for without them.</summary>
    /// <returns>The backend, or <see langword="null"/> for the CPU.</returns>
    private VulkanRenderBackend? StartGpu() => _dmabuf is null ? null : WaylandVulkan.Start(this, VulkanContext.TryCreate());

    /// <summary>Replaces a backend whose graphics device was lost, and asks the app to draw with the new one.</summary>
    private void ReplaceLostBackend()
    {
        if (Backend.IsAlive)
        {
            return;
        }

        // Starting the GPU again handles compositor events, so until it has, what they ask of the backend is discarded.
        _hasBackend = false;
        using var standIn = new CpuRenderBackend(Present);
        standIn.Resize(_size);
        Backend = _recovery.Replace(SetAside(standIn), this, static window => window.StartGpu(), static window => new CpuRenderBackend(window.Present));
        Backend.Resize(_size);
        _hasBackend = true;
        _exposed.OnNext(default);
    }

    /// <summary>Puts a stand-in where the backend was.</summary>
    /// <param name="standIn">The stand-in.</param>
    /// <returns>The backend it took the place of.</returns>
    private IRenderBackend SetAside(IRenderBackend standIn)
    {
        var lost = Backend;
        Backend = standIn;
        return lost;
    }

    /// <summary>Binds the globals, makes the toplevel and waits for its first configure.</summary>
    private void Setup()
    {
        var registry = _connection.NewId();
        Send(DisplayId, WaylandProtocol.DisplayGetRegistry, registry);
        _objects.Registry = registry;
        _objects.Callback = _connection.NewId();
        Send(DisplayId, WaylandProtocol.DisplaySync, _objects.Callback);
        WaitUntil(() => _synced);

        _objects.Compositor = Bind(registry, WaylandProtocol.CompositorInterface, _globals.Compositor, WaylandProtocol.CompositorVersion);
        _objects.Shm = Bind(registry, WaylandProtocol.ShmInterface, _globals.Shm, WaylandProtocol.ShmVersion);
        _objects.WmBase = Bind(registry, WaylandProtocol.WmBaseInterface, _globals.WmBase, WaylandProtocol.WmBaseVersion);
        _objects.Seat = _globals.Seat.Name == 0 ? 0 : Bind(registry, WaylandProtocol.SeatInterface, _globals.Seat, WaylandProtocol.SeatVersion);
        _objects.Output = _globals.Output.Name == 0 ? 0 : Bind(registry, WaylandProtocol.OutputInterface, _globals.Output, WaylandProtocol.OutputVersion);
        if (_objects.Seat != 0 && _globals.DataDeviceManager.Name != 0)
        {
            var manager = Bind(registry, WaylandProtocol.DataDeviceManagerInterface, _globals.DataDeviceManager, WaylandProtocol.DataDeviceManagerVersion);
            _clipboard.Attach(manager, _objects.Seat);
        }

        if (_objects.Seat != 0 && _globals.TextInput.Name != 0)
        {
            _inputMethod.Attach(
                Bind(registry, WaylandTextInput.ManagerInterface, _globals.TextInput, WaylandTextInput.Version),
                _objects.Seat,
                Math.Min(WaylandTextInput.Version, _globals.TextInput.Version));
        }

        _objects.Surface = _connection.NewId();
        Send(_objects.Compositor, WaylandProtocol.CompositorCreateSurface, _objects.Surface);
        _objects.XdgSurface = _connection.NewId();
        _connection.Writer.Begin(_objects.WmBase, WaylandProtocol.WmBaseGetXdgSurface);
        _connection.Writer.WriteUInt(_objects.XdgSurface);
        _connection.Writer.WriteUInt(_objects.Surface);
        _connection.Writer.End();
        FollowFractionalScale(registry);
        if (_globals.Dmabuf.Name != 0 && _globals.Dmabuf.Version >= WaylandDmabufPool.Version)
        {
            _dmabuf = new(_connection, Bind(registry, WaylandDmabufPool.Interface, _globals.Dmabuf, WaylandDmabufPool.Version));
        }

        _objects.Toplevel = _connection.NewId();
        Send(_objects.XdgSurface, WaylandProtocol.XdgSurfaceGetToplevel, _objects.Toplevel);
        _connection.Writer.Begin(_objects.Toplevel, WaylandProtocol.ToplevelSetAppId);
        _connection.Writer.WriteString(_applicationId);
        _connection.Writer.End();
        SetIcon(registry, AppIconResources.Read(Assembly.GetEntryAssembly(), AppIconResources.WindowIcon));
        AskForDecorations(registry);
        ExportForDialogs(registry);
        BindCursorShapes(registry);
        BindActivation(registry);
        _connection.Writer.Begin(_objects.Surface, WaylandProtocol.SurfaceCommit);
        _connection.Writer.End();
        _connection.Flush();
        WaitUntil(() => _configured);
    }

    /// <summary>Sets the window's icon when the program has one and the compositor takes icons.</summary>
    /// <param name="registry">The registry object.</param>
    /// <param name="data">The icon's pixels.</param>
    private void SetIcon(uint registry, ReadOnlySpan<byte> data)
    {
        if (_globals.ToplevelIcon.Name == 0 || data.IsEmpty)
        {
            return;
        }

        var manager = Bind(registry, WaylandToplevelIcon.ManagerInterface, _globals.ToplevelIcon, 1);
        _icon.Set(_connection, manager, _objects.Shm, _objects.Toplevel, _applicationId, data);
    }

    /// <summary>Binds window activation when the compositor offers it, and takes the token a launcher passed, once.</summary>
    /// <param name="registry">The registry object.</param>
    private void BindActivation(uint registry)
    {
        if (_globals.Activation.Name == 0)
        {
            return;
        }

        _activation.Attach(Bind(registry, WaylandActivation.Interface, _globals.Activation, 1));
        _activation.Use(Environment.GetEnvironmentVariable(WaylandActivation.TokenVariable) ?? string.Empty, _objects.Surface);

        // A token is used once, so a program this one starts must not inherit it.
        Environment.SetEnvironmentVariable(WaylandActivation.TokenVariable, null);
    }

    /// <summary>Binds the cursor shape manager when the compositor offers it; without it pointers are drawn from the cursor theme.</summary>
    /// <param name="registry">The registry object.</param>
    private void BindCursorShapes(uint registry)
    {
        if (_globals.CursorShapes.Name == 0)
        {
            var surface = _connection.NewId();
            Send(_objects.Compositor, WaylandProtocol.CompositorCreateSurface, surface);
            _themeCursor.Attach(surface, _objects.Shm);
            return;
        }

        _objects.CursorShapes = Bind(registry, WaylandCursorShapes.ManagerInterface, _globals.CursorShapes, 1);
        AskForCursorDevice();
    }

    /// <summary>Gets the pointer's shape device, once there are both a pointer and a manager.</summary>
    private void AskForCursorDevice()
    {
        if (_objects.CursorShapes == 0 || _objects.Pointer == 0 || _objects.CursorDevice != 0)
        {
            return;
        }

        _objects.CursorDevice = _connection.NewId();
        _connection.Writer.Begin(_objects.CursorShapes, WaylandCursorShapes.ManagerGetPointer);
        _connection.Writer.WriteUInt(_objects.CursorDevice);
        _connection.Writer.WriteUInt(_objects.Pointer);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Shows the asked-for pointer shape while the pointer is in the window. The compositor forgets it when the pointer leaves.</summary>
    private void ShowCursor()
    {
        if (_enterSerial == 0)
        {
            return;
        }

        if (_objects.CursorDevice == 0)
        {
            _themeCursor.Show(_objects.Pointer, _enterSerial, _cursor, Scale);
            return;
        }

        _connection.Writer.Begin(_objects.CursorDevice, WaylandCursorShapes.DeviceSetShape);
        _connection.Writer.WriteUInt(_enterSerial);
        _connection.Writer.WriteUInt(WaylandCursorShapes.ShapeOf(_cursor));
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Exports the toplevel so the desktop can keep its file chooser above this window.</summary>
    /// <param name="registry">The registry object.</param>
    private void ExportForDialogs(uint registry)
    {
        if (_globals.Exporter.Name == 0)
        {
            return;
        }

        var exporter = Bind(registry, WaylandProtocol.ExporterInterface, _globals.Exporter, 1);
        _exported = _connection.NewId();
        const int exportToplevel = 1;
        _connection.Writer.Begin(exporter, exportToplevel);
        _connection.Writer.WriteUInt(_exported);
        _connection.Writer.WriteUInt(_objects.Surface);
        _connection.Writer.End();
    }

    /// <summary>
    /// Asks the compositor to draw the window's title bar and frame. Without this request a compositor that can draw them leaves the
    /// window bare, because a client is taken to draw its own unless it says otherwise. A compositor without the global draws none.
    /// </summary>
    /// <param name="registry">The registry object.</param>
    private void AskForDecorations(uint registry)
    {
        if (_globals.Decoration.Name == 0 || Environment.GetEnvironmentVariable(OwnFrameVariable) is { Length: > 0 })
        {
            return;
        }

        var manager = Bind(registry, WaylandProtocol.DecorationManagerInterface, _globals.Decoration, 1);
        _objects.Decoration = _connection.NewId();
        _connection.Writer.Begin(manager, WaylandProtocol.DecorationManagerGetToplevelDecoration);
        _connection.Writer.WriteUInt(_objects.Decoration);
        _connection.Writer.WriteUInt(_objects.Toplevel);
        _connection.Writer.End();
        Send(_objects.Decoration, WaylandProtocol.ToplevelDecorationSetMode, WaylandProtocol.DecorationModeServerSide);

        // The compositor answers with the mode it settled on. Until it says otherwise the frame is taken to be its own.
        _systemFrame = true;
    }

    /// <summary>
    /// Handles the compositor's word on who draws the title bar and frame. A compositor may offer the protocol and still leave the
    /// frame to the application, and the app then lays its own buttons out.
    /// </summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event's arguments.</param>
    /// <returns><see langword="true"/> when the event was the decoration's.</returns>
    private bool TryHandleDecoration(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (_objects.Decoration == 0 || objectId != _objects.Decoration)
        {
            return false;
        }

        if (opcode == WaylandProtocol.ToplevelDecorationConfigure)
        {
            _systemFrame = reader.ReadUInt() == WaylandProtocol.DecorationModeServerSide;
            _resized.OnNext(_size);
        }

        return true;
    }

    /// <summary>Sends a request of the toplevel that starts from the last press: the seat, the press's serial and, for a resize, the edges.</summary>
    /// <param name="opcode">The request.</param>
    /// <param name="edges">The edges a resize drags, or <see langword="null"/> for a move.</param>
    private void SendFromPress(int opcode, uint? edges)
    {
        if (_objects.Seat == 0)
        {
            return;
        }

        _connection.Writer.Begin(_objects.Toplevel, opcode);
        _connection.Writer.WriteUInt(_objects.Seat);
        _connection.Writer.WriteUInt(_serial);
        if (edges is { } dragged)
        {
            _connection.Writer.WriteUInt(dragged);
        }

        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Asks for the surface's scale as a fraction, where the compositor can report one and can show a buffer at another size.</summary>
    /// <param name="registry">The registry object.</param>
    private void FollowFractionalScale(uint registry)
    {
        if (_globals.FractionalScale.Name == 0 || _globals.Viewporter.Name == 0)
        {
            return;
        }

        var manager = Bind(registry, WaylandProtocol.FractionalScaleManagerInterface, _globals.FractionalScale, 1);
        var viewporter = Bind(registry, WaylandProtocol.ViewporterInterface, _globals.Viewporter, 1);
        _objects.FractionalScale = _connection.NewId();
        SendForSurface(manager, WaylandProtocol.FractionalScaleManagerGetScale, _objects.FractionalScale);
        _objects.Viewport = _connection.NewId();
        SendForSurface(viewporter, WaylandProtocol.ViewporterGetViewport, _objects.Viewport);
    }

    /// <summary>Sends a request that makes an object for the window's surface.</summary>
    /// <param name="objectId">The object asked.</param>
    /// <param name="opcode">The request.</param>
    /// <param name="created">The id of the object it makes.</param>
    private void SendForSurface(uint objectId, int opcode, uint created)
    {
        _connection.Writer.Begin(objectId, opcode);
        _connection.Writer.WriteUInt(created);
        _connection.Writer.WriteUInt(_objects.Surface);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Sends a request with one object id argument.</summary>
    /// <param name="objectId">The object.</param>
    /// <param name="opcode">The request.</param>
    /// <param name="argument">The argument.</param>
    private void Send(uint objectId, int opcode, uint argument)
    {
        _connection.Writer.Begin(objectId, opcode);
        _connection.Writer.WriteUInt(argument);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Binds a registry global.</summary>
    /// <param name="registry">The registry object.</param>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="global">The advertised global.</param>
    /// <param name="wanted">The newest version the platform layer implements.</param>
    /// <returns>The new object id.</returns>
    /// <exception cref="PlatformNotSupportedException">The compositor does not offer the global.</exception>
    private uint Bind(uint registry, string interfaceName, in WaylandGlobal global, uint wanted)
    {
        if (global.Name == 0)
        {
            throw new PlatformNotSupportedException($"The Wayland compositor does not offer {interfaceName}.");
        }

        var id = _connection.NewId();
        _connection.Writer.Begin(registry, WaylandProtocol.RegistryBind);
        _connection.Writer.WriteUInt(global.Name);
        _connection.Writer.WriteString(interfaceName);
        _connection.Writer.WriteUInt(Math.Min(wanted, global.Version));
        _connection.Writer.WriteUInt(id);
        _connection.Writer.End();
        _connection.Flush();
        return id;
    }

    /// <summary>Handles one event from the compositor.</summary>
    /// <param name="reader">The event.</param>
    private void Dispatch(ref WaylandMessageReader reader)
    {
        try
        {
            Route(ref reader);
        }
        catch (ArgumentOutOfRangeException) when (reader.IsShort)
        {
            // Another program wrote an event that does not hold its arguments. It is left out, and the window goes on.
        }
    }

    /// <summary>Hands an event to whatever it is for.</summary>
    /// <param name="reader">The event.</param>
    private void Route(ref WaylandMessageReader reader)
    {
        var (objectId, opcode, _) = reader.Header;

        // Object 0 is the null object, which never receives events. The window's objects that are not made yet hold 0, so an event for it
        // would be read as one of theirs, with arguments it does not carry.
        if (objectId == 0)
        {
            return;
        }

        if (objectId == DisplayId)
        {
            WaylandCoordinates.HandleDisplay(opcode, ref reader);
        }
        else if (objectId == _objects.Registry)
        {
            HandleRegistry(opcode, ref reader);
        }
        else if (objectId == _objects.Callback && opcode == 0)
        {
            _synced = true;
        }
        else
        {
            DispatchWindow(objectId, opcode, ref reader);
        }
    }

    /// <summary>Handles an event of the shell, the seat or a buffer.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void DispatchWindow(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (objectId == _objects.WmBase && opcode == WaylandProtocol.WmBasePing)
        {
            Send(_objects.WmBase, WaylandProtocol.WmBasePong, reader.ReadUInt());
        }
        else if (objectId == _objects.XdgSurface && opcode == 0)
        {
            Send(_objects.XdgSurface, WaylandProtocol.XdgSurfaceAckConfigure, reader.ReadUInt());
            _configured = true;
        }
        else if (objectId == _objects.Toplevel)
        {
            HandleToplevel(opcode, ref reader);
        }
        else if (objectId == _exported && opcode == 0)
        {
            _portalParent = $"wayland:{reader.ReadString()}";
        }
        else if (objectId == _objects.FractionalScale && opcode == WaylandProtocol.FractionalScalePreferred)
        {
            // The compositor reports the scale in 120ths, so 1.25 and 1.5 are exact.
            _fraction = DisplayScale.Resolve(reader.ReadUInt() / WaylandProtocol.FractionalScaleUnits);
            ApplySize();
        }
        else
        {
            DispatchInput(objectId, opcode, ref reader);
        }
    }

    /// <summary>Handles an event of the seat, its pointer or keyboard, or a released buffer.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void DispatchInput(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        _clipboard.Scale = Scale;
        if (TryHandleExtension(objectId, opcode, ref reader) || _clipboard.TryHandle(objectId, opcode, ref reader) || TryHandleDecoration(objectId, opcode, ref reader))
        {
            return;
        }

        if (objectId == _objects.Seat && opcode == 0)
        {
            HandleSeat(reader.ReadUInt());
        }
        else if (objectId == _objects.Pointer || objectId == _objects.Touch)
        {
            HandlePointing(objectId, opcode, ref reader);
        }
        else if (objectId == _objects.Keyboard)
        {
            HandleKeyboard(opcode, ref reader);
        }
        else if (objectId == _objects.Output)
        {
            HandleOutput(opcode, ref reader);
        }
        else
        {
            HandleBuffer(objectId, opcode, ref reader);
        }
    }

    /// <summary>Handles an event of window activation or the input method.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    /// <returns><see langword="true"/> when the event was one of theirs.</returns>
    private bool TryHandleExtension(uint objectId, int opcode, ref WaylandMessageReader reader) =>
        _activation.TryHandle(objectId, opcode, ref reader) || _inputMethod.TryHandle(objectId, opcode, ref reader);

    /// <summary>Handles an event of the pointer or the touchscreen.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandlePointing(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (objectId == _objects.Pointer)
        {
            HandlePointer(opcode, ref reader);
            return;
        }

        var serial = _touch.Handle(opcode, ref reader, Scale, _modifiers);
        _serial = serial == 0 ? _serial : serial;
    }

    /// <summary>Handles an event of a frame buffer: the compositor made one, or is done with one.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleBuffer(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        var handled = _dmabuf?.Handle(objectId, opcode, ref reader) ?? DmabufEvent.None;
        if (handled == DmabufEvent.BuffersReady)
        {
            // Frames drawn while the buffers were being made were skipped, so the window asks for one now.
            _exposed.OnNext(default);
        }
        else if (handled == DmabufEvent.None && opcode == 0)
        {
            _ = _pool?.Release(objectId);
        }
    }

    /// <summary>Records the globals the compositor offers.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleRegistry(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode == 1)
        {
            if (_globals.RemoveOutput(reader.ReadUInt()))
            {
                _displaysChanged.OnNext(default);
            }

            return;
        }

        if (opcode != 0)
        {
            return;
        }

        var name = reader.ReadUInt();
        var interfaceName = reader.ReadString();
        _globals.Record(interfaceName, new(name, reader.ReadUInt()));

        // Displays told of while the window is being set up are the ones already there.
        if (_configured && interfaceName == WaylandProtocol.OutputInterface)
        {
            _displaysChanged.OnNext(default);
        }
    }

    /// <summary>Handles xdg_toplevel events: a new size or a close request.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleToplevel(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode == 1)
        {
            ReportClose();
            return;
        }

        if (opcode != 0)
        {
            return;
        }

        var width = reader.ReadInt();
        var height = reader.ReadInt();

        // The states come as an array of 32 bit values: its length in bytes, then the values.
        var states = WindowStates.None;
        for (var left = reader.ReadUInt() / sizeof(uint); left != 0; left--)
        {
            states = WaylandToplevelStates.Add(states, reader.ReadUInt());
        }

        if (states != _states)
        {
            _states = states;
            _stateChanged.OnNext(states);
        }

        if (width <= 0 || height <= 0)
        {
            return;
        }

        _logical = new(width, height);
        ApplySize();
    }

    /// <summary>Follows the scale of the display: the compositor sizes the window in its own units and the window draws that many times more pixels.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleOutput(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode != WaylandProtocol.OutputScale)
        {
            return;
        }

        // A buffer scale is a whole number, so the user's own setting is rounded to the nearest one.
        var scale = Math.Max(1, (int)Math.Round(DisplayScale.Resolve(reader.ReadInt())));
        if (scale == _bufferScale || _objects.FractionalScale != 0)
        {
            // A compositor that reports the scale as a fraction sizes the surface through its viewport, and the buffer scale stays one.
            return;
        }

        _bufferScale = scale;
        ApplySize();
    }

    /// <summary>Sizes the drawing area in device pixels from the size the compositor gave and the display's scale, and reports a change.</summary>
    private void ApplySize()
    {
        var scale = Scale;
        var size = new SurfaceSize((int)Math.Round(_logical.Width * scale), (int)Math.Round(_logical.Height * scale));

        // The compositor works the size out from what other programs ask of it, so one that cannot be drawn is ignored.
        if (size == _size || !WindowSizes.CanDraw(size.Width, size.Height))
        {
            return;
        }

        _size = size;
        if (_hasBackend)
        {
            Backend.Resize(_size);
        }

        _resized.OnNext(size);
    }

    /// <summary>Asks for the pointer and keyboard the seat offers.</summary>
    /// <param name="capabilities">The capability bits.</param>
    private void HandleSeat(uint capabilities)
    {
        if ((capabilities & WaylandProtocol.SeatPointer) != 0 && _objects.Pointer == 0)
        {
            _objects.Pointer = _connection.NewId();
            Send(_objects.Seat, WaylandProtocol.SeatGetPointer, _objects.Pointer);
            AskForCursorDevice();
        }

        if ((capabilities & WaylandProtocol.SeatTouch) != 0 && _objects.Touch == 0)
        {
            _objects.Touch = _connection.NewId();
            Send(_objects.Seat, WaylandProtocol.SeatGetTouch, _objects.Touch);
        }

        if ((capabilities & WaylandProtocol.SeatKeyboard) == 0 || _objects.Keyboard != 0)
        {
            return;
        }

        _objects.Keyboard = _connection.NewId();
        Send(_objects.Seat, WaylandProtocol.SeatGetKeyboard, _objects.Keyboard);
    }

    /// <summary>Turns wl_pointer events into window events.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandlePointer(int opcode, ref WaylandMessageReader reader)
    {
        switch (opcode)
        {
            case WaylandProtocol.PointerEnter:
                {
                    _enterSerial = reader.ReadUInt();
                    _ = reader.ReadUInt();
                    MovePointer(ref reader);
                    ShowCursor();
                    break;
                }

            case WaylandProtocol.PointerMotion:
                {
                    _ = reader.ReadUInt();
                    MovePointer(ref reader);
                    break;
                }

            case WaylandProtocol.PointerLeave:
                {
                    _enterSerial = 0;
                    _pointerLeft.OnNext(default);
                    break;
                }

            case WaylandProtocol.PointerButton:
                {
                    _serial = reader.ReadUInt();
                    _ = reader.ReadUInt();
                    var button = EvdevInput.ToButton(reader.ReadUInt());
                    PressButton(button, reader.ReadUInt() == WaylandProtocol.PointerPressed);
                    break;
                }

            case WaylandProtocol.PointerAxis:
                {
                    _ = reader.ReadUInt();
                    var vertical = reader.ReadUInt() == WaylandProtocol.PointerVerticalAxis;
                    var notches = EvdevInput.ToNotches(reader.ReadFixed());
                    _scrolled.OnNext(new(vertical ? 0 : notches, vertical ? notches : 0, _modifiers));
                    break;
                }
        }
    }

    /// <summary>Reports a pointer button going down or coming up and keeps track of the buttons held.</summary>
    /// <param name="button">The button.</param>
    /// <param name="pressed">Whether it went down.</param>
    private void PressButton(PointerButtons button, bool pressed)
    {
        if (button == PointerButtons.None)
        {
            return;
        }

        _held = pressed ? _held | button : _held & ~button;
        (pressed ? _pointerDown : _pointerUp).OnNext(new(_pointer.X, _pointer.Y, button, _modifiers));
    }

    /// <summary>Reads a pointer position and reports the move.</summary>
    /// <param name="reader">The event arguments, at the x coordinate.</param>
    private void MovePointer(ref WaylandMessageReader reader)
    {
        // The compositor reports the pointer in its own units, and the app works in device pixels.
        var scale = Scale;
        var x = (int)Math.Round(reader.ReadFixed() * scale);
        var y = (int)Math.Round(reader.ReadFixed() * scale);
        _pointer = new(x, y, _held, _modifiers);
        _pointerMoved.OnNext(_pointer);
    }

    /// <summary>Turns wl_keyboard events into window events.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleKeyboard(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode == WaylandProtocol.KeyboardKeymap)
        {
            // The key map comes as a file, which the keyboard reads and closes.
            var format = reader.ReadUInt();
            if (_connection.TryTakeDescriptor(out var keymap))
            {
                _keyboard.LoadKeymap(keymap, format, reader.ReadUInt());
            }
        }
        else if (opcode == WaylandProtocol.KeyboardKey)
        {
            _serial = reader.ReadUInt();
            _ = reader.ReadUInt();
            var code = reader.ReadUInt();
            var pressed = reader.ReadUInt() == WaylandProtocol.KeyboardPressed;
            if (pressed)
            {
                _repeat.Press(code, Environment.TickCount64);
            }
            else
            {
                _repeat.Release(code);
            }

            TypeKey(code, pressed);
        }
        else if (opcode == WaylandProtocol.KeyboardLeave)
        {
            _repeat.Stop();
        }
        else if (opcode == WaylandProtocol.KeyboardRepeatInfo)
        {
            var rate = reader.ReadInt();
            _repeat.Configure(rate, reader.ReadInt());
        }
        else if (opcode == WaylandProtocol.KeyboardModifiers)
        {
            _ = reader.ReadUInt();
            _keyboard.SetModifiers(reader.ReadUInt(), reader.ReadUInt(), reader.ReadUInt(), reader.ReadUInt());
            _modifiers = _keyboard.Modifiers;
        }
    }

    /// <summary>Reports a key going down or up, with the text a press types.</summary>
    /// <param name="code">The evdev key code.</param>
    /// <param name="pressed">Whether it went down.</param>
    private void TypeKey(uint code, bool pressed)
    {
        (pressed ? _keyDown : _keyUp).OnNext(new(_keyboard.ToKey(code), _keyboard.HeldAfter(code, pressed)));

        // The key may have closed the window, which then types nothing.
        var types = pressed && Volatile.Read(ref _disposed) == 0;
        var scalar = types && (_modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0 ? _keyboard.ToScalar(code) : 0;
        if (scalar != 0 && Rune.TryCreate(scalar, out var character))
        {
            _textInput.OnNext(new(character, _modifiers));
        }
    }

    /// <summary>
    /// Reports a request to close. One that arrives while nothing follows the events, as during opening, is kept for a later pump,
    /// because a lost request leaves the window open for good.
    /// </summary>
    private void ReportClose()
    {
        _closeKept = !_closeRequested.HasObservers;
        _closeRequested.OnNext(default);
    }

    /// <summary>Tells the compositor how the buffer's pixels map to the window's size, when that changed. The next commit applies it with the buffer.</summary>
    /// <param name="writer">The request writer.</param>
    private void SendScale(WaylandMessageWriter writer)
    {
        if (_sentScale != _bufferScale)
        {
            _sentScale = _bufferScale;
            writer.Begin(_objects.Surface, WaylandProtocol.SurfaceSetBufferScale);
            writer.WriteInt(_bufferScale);
            writer.End();
        }

        if (_objects.Viewport == 0 || _sentDestination == _logical)
        {
            return;
        }

        // The buffer holds device pixels; the viewport shows it at the window's size in the compositor's units.
        _sentDestination = _logical;
        writer.Begin(_objects.Viewport, WaylandProtocol.ViewportSetDestination);
        writer.WriteInt(_logical.Width);
        writer.WriteInt(_logical.Height);
        writer.End();
    }

    /// <summary>Copies a finished frame into a free buffer and commits it.</summary>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes per line.</param>
    private void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        // The backend is made only after the first configure, so the window is always configured here.
        if (!FramePresentation.CanPresent(Volatile.Read(ref _disposed) != 0, _connection.CanSend, size))
        {
            return;
        }

        if (_pool is null || _pool.Width != size.Width || _pool.Height != size.Height)
        {
            _pool?.Dispose();
            _pool = new(_connection, _objects.Shm, size.Width, size.Height);
        }

        if (!_pool.TryAcquire(out var index))
        {
            return;
        }

        pixels[..(stride * size.Height)].CopyTo(_pool.Pixels(index));
        Commit(_pool.BufferId(index), size);
    }

    /// <summary>Shows a buffer that holds a finished frame.</summary>
    /// <param name="buffer">The wl_buffer id.</param>
    /// <param name="size">The frame size.</param>
    private void Commit(uint buffer, SurfaceSize size)
    {
        var writer = _connection.Writer;
        SendScale(writer);
        writer.Begin(_objects.Surface, WaylandProtocol.SurfaceAttach);
        writer.WriteUInt(buffer);
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.End();
        writer.Begin(_objects.Surface, WaylandProtocol.SurfaceDamageBuffer);
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.WriteInt(size.Width);
        writer.WriteInt(size.Height);
        writer.End();
        writer.Begin(_objects.Surface, WaylandProtocol.SurfaceCommit);
        writer.End();
        _connection.Flush();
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
