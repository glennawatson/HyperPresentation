// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// A native Cocoa window that draws the app's canvas through a render backend and reports its input as observables. It pulls
/// events from the application's queue itself, so it needs no window delegate. Apart from <see cref="Wake"/> and
/// <see cref="RequestFrame"/>, every member runs on the thread that made the window.
/// </summary>
/// <remarks>
/// Every AppKit call is a typed Objective-C message on a raw handle, so reading an event makes no managed object and a key press or a
/// pointer move allocates nothing. The native window is an instance of <c>HyperPresentationHostedWindow</c>, a class derived from
/// <c>NSWindow</c> at run time whose owner field points back at this object, so an event for another of the app's windows reaches the
/// window that made it.
/// </remarks>
[DebuggerDisplay("CocoaWindow: {ClientSize}")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaWindow : IPlatformWindow, INativeMenuBar, ICocoaClosable
{
    /// <summary>The NSWindowOcclusionStateVisible flag.</summary>
    private const nuint OcclusionVisible = 1 << 1;

    /// <summary>The <c>NSApplicationActivationPolicyRegular</c> policy of an app with a Dock icon and a menu bar.</summary>
    private const nint RegularActivation = 0;

    /// <summary>The <c>NSEventMaskAny</c> mask that takes every event.</summary>
    private const ulong AnyEvent = ulong.MaxValue;

    /// <summary>The milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The button number of the middle button.</summary>
    private const nint MiddleButtonNumber = 2;

    /// <summary>The points of a trackpad scroll that count as one notch of a wheel.</summary>
    private const double PointsPerNotch = 40;

    /// <summary>The most UTF-16 code units of a key press's characters that are read; a key types one or two.</summary>
    private const int KeyCharacters = 16;

    /// <summary>The pasteboard type of plain text.</summary>
    private const string PlainTextType = "public.utf8-plain-text";

    /// <summary>The bits per colour channel of a frame.</summary>
    private const nuint BitsPerChannel = 8;

    /// <summary>The bits per pixel of a frame.</summary>
    private const nuint BitsPerPixel = 32;

    /// <summary>The Core Foundation objects a CPU frame makes: the data, the data provider and the image.</summary>
    private const int FrameObjects = 3;

    /// <summary>The Core Graphics <c>kCGImageAlphaPremultipliedFirst</c> layout: premultiplied alpha in the first channel.</summary>
    private const uint AlphaPremultipliedFirst = 2;

    /// <summary>The Core Graphics <c>kCGBitmapByteOrder32Little</c> layout: a 32 bit pixel stored little endian.</summary>
    private const uint ByteOrder32Little = 1 << 13;

    /// <summary>The Core Graphics bitmap layout of premultiplied BGRA: alpha first in a little endian 32 bit pixel.</summary>
    private const uint PremultipliedBgra = AlphaPremultipliedFirst | ByteOrder32Little;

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

    /// <summary>Takes and gives back holds.</summary>
    private readonly ObjectiveCRuntimeHolds _holds = new();

    /// <summary>The application object, which AppKit keeps for the life of the process.</summary>
    private readonly ObjectiveCObject _application;

    /// <summary>The application's delegate this window is registered with, or <see langword="null"/> when the app has a delegate of its own.</summary>
    private readonly CocoaApplicationDelegate? _delegate;

    /// <summary>The window class whose instances point at their <see cref="CocoaWindow"/>.</summary>
    private readonly ObjectiveCOwnedClass _hostedClass;

    /// <summary>The window, which this owns.</summary>
    private readonly ObjectiveCReference _window;

    /// <summary>The window's content view, which the window keeps.</summary>
    private readonly ObjectiveCObject _view;

    /// <summary>The tracking area that reports the pointer leaving the view.</summary>
    private readonly ObjectiveCReference _trackingArea;

    /// <summary>The event <see cref="Wake"/> posts. AppKit only makes events on the window thread, and posting one is safe from any thread.</summary>
    private readonly ObjectiveCReference _wakeEvent;

    /// <summary>The date long past, which makes a wait for events return at once.</summary>
    private readonly ObjectiveCReference _distantPast;

    /// <summary>The date far off, which makes a wait for events last until one comes.</summary>
    private readonly ObjectiveCReference _distantFuture;

    /// <summary>The run loop mode events are read in, which Foundation keeps.</summary>
    private readonly ObjectiveCObject _defaultMode;

    /// <summary>The colour space of the CPU frames, which this owns.</summary>
    private readonly ObjectiveCReference? _colors;

    /// <summary>Gives back the Core Foundation objects a CPU frame makes.</summary>
    private readonly CoreFoundationReleaser _releaser = new();

    /// <summary>The input method's state.</summary>
    private readonly CocoaTextComposer _composer;

    /// <summary>The window's input method client.</summary>
    private readonly CocoaTextClient _textClient;

    /// <summary>Drags files out of the window.</summary>
    private readonly CocoaFileDrag _fileDrag;

    /// <summary>The mouse press or drag being handled, which a drag of files starts from, or none.</summary>
    private ObjectiveCObject _mouseEvent;

    /// <summary>The layer frames are shown in.</summary>
    private ObjectiveCReference? _layer;

    /// <summary>The size of the drawing area in device pixels.</summary>
    private SurfaceSize _size;

    /// <summary>The height of the drawing area in points, which turns Cocoa's bottom up y into a top down y.</summary>
    private double _heightInPoints;

    /// <summary>The pointer buttons held.</summary>
    private PointerButtons _held;

    /// <summary>One when a frame was asked for and not yet reported.</summary>
    private int _frameWanted;

    /// <summary>Whether the window has been shown, after which becoming hidden means the user closed it.</summary>
    private bool _shown;

    /// <summary>1 once the close was reported; changed with <see cref="Interlocked.Exchange(ref int, int)"/>.</summary>
    private int _closeReported;

    /// <summary>The menu bar macOS draws at the top of the screen, made when the app hands over its menus.</summary>
    private CocoaMenuBar? _menuBar;

    /// <summary>Whether the window was asked to fill the screen.</summary>
    private bool _fullScreen;

    /// <summary>The states the window was last reported to be in.</summary>
    private WindowStates _states;

    /// <summary>Hears the system, made when first asked for.</summary>
    private CocoaSystemMonitor? _systemMonitor;

    /// <summary>One once the window is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="CocoaWindow"/> class on the main thread.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to VoiceOver.</param>
    /// <exception cref="InvalidOperationException">AppKit made no window, view or event.</exception>
    public CocoaWindow(RenderBackendPreference preference, IAccessibilityBridge accessibility)
    {
        ArgumentNullException.ThrowIfNull(accessibility);
        Accessibility = accessibility;
        CocoaFrameworks.Load();
        using var pool = AutoreleasePoolScope.Push();
        _application = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSApplication"u8).AsObject, CocoaSelectors.SharedApplication);
        ObjectiveCMessages.SendVoid(_application, CocoaSelectors.SetActivationPolicy, RegularActivation);

        // The delegate is in place before the launch finishes, which is when AppKit hands it the files the app was started to open.
        _delegate = CocoaApplicationDelegate.Install(_application);
        ObjectiveCMessages.SendVoid(_application, CocoaSelectors.FinishLaunching);
        CocoaDockIcon.Show(_application, AppIconResources.Read(Assembly.GetEntryAssembly(), AppIconResources.IconFile));
        _hostedClass = ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSWindow"u8), HostedWindowClassName, []);
        _window = Made(CocoaWindowParts.MakeWindow(_hostedClass.Class), "window");
        var window = _window.Object;
        ObjectiveCMessages.SendVoid(window, CocoaSelectors.SetAcceptsMouseMovedEvents, true);

        // Closing hides the window instead of freeing it, so the platform layer can see the close and release the window itself.
        ObjectiveCMessages.SendVoid(window, CocoaSelectors.SetReleasedWhenClosed, false);
        ObjectiveCMessages.SendVoid(window, CocoaSelectors.Center);
        _view = ObjectiveCMessages.Send(window, CocoaSelectors.ContentView);
        if (_view.IsNone)
        {
            throw new InvalidOperationException("AppKit gave the window no content view.");
        }

        _trackingArea = Made(CocoaWindowParts.MakeTrackingArea(_view), "tracking area");
        ObjectiveCMessages.SendVoid(_view, CocoaSelectors.AddTrackingArea, _trackingArea.Object);
        _wakeEvent = Kept(CocoaWindowParts.MakeWakeEvent(), "wake event");
        var date = CocoaFrameworks.Class("NSDate"u8).AsObject;
        _distantPast = Kept(ObjectiveCMessages.Send(date, CocoaSelectors.DistantPast), "date");
        _distantFuture = Kept(ObjectiveCMessages.Send(date, CocoaSelectors.DistantFuture), "date");
        _defaultMode = CocoaFrameworks.FoundationConstant("NSDefaultRunLoopMode");
        _colors = ObjectiveCReference.Adopt(_releaser, NativeMethods.ColorSpaceCreateWithName(CocoaFrameworks.CoreGraphicsConstant("kCGColorSpaceSRGB").ToPointer()));
        _composer = new(_textInput, _surroundingSelected);
        _textClient = new(_holds, _composer);
        _fileDrag = new(_holds);
        Backend = RenderBackendSelector.Choose(preference, this, static window => window.StartMetal(), static window => window.StartCpu()).Backend;
        ReadSize();
        Backend.Resize(_size);
        (accessibility as MacAccessibilityBridge)?.AttachView(_view);
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize => _size;

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin
    {
        get
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return default;
            }

            // Cocoa measures the screen in points from its bottom left corner, and the app measures in pixels from the top left.
            var window = _window.Object;
            var content = CocoaMessages.SendRect(window, CocoaSelectors.ContentRectForFrameRect, CocoaMessages.SendRect(window, CocoaSelectors.Frame));
            var screenHeight = ScreenFrame.PrimaryHeight(content.Y + content.Height);
            var scale = Scale;
            return new((int)Math.Round(content.X * scale), (int)Math.Round((screenHeight - content.Y - content.Height) * scale));
        }
    }

    /// <inheritdoc/>
    public long NativeHandle => Volatile.Read(ref _disposed) == 0 ? ObjectiveCMessages.SendInteger(_window.Object, CocoaSelectors.WindowNumber) : 0;

    /// <inheritdoc/>
    public double Scale { get; private set; } = 1;

    /// <inheritdoc/>
    public bool IsMaximized => ObjectiveCMessages.SendBoolean(_window.Object, CocoaSelectors.IsZoomed);

    /// <inheritdoc/>
    public bool IsFullScreen => _fullScreen;

    /// <inheritdoc/>
    public bool IsActive => ObjectiveCMessages.SendBoolean(_window.Object, CocoaSelectors.IsKeyWindow);

    /// <inheritdoc/>
    public PlatformTraits Traits { get; } = new(InputConventions.MacOS, RenderBackendKind.Metal);

    /// <inheritdoc/>
    public IRenderBackend Backend { get; private set; }

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility { get; }

    /// <inheritdoc/>
    public ISystemMonitor SystemMonitor => _systemMonitor ??=
        new CocoaSystemMonitor(_application, () => _displaysChanged.OnNext(default)).Watch(_holds);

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
    public IObservable<TextComposition> Compositions => _composer.Compositions;

    /// <summary>Gets the native window, which this object owns.</summary>
    public ObjectiveCObject Window => _window.Object;

    /// <summary>Gets the window's content view.</summary>
    public ObjectiveCObject View => _view;

    /// <summary>Gets the layer frames are shown in, or none before the backend made one.</summary>
    public ObjectiveCObject Layer => ObjectiveCReference.ObjectOf(_layer);

    /// <summary>Gets the menu bar, or <see langword="null"/> before the app handed over its menus.</summary>
    public CocoaMenuBar? MenuBar => _menuBar;

    /// <summary>Gets the name of the window class.</summary>
    private static ReadOnlySpan<byte> HostedWindowClassName => "HyperPresentationHostedWindow"u8;

    /// <summary>Finds the window object a native window belongs to.</summary>
    /// <param name="window">The <c>NSWindow</c>, or none.</param>
    /// <returns>The window, or <see langword="null"/> for none or a native window another library made.</returns>
    public static CocoaWindow? Of(ObjectiveCObject window) =>
        window.IsNone ? null : ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSWindow"u8), HostedWindowClassName, []).OwnerOf(window, CocoaSelectors.IsKindOfClass) as CocoaWindow;

    /// <summary>Tells whether a finished CPU frame can be shown.</summary>
    /// <param name="disposed">Not 0 once the window is disposed.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="layer">The window's layer, or none before it has one.</param>
    /// <returns><see langword="true"/> when the window is open, the frame has pixels and there is a layer to show it in.</returns>
    public static bool CanPresent(int disposed, SurfaceSize size, ObjectiveCObject layer) => disposed == 0 && !size.IsEmpty && !layer.IsNone;

    /// <summary>Gets the button a Cocoa pointer event is about. Only the left, right and middle buttons are used; others, such as back, are not.</summary>
    /// <typeparam name="TEvent">The type of the event the button number is read from.</typeparam>
    /// <param name="type">The event type.</param>
    /// <param name="cocoaEvent">The event.</param>
    /// <param name="buttonNumber">Reads the event's button number, asked only for a button past the right one, as only those events have one to give.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for an event that is not a button going down or coming up.</returns>
    public static PointerButtons ButtonOf<TEvent>(CocoaEventType type, TEvent cocoaEvent, Func<TEvent, nint> buttonNumber)
    {
        ArgumentNullException.ThrowIfNull(buttonNumber);
        return type switch
        {
            CocoaEventType.LeftMouseDown or CocoaEventType.LeftMouseUp => PointerButtons.Left,
            CocoaEventType.RightMouseDown or CocoaEventType.RightMouseUp => PointerButtons.Right,
            CocoaEventType.OtherMouseDown or CocoaEventType.OtherMouseUp => buttonNumber(cocoaEvent) == MiddleButtonNumber ? PointerButtons.Middle : PointerButtons.None,
            _ => PointerButtons.None,
        };
    }

    /// <summary>Tells whether an event is the pointer moving, with or without a button held.</summary>
    /// <param name="type">The event type.</param>
    /// <returns><see langword="true"/> for a move.</returns>
    public static bool IsMove(CocoaEventType type) =>
        type is CocoaEventType.MouseMoved or CocoaEventType.LeftMouseDragged or CocoaEventType.RightMouseDragged or CocoaEventType.OtherMouseDragged;

    /// <summary>Tells whether an event is a pointer button going down.</summary>
    /// <param name="type">The event type.</param>
    /// <returns><see langword="true"/> for a press.</returns>
    public static bool IsPress(CocoaEventType type) =>
        type is CocoaEventType.LeftMouseDown or CocoaEventType.RightMouseDown or CocoaEventType.OtherMouseDown;

    /// <summary>Gets the selector of the <c>NSCursor</c> class method that returns the system cursor of a pointer shape.</summary>
    /// <param name="cursor">The shape.</param>
    /// <returns>The selector.</returns>
    public static ObjectiveCSelector CursorSelectorOf(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Hand => CocoaSelectors.PointingHandCursor,
        PointerCursor.Cross => CocoaSelectors.CrosshairCursor,
        PointerCursor.Text => CocoaSelectors.IBeamCursor,
        PointerCursor.Move => CocoaSelectors.OpenHandCursor,
        PointerCursor.ResizeAcross => CocoaSelectors.ResizeLeftRightCursor,
        PointerCursor.ResizeDown => CocoaSelectors.ResizeUpDownCursor,
        _ => CocoaSelectors.ArrowCursor,
    };

    /// <summary>Gets the system cursor of a pointer shape, which AppKit keeps.</summary>
    /// <param name="cursor">The shape.</param>
    /// <returns>The cursor.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject CursorOf(PointerCursor cursor) =>
        ObjectiveCMessages.Send(CocoaFrameworks.Class("NSCursor"u8).AsObject, CursorSelectorOf(cursor));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]> PickPaths(FilePickerRequest request) => new DeferSignal<string[]>(() => new ImmediateReturnSignal<string[]>(CocoaFilePanel.Choose(request)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<MessageResult> ShowMessage(MessageRequest request) => new DeferSignal<MessageResult>(() => new ImmediateReturnSignal<MessageResult>(CocoaAlert.Show(request)));

    /// <inheritdoc/>
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        FoundationStrings.SendVoid(_holds, _window.Object, CocoaSelectors.SetTitle, title);
    }

    /// <inheritdoc/>
    public void Raise()
    {
        ObjectiveCMessages.SendVoid(_application, CocoaSelectors.Activate);
        ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.MakeKeyAndOrderFront, ObjectiveCObject.None);
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on)
    {
        // Zooming only toggles, so the window is zoomed when it is not in the state asked for.
        if (on != IsMaximized)
        {
            ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.Zoom, ObjectiveCObject.None);
        }
    }

    /// <inheritdoc/>
    public void SetSize(int width, int height)
    {
        // A Cocoa window is sized in points, which are already the logical units, and the resize reaches the view as a size change.
        if (width > 0 && height > 0)
        {
            ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.SetContentSize, new CoreGraphicsSize(width, height));
        }
    }

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        // The window manager only toggles, so the window is toggled when it is not in the state asked for.
        if (on == _fullScreen)
        {
            return;
        }

        _fullScreen = on;
        ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.ToggleFullScreen, ObjectiveCObject.None);
    }

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var pasteboard = CocoaWindowParts.GeneralPasteboard();
        _ = ObjectiveCMessages.SendInteger(pasteboard, CocoaSelectors.ClearContents);
        using var value = FoundationStrings.Create(_holds, text);
        using var type = FoundationStrings.Create(_holds, PlainTextType);
        _ = NativeMethods.SendBooleanResult(
            pasteboard.ToPointer(),
            CocoaSelectors.SetStringForType.ToPointer(),
            ObjectiveCReference.ObjectOf(value).ToPointer(),
            ObjectiveCReference.ObjectOf(type).ToPointer());
    }

    /// <inheritdoc/>
    public string? GetClipboardText()
    {
        using var pool = AutoreleasePoolScope.Push();
        var text = FoundationStrings.Send(_holds, CocoaWindowParts.GeneralPasteboard(), CocoaSelectors.StringForType, PlainTextType);
        return text.IsNone ? null : FoundationStrings.Read(text);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetClipboardFiles(string[] paths) => CocoaPasteboard.SetFiles(_holds, paths);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string[]? GetClipboardFiles() => CocoaPasteboard.GetFiles(_holds);

    /// <inheritdoc/>
    public bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        return CocoaPasteboard.SetPng(_holds, ClipboardPictures.ToPng(image, cancellationToken));
    }

    /// <inheritdoc/>
    public ClipboardImage? GetClipboardImage(CancellationToken cancellationToken) =>
        CocoaPasteboard.GetPicture(_holds) is { } bytes ? ClipboardPictures.FromEncoded(bytes, cancellationToken) : null;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool StartFileDrag(string[] paths) => _fileDrag.Start(_view, _mouseEvent, paths);

    /// <inheritdoc/>
    public void SetTextInputArea(in TextInputArea area)
    {
        // Cocoa measures from the bottom left in points, and the app gives pixels from the top left.
        var content = CocoaMessages.SendRect(_window.Object, CocoaSelectors.ContentRectForFrameRect, CocoaMessages.SendRect(_window.Object, CocoaSelectors.Frame));
        var height = area.Height / Scale;
        _composer.ScreenArea = new(content.X + (area.X / Scale), content.Y + _heightInPoints - (area.Y / Scale) - height, area.Width / Scale, height);
        _textClient.Moved();
    }

    /// <inheritdoc/>
    public void StartTextInput(in TextInputState state)
    {
        _composer.Control = state;
        SetTextInputArea(state.Caret);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => _composer.Control = default;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetCursor(PointerCursor cursor) => ObjectiveCMessages.SendVoid(CursorOf(cursor), CocoaSelectors.Set);

    /// <inheritdoc/>
    public void RequestFrame()
    {
        Volatile.Write(ref _frameWanted, 1);
        Wake();
    }

    /// <inheritdoc/>
    public void Wake()
    {
        // An application defined event ends the wait in PumpEvents. The same event is posted each time, so waking allocates nothing.
        if (Volatile.Read(ref _disposed) == 0)
        {
            NativeMethods.SendVoidObjectBoolean(_application.ToPointer(), CocoaSelectors.PostEvent.ToPointer(), _wakeEvent.Object.ToPointer(), 1);
        }
    }

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        // Each event comes autoreleased, so the pool that holds this pump's events pops when the pump ends.
        using var pool = AutoreleasePoolScope.Push();
        ReplaceLostBackend();
        var wait = Volatile.Read(ref _frameWanted) != 0 ? 0 : timeoutMilliseconds;
        var next = NextEvent(wait);
        while (!next.IsNone)
        {
            Dispatch(next);
            next = NextEvent(0);
        }

        // A menu action that threw while AppKit tracked the menu is thrown here, now that AppKit's frames are off the stack.
        _menuBar?.ThrowKeptFailure();
        _composer.ThrowKeptFailure();
        ReportWindowChanges();
        _systemMonitor?.Follow();
        (Accessibility as MacAccessibilityBridge)?.FollowVoiceOver();

        // The menu bar belongs to the app, so the window the user works in puts its own menus back on it.
        if (IsActive)
        {
            _menuBar?.Restore(_application);
        }

        if (Interlocked.Exchange(ref _frameWanted, 0) != 0)
        {
            _exposed.OnNext(default);
        }
    }

    /// <inheritdoc/>
    public void Show()
    {
        // The window points back at this object from when it can first receive events, so another window's pump can hand them over.
        _hostedClass.Owner.Attach(_window.Object, this);
        _delegate?.AddWindow(this);
        ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.MakeKeyAndOrderFront, ObjectiveCObject.None);
        ObjectiveCMessages.SendVoid(_application, CocoaSelectors.Activate);
        _shown = true;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Dispose();

    /// <inheritdoc/>
    public void SetMenus(IReadOnlyList<string> titles, Func<int, NativeMenuItem[]> build, NativeAppMenu application)
    {
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(application);
        _menuBar ??= new(RequestClose);
        _menuBar.Show(_application, titles, build, application);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // Events for the native window that arrive after this go nowhere rather than to a window that has gone.
        _hostedClass.Owner.Detach(_window.Object);
        _delegate?.RemoveWindow(this);
        Backend.Dispose();
        Accessibility.Dispose();
        _menuBar?.Dispose();
        _textClient.Dispose();
        _composer.Dispose();
        _fileDrag.Dispose();
        _systemMonitor?.Dispose();
        EndSignals();
        ObjectiveCMessages.SendVoid(_window.Object, CocoaSelectors.Close);
        _trackingArea.Dispose();
        _layer?.Dispose();
        _colors?.Dispose();
        _wakeEvent.Dispose();
        _distantPast.Dispose();
        _distantFuture.Dispose();
        _window.Dispose();
    }

    /// <summary>Shows a finished CPU frame as the contents of the window's layer.</summary>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes per line.</param>
    public void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        var layer = Layer;
        if (!CanPresent(Volatile.Read(ref _disposed), size, layer))
        {
            return;
        }

        // Each Create call returns an object this method owns, or 0 when it failed. The scope gives back what was made, newest first,
        // even when a step fails, and never gives back a 0.
        var owned = new OwnedHandles<CoreFoundationReleaser>(_releaser, stackalloc nint[FrameObjects]);
        try
        {
            // The layer may read the image after this call returns, so the image owns a copy of the frame.
            var data = owned.Add(NativeMethods.DataCreate(0, pixels, stride * size.Height));

            var provider = data == 0 ? 0 : owned.Add(NativeMethods.DataProviderCreate(data));
            var image = provider == 0 ? 0 : owned.Add(MakeImage(size, stride, provider));
            if (image != 0)
            {
                ObjectiveCMessages.SendVoid(layer, CocoaSelectors.SetContents, new ObjectiveCObject(image));
            }
        }
        finally
        {
            owned.Dispose();
        }
    }

    /// <summary>Makes a Core Graphics image over a frame's pixels, which the image keeps.</summary>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes per line.</param>
    /// <param name="provider">The data provider that holds the pixels.</param>
    /// <returns>The image, or 0 when Core Graphics refused the parameters.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private nint MakeImage(SurfaceSize size, int stride, nint provider) =>
        NativeMethods.ImageCreate(
            (nuint)size.Width,
            (nuint)size.Height,
            BitsPerChannel,
            BitsPerPixel,
            (nuint)stride,
            ObjectiveCReference.ObjectOf(_colors).ToPointer(),
            PremultipliedBgra,
            provider,
            0,
            0,
            0);

    /// <summary>Takes over the hold an initializer gave.</summary>
    /// <param name="made">The object, or none.</param>
    /// <param name="what">What was made, for the message.</param>
    /// <returns>The reference.</returns>
    /// <exception cref="InvalidOperationException">AppKit made nothing.</exception>
    private ObjectiveCReference Made(ObjectiveCObject made, string what) =>
        ObjectiveCReference.Adopt(_holds, made.ToPointer()) ?? throw new InvalidOperationException($"AppKit made no {what}.");

    /// <summary>Takes a hold on an object a class method returned autoreleased.</summary>
    /// <param name="returned">The object, or none.</param>
    /// <param name="what">What was asked for, for the message.</param>
    /// <returns>The reference.</returns>
    /// <exception cref="InvalidOperationException">AppKit gave nothing.</exception>
    private ObjectiveCReference Kept(ObjectiveCObject returned, string what) =>
        ObjectiveCReference.Keep(_holds, returned.ToPointer()) ?? throw new InvalidOperationException($"AppKit gave no {what}.");

    /// <summary>Takes the next event from the queue, waiting for one at most as long as given.</summary>
    /// <param name="timeoutMilliseconds">The longest wait, 0 for none or a negative number for no limit.</param>
    /// <returns>The autoreleased event, or none when none came in time.</returns>
    private ObjectiveCObject NextEvent(int timeoutMilliseconds)
    {
        var until = timeoutMilliseconds switch
        {
            0 => _distantPast.Object,
            < 0 => _distantFuture.Object,
            _ => new(NativeMethods.SendDoubleArgument(
                CocoaFrameworks.Class("NSDate"u8).ToPointer(),
                CocoaSelectors.DateSinceNow.ToPointer(),
                timeoutMilliseconds / MillisecondsPerSecond)),
        };
        return new(NativeMethods.SendNextEvent(_application.ToPointer(), CocoaSelectors.NextEvent.ToPointer(), AnyEvent, until.ToPointer(), _defaultMode.ToPointer(), 1));
    }

    /// <summary>Starts the Metal backend on a Metal layer in the window.</summary>
    /// <returns>The backend.</returns>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use.</exception>
    private MetalRenderBackend StartMetal()
    {
        var layer = StartLayer("CAMetalLayer"u8);

        // The renderer writes sRGB values, which the layer would otherwise show as the display's own colour space.
        ObjectiveCMessages.SendVoid(layer, CocoaSelectors.SetColorspace, ObjectiveCReference.ObjectOf(_colors));
        return new(layer);
    }

    /// <summary>Starts the CPU backend, whose frames are shown as the contents of a plain layer.</summary>
    /// <returns>The backend.</returns>
    private CpuRenderBackend StartCpu()
    {
        _ = StartLayer("CALayer"u8);
        return new(Present);
    }

    /// <summary>Makes a layer of a class and puts it in the view, which takes its own hold.</summary>
    /// <param name="className">The layer class.</param>
    /// <returns>The layer, which this window also holds.</returns>
    /// <exception cref="InvalidOperationException">Core Animation made no layer.</exception>
    private ObjectiveCObject StartLayer(ReadOnlySpan<byte> className)
    {
        _layer?.Dispose();
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(CocoaFrameworks.Class(className).AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _layer = ObjectiveCReference.Adopt(_holds, made.ToPointer()) ?? throw new InvalidOperationException("Core Animation made no layer.");

        // A layer-hosting view takes its layer first and is asked to use layers after, as Apple documents; the other order makes a layer-backed view.
        ObjectiveCMessages.SendVoid(_view, CocoaSelectors.SetLayer, _layer.Object);
        ObjectiveCMessages.SendVoid(_view, CocoaSelectors.SetWantsLayer, true);
        return _layer.Object;
    }

    /// <summary>Replaces a backend whose graphics device was lost, and asks the app to draw with the new one.</summary>
    private void ReplaceLostBackend()
    {
        if (Backend.IsAlive)
        {
            return;
        }

        Backend = _recovery.Replace(Backend, this, static window => window.StartMetal(), static window => window.StartCpu());

        // The new backend has a new layer, which needs the display scale as well as the size.
        ReadSize();
        Backend.Resize(_size);
        _exposed.OnNext(default);
    }

    /// <summary>Reads the size of the drawing area and the display scale.</summary>
    private void ReadSize()
    {
        var bounds = CocoaMessages.SendRect(_view, CocoaSelectors.Bounds);
        Scale = Math.Max(1, ObjectiveCMessages.SendDouble(_window.Object, CocoaSelectors.BackingScaleFactor));
        _heightInPoints = bounds.Height;
        _size = new((int)Math.Round(bounds.Width * Scale), (int)Math.Round(bounds.Height * Scale));
        if (_layer is not null)
        {
            ObjectiveCMessages.SendVoid(_layer.Object, CocoaSelectors.SetContentsScale, Scale);
        }
    }

    /// <summary>Reports a new size and a close, which Cocoa tells a delegate about and this platform layer finds by looking.</summary>
    private void ReportWindowChanges()
    {
        // A change of display scale changes the size in pixels too, so comparing the size finds both.
        var before = _size;
        ReadSize();
        if (_size != before)
        {
            Backend.Resize(_size);
            _resized.OnNext(_size);
        }

        // Source: NSWindow isZoomed and isKeyWindow, which Cocoa also announces with the NSWindowDidBecomeKey and NSWindowDidResignKey notifications.
        var states = WindowStateFlags.Of(IsMaximized, IsFullScreen, IsActive, IsHidden());
        if (states != _states)
        {
            _states = states;
            _stateChanged.OnNext(states);
        }

        if (_shown && !ObjectiveCMessages.SendBoolean(_window.Object, CocoaSelectors.IsVisible))
        {
            RequestClose();
        }
    }

    /// <summary>Tells whether a shown window cannot be seen: it is miniaturized or wholly covered.</summary>
    /// <returns><see langword="true"/> when it cannot be seen.</returns>
    private bool IsHidden() =>
        _shown
        && (ObjectiveCMessages.SendBoolean(_window.Object, CocoaSelectors.IsMiniaturized)
            || (ObjectiveCMessages.SendUnsigned(_window.Object, CocoaSelectors.OcclusionState) & OcclusionVisible) == 0);

    /// <summary>Reports an event to the app and passes it on to Cocoa, which moves, resizes and closes the window.</summary>
    /// <param name="next">The event.</param>
    private void Dispatch(ObjectiveCObject next)
    {
        // Every window of the app reads the one application queue, so an event for another of its windows is that window's to report.
        var target = ObjectiveCMessages.Send(next, CocoaSelectors.Window);
        if (!target.IsNone && target != _window.Object && _hostedClass.OwnerOf(target, CocoaSelectors.IsKindOfClass) is CocoaWindow owner)
        {
            owner.Report(next);
            return;
        }

        Report(next);
    }

    /// <summary>Reports an event of this window and passes it on to AppKit; key events stay with the app.</summary>
    /// <param name="next">The event.</param>
    private void Report(ObjectiveCObject next)
    {
        var type = (CocoaEventType)ObjectiveCMessages.SendUnsigned(next, CocoaSelectors.Type);
        if (type is CocoaEventType.KeyDown or CocoaEventType.KeyUp)
        {
            // A key equivalent goes to the menu bar first, as NSApplication.sendEvent does, so the menus' shortcuts and the standard ones work.
            // The menu runs its item's action, so the app is not told of the key as well. Other keys stay with the app: passed on with nothing
            // to take them, Cocoa answers each with the alert sound.
            if (type == CocoaEventType.KeyDown && !_composer.HasMarkedText && TakenByMenuBar(next))
            {
                return;
            }

            ReportKey(next, type == CocoaEventType.KeyDown);
            return;
        }

        if (type != CocoaEventType.ApplicationDefined)
        {
            _mouseEvent = IsMove(type) || IsPress(type) ? next : ObjectiveCObject.None;
            ReportPointing(next, type);
            _mouseEvent = ObjectiveCObject.None;
        }

        ObjectiveCMessages.SendVoid(_application, CocoaSelectors.SendEvent, next);
    }

    /// <inheritdoc/>
    void ICocoaClosable.AskToClose()
    {
        // A request to quit asks again even when an earlier close was refused: the person wants the app to end now.
        Volatile.Write(ref _closeReported, 0);
        RequestClose();
    }

    /// <summary>Asks the app to close the window, once, as Command and Q and Quit in the application menu do; it asks about unsaved work first.</summary>
    private void RequestClose()
    {
        if (Interlocked.Exchange(ref _closeReported, 1) == 0)
        {
            _closeRequested.OnNext(default);
        }
    }

    /// <summary>Offers a key press to the menu bar, which takes it when an enabled item has its key equivalent.</summary>
    /// <param name="next">The key event.</param>
    /// <returns><see langword="true"/> when a menu item took it.</returns>
    private bool TakenByMenuBar(ObjectiveCObject next)
    {
        if (!CocoaInput.IsCommandChord(ObjectiveCMessages.SendUnsigned(next, CocoaSelectors.ModifierFlags)))
        {
            return false;
        }

        var menu = ObjectiveCMessages.Send(_application, CocoaSelectors.MainMenu);
        return !menu.IsNone && ObjectiveCMessages.SendBoolean(menu, CocoaSelectors.PerformKeyEquivalent, next);
    }

    /// <summary>Reports a key event. Command and Q asks to close the window, as it does in every Mac application.</summary>
    /// <param name="next">The event.</param>
    /// <param name="down">Whether the key went down.</param>
    private void ReportKey(ObjectiveCObject next, bool down)
    {
        var keyCode = CocoaMessages.SendShort(next, CocoaSelectors.KeyCode);
        var modifiers = CocoaInput.ToModifiers(ObjectiveCMessages.SendUnsigned(next, CocoaSelectors.ModifierFlags));
        var key = CocoaInput.ToKey(keyCode, FoundationStrings.Read(ObjectiveCMessages.Send(next, CocoaSelectors.CharactersIgnoringModifiers)));
        if (down && key == Key.Q && (modifiers & KeyModifiers.Control) != 0)
        {
            RequestClose();
            return;
        }

        // While text is marked the keys belong to the input method, so the app is not told of them.
        if (!down || !_composer.HasMarkedText)
        {
            (down ? _keyDown : _keyUp).OnNext(new(key, modifiers));
        }

        // The key may have closed the window, which then types nothing.
        if (down && (modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0 && Volatile.Read(ref _disposed) == 0)
        {
            TypeKey(next, modifiers);
        }
    }

    /// <summary>Types what a key press gives, through the input method.</summary>
    /// <param name="next">The key event.</param>
    /// <param name="modifiers">The modifiers held.</param>
    private void TypeKey(ObjectiveCObject next, KeyModifiers modifiers)
    {
        _composer.Modifiers = modifiers;
        _textClient.Activate();
        if (_textClient.Handle(next))
        {
            return;
        }

        // A key types one or two characters, read into the stack; a longer input method result that fills the buffer is read whole
        // instead, so a character split at the buffer's end is never reported.
        var text = ObjectiveCMessages.Send(next, CocoaSelectors.Characters);
        Span<char> buffer = stackalloc char[KeyCharacters];
        var characters = FoundationStrings.Read(text, buffer);
        if (characters.Length == buffer.Length)
        {
            characters = FoundationStrings.Read(text);
        }

        CocoaText.Report(characters, modifiers, _textInput);
    }

    /// <summary>Reports a pointer or scroll event, and leaves alone an event the app has no use for.</summary>
    /// <param name="next">The event.</param>
    /// <param name="type">The event type.</param>
    private void ReportPointing(ObjectiveCObject next, CocoaEventType type)
    {
        if (type == CocoaEventType.MouseExited)
        {
            // Only the window's own tracking area means the pointer left the window.
            if (ObjectiveCMessages.Send(next, CocoaSelectors.TrackingArea) == _trackingArea.Object)
            {
                _pointerLeft.OnNext(default);
            }

            return;
        }

        var held = CocoaInput.ToModifiers(ObjectiveCMessages.SendUnsigned(next, CocoaSelectors.ModifierFlags));
        if (type == CocoaEventType.ScrollWheel)
        {
            // A trackpad reports points and a wheel reports lines, and a line is one notch.
            var perNotch = ObjectiveCMessages.SendBoolean(next, CocoaSelectors.HasPreciseScrollingDeltas) ? PointsPerNotch : 1;
            _scrolled.OnNext(new(
                ObjectiveCMessages.SendDouble(next, CocoaSelectors.ScrollingDeltaX) / perNotch,
                ObjectiveCMessages.SendDouble(next, CocoaSelectors.ScrollingDeltaY) / perNotch,
                held));
            return;
        }

        if (IsMove(type))
        {
            _pointerMoved.OnNext(PointerAt(next, _held, held));
            return;
        }

        var button = ButtonOf(type, next, CocoaWindowParts.ButtonNumberOf);
        if (button == PointerButtons.None)
        {
            return;
        }

        var pressed = IsPress(type);
        _held = pressed ? _held | button : _held & ~button;
        (pressed ? _pointerDown : _pointerUp).OnNext(PointerAt(next, button, held));
    }

    /// <summary>Reads where the pointer is, in device pixels from the top left of the drawing area.</summary>
    /// <param name="next">The event.</param>
    /// <param name="buttons">The buttons to report.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>The pointer.</returns>
    private PointerInput PointerAt(ObjectiveCObject next, PointerButtons buttons, KeyModifiers held)
    {
        var location = CocoaMessages.SendPoint(next, CocoaSelectors.LocationInWindow);
        return new((int)Math.Round(location.X * Scale), (int)Math.Round((_heightInPoints - location.Y) * Scale), buttons, held);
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
