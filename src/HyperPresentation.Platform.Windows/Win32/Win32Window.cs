// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Shared;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>A native Win32 window that draws the app's canvas through a render backend and reports its input as observables.</summary>
[SupportedOSPlatform("windows")]
[DebuggerDisplay("Win32Window: {ClientSize}")]
public sealed class Win32Window : IPlatformWindow
{
    /// <summary>The window class name.</summary>
    internal const string ClassName = "HyperPresentationWindow";

    /// <summary>The slot of the user data in the window, GWLP_USERDATA.</summary>
    internal const int UserDataSlot = -21;

    /// <summary>The registered clipboard format name of a PNG picture.</summary>
    private const string PngFormat = "PNG";

    /// <summary>The command that shows a minimised window as it was.</summary>
    private const int RestoreCommand = 9;

    /// <summary>The ShowWindow command that maximises a window.</summary>
    private const int MaximizeCommand = 3;

    /// <summary>The message that carries the files dropped on the window.</summary>
    private const uint DropFiles = 0x0233;

    /// <summary>The WS_OVERLAPPEDWINDOW style.</summary>
    private const uint OverlappedWindow = 0x00CF0000;

    /// <summary>The CW_USEDEFAULT position and size.</summary>
    private const int UseDefault = unchecked((int)0x80000000);

    /// <summary>The SW_SHOW command.</summary>
    private const int ShowCommand = 5;

    /// <summary>The WM_SIZE message, which follows a window being minimized or restored.</summary>
    private const uint SizeMessage = 0x0005;

    /// <summary>The WM_ACTIVATE message, which says the window became the active one or stopped being it.</summary>
    private const uint ActivateMessage = 0x0006;

    /// <summary>The mask of the low word of a message parameter, which holds the activation state (WA_INACTIVE is 0).</summary>
    private const nuint LowWordMask = 0xFFFF;

    /// <summary>The WM_GETOBJECT message, which assistive technologies use to ask for the window's accessible object.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The WM_ERASEBKGND message.</summary>
    private const uint EraseBackground = 0x0014;

    /// <summary>The WM_SETCURSOR message.</summary>
    private const uint SetCursorMessage = 0x0020;

    /// <summary>The size of a MSG in bytes on 64-bit Windows.</summary>
    private const int MessageSize = 48;

    /// <summary>The size of a BITMAPINFOHEADER in bytes.</summary>
    private const int BitmapHeaderSize = 40;

    /// <summary>The number of ints in a POINT.</summary>
    private const int PointSize = 2;

    /// <summary>The PM_REMOVE flag.</summary>
    private const uint RemoveMessage = 1;

    /// <summary>The QS_ALLINPUT wake mask.</summary>
    private const uint AllInput = 0x04FF;

    /// <summary>
    /// MWMO_INPUTAVAILABLE: the wait also ends for input that is already in the queue. Without it, input that a PeekMessage already
    /// saw does not wake the wait.
    /// </summary>
    private const uint InputAvailable = 0x0004;

    /// <summary>The WM_DPICHANGED message.</summary>
    private const uint DpiChanged = 0x02E0;

    /// <summary>The mask of the dots per inch in the first parameter of WM_DPICHANGED.</summary>
    private const nuint DpiMask = 0xFFFF;

    /// <summary>DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2: the window draws at each display's own scale instead of being stretched by Windows.</summary>
    private const nint PerMonitorAware = -4;

    /// <summary>SWP_NOZORDER and SWP_NOACTIVATE: the window keeps its place in the stack and does not take the focus.</summary>
    private const uint KeepOrderAndFocus = 0x0014;

    /// <summary>The index of the right edge in a RECT.</summary>
    private const int RightIndex = 2;

    /// <summary>The index of the bottom edge in a RECT.</summary>
    private const int BottomIndex = 3;

    /// <summary>The numbers in a rectangle.</summary>
    private const int RectangleValues = 4;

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

    /// <summary>What the settings ask the window to draw with.</summary>
    private readonly RenderBackendPreference _preference;

    /// <summary>Makes the backend that replaces a lost one.</summary>
    private readonly BackendRecovery _recovery = new();

    /// <summary>The window handle.</summary>
    private readonly long _window;

    /// <summary>Carries the files dropped on the window, on the thread that pumps it.</summary>
    private readonly Signal<string[]> _drops = new();

    /// <summary>Carries the files dropped on the window with the place they were dropped, on the thread that pumps it.</summary>
    private readonly Signal<DroppedFiles> _droppedFiles = new();

    /// <summary>Follows the input method's messages.</summary>
    private readonly Win32InputMethod _inputMethod;

    /// <summary>The render backend, made once the window exists. It is still <see langword="null"/> while Windows sends the messages of window creation.</summary>
    private IRenderBackend? _backend;

    /// <summary>The GCHandle that lets the window procedure find this instance.</summary>
    private GCHandle _self;

    /// <summary>Tells the system's news, made when first asked for.</summary>
    private SystemNotices? _system;

    /// <summary>The cursor shown over the client area.</summary>
    private long _cursor;

    /// <summary>The size of the drawing area.</summary>
    private SurfaceSize _size = new(Win32Cursors.InitialWidth, Win32Cursors.InitialHeight);

    /// <summary>The device pixels of one layout unit on the display the window is on.</summary>
    private double _scale = 1;

    /// <summary>Where the window was before it filled the screen, or <see langword="null"/> while it does not.</summary>
    private Win32Placement? _windowed;

    /// <summary>One once the window is disposed.</summary>
    private int _disposed;

    /// <summary>Whether Windows has a leave notification armed for this window.</summary>
    private bool _trackingLeave;

    /// <summary>The states the window was last reported to be in.</summary>
    private WindowStates _states;

    /// <summary>Whether Windows last said the window is the active one.</summary>
    private bool _active;

    /// <summary>Whether a close was asked for while nothing followed the events, so it is still to be reported.</summary>
    private bool _closeKept;

    /// <summary>
    /// The first exception the window procedure caught, kept to be thrown from <see cref="PumpEvents"/>: an exception cannot leave the
    /// window procedure, because Windows' native frames are on the stack below it.
    /// </summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Initializes a new instance of the <see cref="Win32Window"/> class.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to UI Automation.</param>
    /// <exception cref="PlatformNotSupportedException">The process is not a 64 bit process, or the window could not be created.</exception>
    public Win32Window(RenderBackendPreference preference, IAccessibilityBridge accessibility)
    {
        ArgumentNullException.ThrowIfNull(accessibility);

        // The window class and message buffers below have the sizes of the 64 bit structures.
        SixtyFourBitProcess.Require();
        _preference = preference;
        _inputMethod = Win32InputMethod.ForWindows(_textInput, _surroundingSelected);
        Accessibility = accessibility;
        _self = GCHandle.Alloc(this);
        _cursor = NativeMethods.LoadCursor(0, Win32Cursors.Arrow);
        var instance = NativeMethods.GetModuleHandle(null);
        Win32WindowClass.RegisterClass(instance);

        // Without this Windows draws the window at 96 dots per inch and stretches it, which blurs text on a scaled display.
        // The call fails harmlessly when the process already chose, as an application manifest does.
        _ = NativeMethods.SetProcessDpiAwarenessContext(PerMonitorAware);

        // The window starts untitled; the app names it with SetTitle.
        var made = NativeMethods.CreateWindow(
            0,
            ClassName,
            string.Empty,
            OverlappedWindow,
            UseDefault,
            UseDefault,
            Win32Cursors.InitialWidth,
            Win32Cursors.InitialHeight,
            0,
            0,
            instance,
            GCHandle.ToIntPtr(_self));
        _window = Created(made, _self);

        // Files dropped on the window arrive as messages once the window says it takes them.
        NativeMethods.DragAcceptFiles((nint)_window, 1);

        // The Direct3D swap chain belongs to the window, so the backend is made once the window exists.
        _scale = DisplayScale.FromDpi(NativeMethods.GetDpiForWindow((nint)_window));
        _size = ReadClientSize();
        _backend = RenderBackendSelector.Choose(
            preference,
            this,
            static window => Win32GpuBackends.Start(window._preference, (nint)window._window),
            static window => new CpuRenderBackend(window.Present)).Backend;
        _backend.Resize(_size);
        (accessibility as IWin32AccessibilityBridge)?.AttachWindow(_window);
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize => _size;

    /// <inheritdoc/>
    public double Scale => _scale;

    /// <inheritdoc/>
    public bool IsMaximized => NativeMethods.IsZoomed((nint)_window) != 0;

    /// <inheritdoc/>
    public bool IsFullScreen => _windowed is not null;

    /// <inheritdoc/>
    public bool IsActive => _active;

    /// <inheritdoc/>
    public long NativeHandle => _window;

    /// <inheritdoc/>
    public ISystemMonitor SystemMonitor => _system ??= new(Win32Preferences.Read());

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin
    {
        get
        {
            // The point starts as the corner of the client area, and Windows turns it into screen pixels in place.
            Span<int> point = stackalloc int[PointSize];
            return Volatile.Read(ref _disposed) == 0 && NativeMethods.ClientToScreen((nint)_window, point) != 0 ? new(point[0], point[1]) : default;
        }
    }

    /// <inheritdoc/>
    public PlatformTraits Traits { get; } = new(InputConventions.Windows, RenderBackendKind.Direct3D12);

    /// <inheritdoc/>
    public IRenderBackend Backend => Opened(_backend);

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility { get; }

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
    public IObservable<TextComposition> Compositions => _inputMethod.Compositions;

    /// <summary>Gets the native window handle (HWND), for code that talks to the shell or UI Automation about this window.</summary>
    public long WindowHandle => _window;

    /// <summary>Checks that Windows made the window, releasing the handle that would have found it when it did not.</summary>
    /// <param name="window">What CreateWindowEx returned: 0 when it failed.</param>
    /// <param name="self">The handle the window procedure would have used to find the window.</param>
    /// <returns>The window.</returns>
    /// <exception cref="PlatformNotSupportedException">Windows could not create the window.</exception>
    public static long Created(nint window, GCHandle self)
    {
        if (window != 0)
        {
            return window;
        }

        self.Free();
        throw new PlatformNotSupportedException("Windows could not create the window.");
    }

    /// <summary>Gets the backend of a window that finished opening.</summary>
    /// <param name="backend">The backend, which is <see langword="null"/> only while Windows still sends messages from inside CreateWindowEx.</param>
    /// <returns>The backend.</returns>
    /// <exception cref="InvalidOperationException">The window is not open yet.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IRenderBackend Opened(IRenderBackend? backend) => backend ?? throw new InvalidOperationException("The window is not open yet.");

    /// <summary>Resizes the backend, when there is one yet: Windows sends the first size from inside CreateWindowEx, before it exists.</summary>
    /// <param name="backend">The backend, or <see langword="null"/>.</param>
    /// <param name="size">The new size.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Resize(IRenderBackend? backend, SurfaceSize size) => backend?.Resize(size);

    /// <summary>Disposes the backend, when the window got as far as making one.</summary>
    /// <param name="backend">The backend, or <see langword="null"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Release(IRenderBackend? backend) => backend?.Dispose();

    /// <inheritdoc/>
    public IObservable<string[]> PickPaths(FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new DeferSignal<string[]>(() => new ImmediateReturnSignal<string[]>(CommonItemDialog.Choose((nint)_window, request)));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<uint> PickColor(uint initial) =>
        new DeferSignal<uint>(() => Win32ColorChooser.Choose((nint)_window, initial) is { } chosen ? new ImmediateReturnSignal<uint>(chosen) : ImmutableEmptySignal<uint>.Instance);

    /// <inheritdoc/>
    public IObservable<MessageResult> ShowMessage(MessageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new DeferSignal<MessageResult>(() => new ImmediateReturnSignal<MessageResult>(Win32MessageBox.Show((nint)_window, request)));
    }

    /// <inheritdoc/>
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _ = NativeMethods.SetWindowText((nint)_window, title);
    }

    /// <inheritdoc/>
    public void Raise()
    {
        // A minimised window is restored first, because a minimised window cannot take the front.
        if (NativeMethods.IsIconic((nint)_window) != 0)
        {
            _ = NativeMethods.ShowWindow((nint)_window, RestoreCommand);
        }

        _ = NativeMethods.SetForegroundWindow((nint)_window);
    }

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        if (_windowed is not { } placement)
        {
            if (on)
            {
                _windowed = Win32FullScreen.Enter((nint)_window);
            }

            return;
        }

        if (on)
        {
            return;
        }

        Win32FullScreen.Leave((nint)_window, placement);
        _windowed = null;
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on) => _ = NativeMethods.ShowWindow((nint)_window, on ? MaximizeCommand : RestoreCommand);

    /// <inheritdoc/>
    public void SetSize(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        // The resize arrives as a size message, which resizes the drawing area the way a drag of the edge does.
        Win32WindowSize.SetClient((nint)_window, (int)Math.Round(width * Scale), (int)Math.Round(height * Scale));
    }

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor)
    {
        _cursor = NativeMethods.LoadCursor(0, Win32Cursors.For(cursor));
        _ = NativeMethods.SetCursor((nint)_cursor);
    }

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _ = Win32Clipboard.SetText((nint)_window, text);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => Win32Clipboard.GetText((nint)_window);

    /// <inheritdoc/>
    public bool SetClipboardFiles(string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return paths.Length > 0 && Win32Clipboard.SetData((nint)_window, [new(Win32DropFiles.Format, Win32DropFiles.Build(paths))]);
    }

    /// <inheritdoc/>
    public string[]? GetClipboardFiles()
    {
        if (Win32Clipboard.GetData((nint)_window, Win32DropFiles.Format) is not { } data)
        {
            return null;
        }

        var paths = Win32DropFiles.Read(data);
        return paths.Length == 0 ? null : paths;
    }

    /// <inheritdoc/>
    public bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        var png = ClipboardPictures.ToPng(image, cancellationToken);
        return Win32Clipboard.SetData(
            (nint)_window,
            [new(Win32Clipboard.Registered(PngFormat), png), new(Win32Dib.Format, Win32Dib.FromImage(image))]);
    }

    /// <inheritdoc/>
    public ClipboardImage? GetClipboardImage(CancellationToken cancellationToken)
    {
        if (Win32Clipboard.GetData((nint)_window, Win32Clipboard.Registered(PngFormat)) is { } png)
        {
            return ClipboardPictures.FromEncoded(png, cancellationToken);
        }

        return Win32Clipboard.GetData((nint)_window, Win32Dib.Format) is { } dib && Win32Dib.ToBmp(dib) is { } file
            ? ClipboardPictures.FromEncoded(file, cancellationToken)
            : null;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool StartFileDrag(string[] paths) => Win32FileDrag.Start(paths);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTextInputArea(in TextInputArea area) => Win32InputMethod.SetArea((nint)_window, in area);

    /// <inheritdoc/>
    public void StartTextInput(in TextInputState state)
    {
        _inputMethod.Surround(state);
        SetTextInputArea(state.Caret);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => _inputMethod.Surround(default);

    /// <inheritdoc/>
    public void RequestFrame()
    {
        if (Volatile.Read(ref _disposed) == 0)
        {
            // Windows answers with one paint message however many requests arrive before it, which is the frame.
            _ = NativeMethods.InvalidateRect((nint)_window, 0, 0);
        }
    }

    /// <inheritdoc/>
    public void Wake()
    {
        if (Volatile.Read(ref _disposed) == 0)
        {
            // An empty message is enough to end the wait in PumpEvents.
            _ = NativeMethods.PostMessage((nint)_window, 0, 0, 0);
        }
    }

    /// <inheritdoc/>
    public void Show() => _ = NativeMethods.ShowWindow((nint)_window, ShowCommand);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Dispose();

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds)
    {
        // A failure of a message that was sent to the window outside the pump is thrown on the pump's thread, where the app can see it.
        ThrowKeptFailure();
        ReplaceLostBackend();

        // A close that arrived before anything could follow the window is reported now.
        if (_closeKept && _closeRequested.HasObservers)
        {
            _closeKept = false;
            _closeRequested.OnNext(default);
            return;
        }

        // A negative time waits without limit, which is what the same bits mean to Windows.
        if (timeoutMilliseconds != 0)
        {
            _ = NativeMethods.WaitForMessage(0, 0, (uint)timeoutMilliseconds, AllInput, InputAvailable);
        }

        Span<byte> message = stackalloc byte[MessageSize];
        while (NativeMethods.PeekMessage(message, 0, 0, 0, RemoveMessage) != 0)
        {
            _ = NativeMethods.TranslateMessage(message);
            _ = NativeMethods.DispatchMessage(message);

            // The rest of the queue stays for the next pump, so the app is not run again before it has seen the failure.
            ThrowKeptFailure();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Release(_backend);
        Accessibility.Dispose();
        _system?.Dispose();
        EndSignals();
        _drops.Dispose();
        _droppedFiles.Dispose();
        _inputMethod.Dispose();
        _ = NativeMethods.SetWindowLongPtr((nint)_window, UserDataSlot, 0);
        Win32WindowEnd.End((nint)_window);
        _self.Free();
    }

    /// <summary>Copies a finished frame to the window. A frame that does not hold its rows, or whose rows are not whole pixels apart, is not shown.</summary>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes from the start of one line to the start of the next.</param>
    public void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        if (Volatile.Read(ref _disposed) != 0 || size.IsEmpty || !Win32Cursors.HoldsFrame(pixels.Length, size, stride))
        {
            return;
        }

        // The rows are stride bytes apart, so the bitmap is as wide as a row and only the first size.Width pixels of each row are copied.
        Span<byte> info = stackalloc byte[BitmapHeaderSize];
        Win32Cursors.WriteBitmapHeader(info, size, stride);
        var deviceContext = NativeMethods.GetDeviceContext((nint)_window);
        _ = NativeMethods.SetDIBitsToDevice(deviceContext, 0, 0, (uint)size.Width, (uint)size.Height, 0, 0, 0, (uint)size.Height, pixels, info, 0);

        _ = NativeMethods.ReleaseDeviceContext((nint)_window, deviceContext);
    }

    /// <summary>
    /// Handles a message for this window without letting an exception out. The app's code runs below Windows' native frames, which an
    /// exception cannot cross, so a failure is kept for <see cref="PumpEvents"/> to throw and Windows' own handling answers the message.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The result.</returns>
    /// <remarks>Internal: only the native window procedure calls it, and exposing it would let callers feed forged native messages.</remarks>
    internal nint Dispatch(nint window, uint message, nuint primary, nint secondary)
    {
        try
        {
            return Handle(window, message, primary, secondary);
        }
        catch (Exception ex)
        {
            // Only the first failure is kept: the ones after it are most likely its consequences.
            _ = Interlocked.CompareExchange(ref _failure, ExceptionDispatchInfo.Capture(ex), null);
            return NativeMethods.DefWindowProc(window, message, primary, secondary);
        }
    }

    /// <summary>Throws the failure the window procedure kept, once, with its original stack trace.</summary>
    /// <remarks>Internal: it is the other half of <c>Dispatch</c>, which is internal, and <see cref="PumpEvents"/> calls it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ThrowKeptFailure() => Interlocked.Exchange(ref _failure, null)?.Throw();

    /// <summary>Handles a message for this window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The result.</returns>
    private nint Handle(nint window, uint message, nuint primary, nint secondary)
    {
        // Windows' own procedure still answers an activation message, because the message reader makes no event of it.
        FollowActivation(message, primary);
        FollowSize(message);
        if (message == EraseBackground)
        {
            return 1;
        }

        if (TryAnswer(window, message, primary, ref secondary, out var answer))
        {
            return answer;
        }

        if (message == SetCursorMessage && (secondary & Win32Cursors.HitTestMask) == Win32Cursors.ClientHit)
        {
            _ = NativeMethods.SetCursor((nint)_cursor);
            return 1;
        }

        if (message == DropFiles)
        {
            TakeDrop((nint)primary);
            return 0;
        }

        if (message == DpiChanged)
        {
            ApplyDpi(window, primary, secondary);
            return 0;
        }

        var held = Win32Cursors.Modifiers();
        return TryTakePointer(window, message, primary, secondary, held) || TryTakeKey(message, primary, held) || TryTakeWindowChange(window, message, primary, secondary)
            ? 0
            : NativeMethods.DefWindowProc(window, message, primary, secondary);
    }

    /// <summary>Reports a pointer button, a move or the wheel.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns><see langword="true"/> when the message is one of the pointer's.</returns>
    private bool TryTakePointer(nint window, uint message, nuint primary, nint secondary, KeyModifiers held)
    {
        switch (message)
        {
            case Win32MessageReader.MouseMove:
            {
                FollowLeaving(window);
                _pointerMoved.OnNext(Win32MessageReader.ReadMove(primary, secondary, held));
                return true;
            }

            case Win32MessageReader.MouseLeave:
            {
                _trackingLeave = false;
                _pointerLeft.OnNext(default);
                return true;
            }

            case Win32MessageReader.MouseWheel or Win32MessageReader.MouseHorizontalWheel:
            {
                _scrolled.OnNext(Win32MessageReader.ReadWheel(message, primary, held));
                return true;
            }

            default:
            {
                return TryTakeButton(message, secondary, held);
            }
        }
    }

    /// <summary>Reports a pointer button going down or coming up.</summary>
    /// <param name="message">The message.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns><see langword="true"/> when the message is a button's.</returns>
    private bool TryTakeButton(uint message, nint secondary, KeyModifiers held)
    {
        var pressed = Win32MessageReader.Pressed(message);
        if (pressed != PointerButtons.None)
        {
            _pointerDown.OnNext(Win32MessageReader.ReadPointer(secondary, pressed, held));
            return true;
        }

        var released = Win32MessageReader.Released(message);
        if (released == PointerButtons.None)
        {
            return false;
        }

        _pointerUp.OnNext(Win32MessageReader.ReadPointer(secondary, released, held));
        return true;
    }

    /// <summary>Reports a key or the character it types.</summary>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns><see langword="true"/> when the app takes the message.</returns>
    private bool TryTakeKey(uint message, nuint primary, KeyModifiers held)
    {
        switch (message)
        {
            case Win32MessageReader.KeyDown or Win32MessageReader.SysKeyDown:
            {
                _keyDown.OnNext(new(Win32Input.ToKey((uint)primary), held));
                return true;
            }

            case Win32MessageReader.KeyUp or Win32MessageReader.SysKeyUp:
            {
                _keyUp.OnNext(new(Win32Input.ToKey((uint)primary), held));
                return true;
            }

            case Win32MessageReader.Character when Win32MessageReader.TryReadText(primary, held, out var typed):
            {
                _textInput.OnNext(typed);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Reports a new size, a request to close, or the window needing to be drawn.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns><see langword="true"/> when the app takes the message.</returns>
    private bool TryTakeWindowChange(nint window, uint message, nuint primary, nint secondary)
    {
        switch (message)
        {
            case Win32MessageReader.Close:
            {
                // Windows can send a close while the window is still opening, and a lost one leaves the window open for good. The app
                // answers the request, so the window is not destroyed here.
                _closeKept |= !_closeRequested.HasObservers;
                _closeRequested.OnNext(default);
                return true;
            }

            case Win32MessageReader.Size when Win32MessageReader.HasSize(primary):
            {
                TakeSize(Win32MessageReader.ReadSize(secondary));
                return true;
            }

            case Win32MessageReader.Paint:
            {
                // Windows repeats the paint message until the paint is done. Its own procedure does that; marking the area valid
                // alone can leave the message coming back for ever, so that pumping events never ends.
                _ = NativeMethods.DefWindowProc(window, Win32MessageReader.Paint, 0, 0);
                _exposed.OnNext(default);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Takes a new size, and reports it.</summary>
    /// <param name="size">The size. Any program may send a size message, so a size no window can have is ignored.</param>
    private void TakeSize(SurfaceSize size)
    {
        if (!Win32WindowSizes.CanDraw(size.Width, size.Height))
        {
            return;
        }

        // Windows sends the first size while the window is being created, before there is a backend to resize.
        _size = size;
        Resize(_backend, size);
        _resized.OnNext(size);

        // Maximising and filling the screen both arrive as a new size. The window may have been closed as it was told of this one.
        if (Volatile.Read(ref _disposed) == 0)
        {
            ReportStates();
        }
    }

    /// <summary>Asks Windows to say when the pointer leaves the window, which it does once for each time it is asked.</summary>
    /// <param name="window">The window.</param>
    private void FollowLeaving(nint window)
    {
        if (_trackingLeave)
        {
            return;
        }

        var request = new TrackMouseRequest(window);
        _trackingLeave = NativeMethods.TrackMouseEvent(ref request) != 0;
    }

    /// <summary>Replaces a backend whose graphics device was lost, and asks the app to draw with the new one.</summary>
    private void ReplaceLostBackend()
    {
        if (_backend is not { IsAlive: false } lost || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var restart = new Win32BackendRestart(_window, Win32GpuBackends.PreferenceFor(lost.Kind, _preference), this);
        _backend = _recovery.Replace(
            lost,
            restart,
            static made => Win32GpuBackends.Start(made.Preference, (nint)made.Window),
            static made => new CpuRenderBackend(made.Owner.Present));
        _backend.Resize(_size);
        _exposed.OnNext(default);
    }

    /// <summary>Reports the files of a drop.</summary>
    /// <param name="drop">The handle from the drop message.</param>
    private void TakeDrop(nint drop)
    {
        // Any program may send a drop message with a number that is no handle.
        if (!Win32Drops.IsDrop(drop))
        {
            return;
        }

        var position = Win32Drops.ReadPosition(drop);
        var paths = Win32Drops.Read(drop);
        _drops.OnNext(paths);
        _droppedFiles.OnNext(new(paths, position));
    }

    /// <summary>Lets the input method and the accessibility bridge answer the messages that are theirs.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter, which the input method may change before the window's own procedure sees it.</param>
    /// <param name="result">Receives the answer.</param>
    /// <returns><see langword="true"/> when the message was answered.</returns>
    private bool TryAnswer(nint window, uint message, nuint primary, ref nint secondary, out nint result)
    {
        result = 0;
        if (_inputMethod.TryHandle(window, message, secondary, out secondary))
        {
            return true;
        }

        // The request carries a pointer, which only this thread's input method can give a good one.
        if (message == Win32InputMethod.Request && NativeMethods.InSendMessage() == 0 && _inputMethod.TryAnswer(primary, secondary, out result))
        {
            return true;
        }

        return (message == GetObjectMessage && Accessibility is IWin32AccessibilityBridge bridge && bridge.TryAnswerGetObject(window, primary, secondary, out result))
            || TryFollowSystem(message, primary, out result);
    }

    /// <summary>Follows a change of activation, and ignores any other message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <remarks>Source: WM_ACTIVATE. The low word of wParam is WA_INACTIVE (0), WA_ACTIVE (1) or WA_CLICKACTIVE (2).</remarks>
    private void FollowActivation(uint message, nuint primary)
    {
        if (message != ActivateMessage)
        {
            return;
        }

        _active = (primary & LowWordMask) != 0;
        ReportStates();
    }

    /// <summary>Follows the window being minimized or restored, which sends a size no window can draw at.</summary>
    /// <param name="message">The message.</param>
    private void FollowSize(uint message)
    {
        if (message != SizeMessage)
        {
            return;
        }

        ReportStates();
    }

    /// <summary>Takes the system's news from a message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="reply">Receives the answer of a message that is answered here.</param>
    /// <returns><see langword="true"/> when the message is answered; other messages go on to their usual handling.</returns>
    private bool TryFollowSystem(uint message, nuint primary, out nint reply)
    {
        reply = 1;
        switch (Win32SystemMessages.Read(message, primary))
        {
            case Win32SystemMessage.Preferences:
            {
                _system?.Update(Win32Preferences.Read(_system.Preferences));
                return false;
            }

            case Win32SystemMessage.Displays:
            {
                _displaysChanged.OnNext(default);
                return false;
            }

            case Win32SystemMessage.Suspending:
            {
                _ = _system?.Suspend(null);
                return true;
            }

            case Win32SystemMessage.Resumed:
            {
                _system?.Resume();
                return true;
            }

            case Win32SystemMessage.SessionEnding:
            {
                // Answering zero asks Windows not to end the session.
                reply = _system?.EndSession(null) is { Cancel: true } ? 0 : 1;
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Reports the window's states when they differ from the ones last reported.</summary>
    private void ReportStates()
    {
        var states = WindowStateFlags.Of(IsMaximized, IsFullScreen, _active, NativeMethods.IsIconic((nint)_window) != 0);
        if (states == _states)
        {
            return;
        }

        _states = states;
        _stateChanged.OnNext(states);
    }

    /// <summary>Follows a change of display scale: the window moved to a display with another scale, or the user changed the setting.</summary>
    /// <param name="window">The window.</param>
    /// <param name="primary">The new dots per inch, in the low word.</param>
    /// <param name="secondary">A pointer to the rectangle Windows suggests for the window at the new scale.</param>
    private void ApplyDpi(nint window, nuint primary, nint secondary)
    {
        _scale = DisplayScale.FromDpi(primary & DpiMask);

        // Any program may send this message, so the address is read in a way that fails instead of faulting when nothing is there.
        Span<int> suggested = stackalloc int[RectangleValues];
        if (NativeMethods.ReadProcessMemory(NativeMethods.CurrentProcess, secondary, MemoryMarshal.AsBytes(suggested), RectangleValues * sizeof(int), out _) != 0)
        {
            // Taking the suggested rectangle keeps the window the same physical size, and its size message resizes the backend.
            var (left, top) = (suggested[0], suggested[1]);
            _ = NativeMethods.SetWindowPos(window, 0, left, top, suggested[RightIndex] - left, suggested[BottomIndex] - top, KeepOrderAndFocus);
        }

        // The controls are laid out for the scale, so they are laid out again even when the size in pixels stayed the same.
        _resized.OnNext(_size);
    }

    /// <summary>Reads the client area size.</summary>
    /// <returns>The size.</returns>
    private SurfaceSize ReadClientSize()
    {
        Span<int> rect = stackalloc int[4];
        _ = NativeMethods.GetClientRect((nint)_window, rect);
        return new(rect[2] - rect[0], rect[3] - rect[1]);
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
