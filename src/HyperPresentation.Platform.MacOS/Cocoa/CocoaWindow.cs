// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AppKit;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// A native Cocoa window that draws the app's canvas through a render backend and reports its input as <see cref="WindowEvent"/>
/// values. It pulls events from the application's queue itself, so it needs no window delegate. Apart from <see cref="Wake"/> and
/// <see cref="RequestFrame"/>, every member runs on the thread that made the window.
/// </summary>
[DebuggerDisplay("CocoaWindow: {ClientSize}")]
[SupportedOSPlatform("macos15.0")]
public sealed unsafe class CocoaWindow : IPlatformWindow, INativeMenuBar
{
    /// <summary>The first window width in points.</summary>
    private const double InitialWidth = 1024;

    /// <summary>The first window height in points.</summary>
    private const double InitialHeight = 768;

    /// <summary>The style of a window with a title, a close button, a minimise button and a resizable frame.</summary>
    private const NSWindowStyle WindowStyle = NSWindowStyle.Titled | NSWindowStyle.Closable | NSWindowStyle.Miniaturizable | NSWindowStyle.Resizable;

    /// <summary>The milliseconds in a second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>The button number of the middle button.</summary>
    private const nint MiddleButtonNumber = 2;

    /// <summary>The key code of the Q key, which closes the window with Command.</summary>
    private const ushort QuitKey = 12;

    /// <summary>The scroll units of one point of a trackpad scroll.</summary>
    private const double UnitsPerPoint = 3;

    /// <summary>The pasteboard type of plain text.</summary>
    private const string PlainTextType = "public.utf8-plain-text";

    /// <summary>The bits per colour channel of a frame.</summary>
    private const nuint BitsPerChannel = 8;

    /// <summary>The bits per pixel of a frame.</summary>
    private const nuint BitsPerPixel = 32;

    /// <summary>The Core Graphics bitmap layout of premultiplied BGRA: alpha first in a little endian 32 bit pixel.</summary>
    private const uint PremultipliedBgra = (uint)CGBitmapFlags.PremultipliedFirst | (uint)CGBitmapFlags.ByteOrder32Little;

    /// <summary>The selector that sets a layer's contents, sent with the handle of a frame's image.</summary>
    private static readonly nint SetContents = ObjCRuntime.Selector.GetHandle("setContents:");

    /// <summary>The application object.</summary>
    private readonly NSApplication _application;

    /// <summary>The window.</summary>
    private readonly NSWindow _window;

    /// <summary>The window's content view.</summary>
    private readonly NSView _view;

    /// <summary>The tracking area that reports the pointer leaving the view.</summary>
    private readonly NSTrackingArea _trackingArea;

    /// <summary>The event <see cref="Wake"/> posts. AppKit only makes events on the window thread, and posting one is safe from any thread.</summary>
    private readonly NSEvent _wakeEvent;

    /// <summary>The date long past, which makes a wait for events return at once.</summary>
    private readonly NSDate _distantPast = NSDate.DistantPast;

    /// <summary>The date far off, which makes a wait for events last until one comes.</summary>
    private readonly NSDate _distantFuture = NSDate.DistantFuture;

    /// <summary>The colour space of the CPU frames.</summary>
    private readonly CGColorSpace _colors = CGColorSpace.CreateDeviceRGB();

    /// <summary>Carries the window's events to whoever follows the window.</summary>
    private readonly Signal<WindowEvent> _events = new();

    /// <summary>The layer frames are shown in.</summary>
    private CALayer? _layer;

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

    /// <summary>One once the window is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="CocoaWindow"/> class on the main thread.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes this window to VoiceOver.</param>
    public CocoaWindow(RenderBackendPreference preference, IAccessibilityBridge accessibility)
    {
        ArgumentNullException.ThrowIfNull(accessibility);
        Accessibility = accessibility;
        _application = NSApplication.SharedApplication;
        _application.ActivationPolicy = NSApplicationActivationPolicy.Regular;
        _application.FinishLaunching();
        _window = new CocoaHostedWindow(new CGRect(0, 0, InitialWidth, InitialHeight), WindowStyle, NSBackingStore.Buffered, false) { AcceptsMouseMovedEvents = true, Owner = this };

        // Closing hides the window instead of freeing it, so the platform layer can see the close and release the window itself.
        _window.ReleaseWhenClosed(false);
        _window.Center();
        var view = _window.ContentView;
        ArgumentNullException.ThrowIfNull(view);
        _view = view;
        _trackingArea = new(
            CGRect.Empty,
            NSTrackingAreaOptions.MouseEnteredAndExited | NSTrackingAreaOptions.ActiveAlways | NSTrackingAreaOptions.InVisibleRect,
            _view,
            null);
        _view.AddTrackingArea(_trackingArea);
        _view.WantsLayer = true;
        var wake = NSEvent.OtherEvent(NSEventType.ApplicationDefined, CGPoint.Empty, 0, 0, 0, null, 0, 0, 0);
        ArgumentNullException.ThrowIfNull(wake);
        _wakeEvent = wake;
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
            var content = _window.ContentRectFor(_window.Frame);
            var screenHeight = ScreenFrame.HeightOf(_window.Screen, content.Y + content.Height);
            var scale = Scale;
            return new((int)Math.Round(content.X * scale), (int)Math.Round((screenHeight - content.Y - content.Height) * scale));
        }
    }

    /// <inheritdoc/>
    public long NativeHandle => Volatile.Read(ref _disposed) == 0 ? _window.WindowNumber : 0;

    /// <inheritdoc/>
    public double Scale { get; private set; } = 1;

    /// <inheritdoc/>
    public bool IsMaximized => _window.IsZoomed;

    /// <inheritdoc/>
    public IRenderBackend Backend { get; }

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility { get; }

    /// <inheritdoc/>
    public IObservable<WindowEvent> Events => _events;

    /// <summary>Tells whether a finished CPU frame can be shown.</summary>
    /// <param name="disposed">Not 0 once the window is disposed.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="layer">The window's layer, or <see langword="null"/> before it has one.</param>
    /// <returns><see langword="true"/> when the window is open, the frame has pixels and there is a layer to show it in.</returns>
    public static bool CanPresent(int disposed, SurfaceSize size, CALayer? layer) => disposed == 0 && !size.IsEmpty && layer is not null;

    /// <summary>Turns the pointer leaving a tracking area into a window event; only the window's own area means the pointer left the window.</summary>
    /// <param name="area">The handle of the tracking area the pointer left.</param>
    /// <param name="windowArea">The handle of the window's own tracking area.</param>
    /// <returns>A pointer-left event, or the default for another area.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowEvent Exited(nint area, nint windowArea) => area == windowArea ? new(WindowEventKind.PointerLeft, 0, 0, 0, 0) : default;

    /// <summary>Finds what a Cocoa pointer event changes. Only the left, right and middle buttons are used; others, such as back, are not.</summary>
    /// <typeparam name="TEvent">The type of the event the button number is read from.</typeparam>
    /// <param name="type">The event type.</param>
    /// <param name="cocoaEvent">The event.</param>
    /// <param name="buttonNumber">Reads the event's button number, asked only for a button past the right one, as only those events have one to give.</param>
    /// <returns>The change, or none for an event the app does not use.</returns>
    public static CocoaPointerChange PointerChangeOf<TEvent>(NSEventType type, TEvent cocoaEvent, Func<TEvent, nint> buttonNumber)
    {
        // The other-button types are handled before the switch: a guarded arm that fails makes the compiler test the other arms
        // again for a type it already knows, a branch no event can take.
        if (type is NSEventType.OtherMouseDown or NSEventType.OtherMouseUp)
        {
            var kind = type == NSEventType.OtherMouseDown ? WindowEventKind.PointerDown : WindowEventKind.PointerUp;
            return buttonNumber(cocoaEvent) == MiddleButtonNumber ? new(kind, PointerButtons.Middle) : default;
        }

        return type switch
        {
            NSEventType.LeftMouseDown => new(WindowEventKind.PointerDown, PointerButtons.Left),
            NSEventType.LeftMouseUp => new(WindowEventKind.PointerUp, PointerButtons.Left),
            NSEventType.RightMouseDown => new(WindowEventKind.PointerDown, PointerButtons.Right),
            NSEventType.RightMouseUp => new(WindowEventKind.PointerUp, PointerButtons.Right),
            NSEventType.MouseMoved or NSEventType.LeftMouseDragged or NSEventType.RightMouseDragged or NSEventType.OtherMouseDragged =>
                new(WindowEventKind.PointerMoved, PointerButtons.None),
            _ => default,
        };
    }

    /// <summary>Gets the system cursor of a pointer shape.</summary>
    /// <param name="cursor">The shape.</param>
    /// <returns>The cursor.</returns>
    public static NSCursor CursorOf(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Hand => NSCursor.PointingHandCursor,
        PointerCursor.Cross => NSCursor.CrosshairCursor,
        PointerCursor.Text => NSCursor.IBeamCursor,
        PointerCursor.Move => NSCursor.OpenHandCursor,
        PointerCursor.ResizeAcross => NSCursor.ResizeLeftRightCursor,
        PointerCursor.ResizeDown => NSCursor.ResizeUpDownCursor,
        _ => NSCursor.ArrowCursor,
    };

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]> PickPaths(FilePickerRequest request) => Signal.Defer(() => Signal.Return(CocoaFilePanel.Choose(request)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<MessageResult> ShowMessage(MessageRequest request) => Signal.Defer(() => Signal.Return(CocoaAlert.Show(request)));

    /// <inheritdoc/>
    public void SetTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        _window.Title = title;
    }

    /// <inheritdoc/>
    public void Raise()
    {
        _application.Activate();
        _window.MakeKeyAndOrderFront(null);
    }

    /// <inheritdoc/>
    public void SetMaximized(bool on)
    {
        // Zooming only toggles, so the window is zoomed when it is not in the state asked for.
        if (on != IsMaximized)
        {
            _window.Zoom(null);
        }
    }

    /// <inheritdoc/>
    public void SetSize(int width, int height)
    {
        // A Cocoa window is sized in points, which are already the logical units, and the resize reaches the view as a size change.
        if (width > 0 && height > 0)
        {
            _window.SetContentSize(new(width, height));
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
        _window.ToggleFullScreen(null);
    }

    /// <inheritdoc/>
    public void SetClipboardText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var pasteboard = NSPasteboard.GeneralPasteboard;
        _ = pasteboard.ClearContents();
        _ = pasteboard.SetStringForType(text, PlainTextType);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => NSPasteboard.GeneralPasteboard.GetStringForType(PlainTextType);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetCursor(PointerCursor cursor) => CursorOf(cursor).Set();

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
            _application.PostEvent(_wakeEvent, true);
        }
    }

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var wait = Volatile.Read(ref _frameWanted) != 0 ? 0 : timeoutMilliseconds;
        var next = NextEvent(wait);
        while (next is not null)
        {
            Dispatch(next);
            next = NextEvent(0);
        }

        ReportWindowChanges();
        (Accessibility as MacAccessibilityBridge)?.FollowVoiceOver();

        // The menu bar belongs to the app, so the window the user works in puts its own menus back on it.
        if (_window.IsKeyWindow)
        {
            _menuBar?.Restore(_application);
        }

        if (Interlocked.Exchange(ref _frameWanted, 0) != 0)
        {
            _events.OnNext(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        }
    }

    /// <inheritdoc/>
    public void Show()
    {
        _window.MakeKeyAndOrderFront(null);
        _application.Activate();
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
        ((CocoaHostedWindow)_window).Owner = null;
        Backend.Dispose();
        Accessibility.Dispose();
        _menuBar?.Dispose();
        _events.Dispose();
        _window.Close();
        _trackingArea.Dispose();
        _layer?.Dispose();
        _colors.Dispose();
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
        if (!CanPresent(Volatile.Read(ref _disposed), size, _layer))
        {
            return;
        }

        // The layer may read the image after this call returns, so the image owns a copy of the frame.
        nint data;
        fixed (byte* bytes = pixels)
        {
            data = NativeMethods.DataCreate(0, bytes, stride * size.Height);
        }

        var provider = NativeMethods.DataProviderCreate(data);
        var image = NativeMethods.ImageCreate((nuint)size.Width, (nuint)size.Height, BitsPerChannel, BitsPerPixel, (nuint)stride, _colors.Handle, PremultipliedBgra, provider, null, 0, 0);
        ArgumentNullException.ThrowIfNull(_layer);
        NativeMethods.SendVoid(_layer.Handle, SetContents, image);
        NativeMethods.Release(image);
        NativeMethods.Release(provider);
        NativeMethods.Release(data);
    }

    /// <summary>Takes the next event from the queue, waiting for one at most as long as given.</summary>
    /// <param name="timeoutMilliseconds">The longest wait, 0 for none or a negative number for no limit.</param>
    /// <returns>The event, or <see langword="null"/> when none came in time.</returns>
    private NSEvent? NextEvent(int timeoutMilliseconds)
    {
        if (timeoutMilliseconds <= 0)
        {
            return _application.NextEvent(NSEventMask.AnyEvent, timeoutMilliseconds == 0 ? _distantPast : _distantFuture, NSRunLoopMode.Default, true);
        }

        using var until = NSDate.FromTimeIntervalSinceNow(timeoutMilliseconds / MillisecondsPerSecond);
        return _application.NextEvent(NSEventMask.AnyEvent, until, NSRunLoopMode.Default, true);
    }

    /// <summary>Starts the Metal backend on a Metal layer in the window.</summary>
    /// <returns>The backend.</returns>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use.</exception>
    private MetalRenderBackend StartMetal()
    {
        var layer = new CAMetalLayer();
        _view.Layer = layer;
        _layer = layer;
        return new(layer);
    }

    /// <summary>Starts the CPU backend, whose frames are shown as the contents of a plain layer.</summary>
    /// <returns>The backend.</returns>
    private CpuRenderBackend StartCpu()
    {
        var layer = new CALayer();
        _view.Layer = layer;
        _layer = layer;
        return new(Present);
    }

    /// <summary>Reads the size of the drawing area and the display scale.</summary>
    private void ReadSize()
    {
        var bounds = _view.Bounds;
        Scale = Math.Max(1, _window.BackingScaleFactor);
        _heightInPoints = bounds.Height;
        _size = new((int)Math.Round(bounds.Width * Scale), (int)Math.Round(bounds.Height * Scale));
        _layer?.ContentsScale = (nfloat)Scale;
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
            _events.OnNext(new(WindowEventKind.Resized, _size.Width, _size.Height, 0, 0));
        }

        if (_shown && !_window.IsVisible)
        {
            RequestClose();
        }
    }

    /// <summary>Reports an event to the app and passes it on to Cocoa, which moves, resizes and closes the window.</summary>
    /// <param name="next">The event.</param>
    private void Dispatch(NSEvent next)
    {
        // Every window of the app reads the one application queue, so an event for another of its windows is that window's to report.
        if (next.Window is CocoaHostedWindow { Owner: { } owner } && !ReferenceEquals(owner, this))
        {
            owner.Report(next);
            return;
        }

        Report(next);
    }

    /// <summary>Reports an event of this window and passes it on to AppKit; key events stay with the app.</summary>
    /// <param name="next">The event.</param>
    private void Report(NSEvent next)
    {
        var type = next.Type;
        if (type is NSEventType.KeyDown or NSEventType.KeyUp)
        {
            // Key events stay with the app: passed on with nothing to take them, Cocoa answers each with the alert sound.
            ReportKey(next, type == NSEventType.KeyDown);
            return;
        }

        if (type != NSEventType.ApplicationDefined && Translate(next, type) is { Kind: not WindowEventKind.None } windowEvent)
        {
            _events.OnNext(windowEvent);
        }

        _application.SendEvent(next);
    }

    /// <summary>Asks the app to close the window, once, as Command and Q and Quit in the application menu do; it asks about unsaved work first.</summary>
    private void RequestClose()
    {
        if (Interlocked.Exchange(ref _closeReported, 1) == 0)
        {
            _events.OnNext(new(WindowEventKind.CloseRequested, 0, 0, 0, 0));
        }
    }

    /// <summary>Reports a key event. Command and Q asks to close the window, as it does in every Mac application.</summary>
    /// <param name="next">The event.</param>
    /// <param name="down">Whether the key went down.</param>
    private void ReportKey(NSEvent next, bool down)
    {
        var keyCode = next.KeyCode;
        var modifiers = CocoaInput.ToModifiers((ulong)next.ModifierFlags);
        if (down && keyCode == QuitKey && (modifiers & KeyModifiers.Control) != 0)
        {
            RequestClose();
            return;
        }

        _events.OnNext(new(down ? WindowEventKind.KeyDown : WindowEventKind.KeyUp, 0, 0, (uint)CocoaInput.ToKey(keyCode), (uint)modifiers));
        if (down && (modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0)
        {
            CocoaText.Report(next.Characters, (uint)modifiers, _events);
        }
    }

    /// <summary>Turns a pointer or scroll event into a window event.</summary>
    /// <param name="next">The event.</param>
    /// <param name="type">The event type.</param>
    /// <returns>The window event, or the default for an event the app has no use for.</returns>
    private WindowEvent Translate(NSEvent next, NSEventType type)
    {
        if (type == NSEventType.MouseExited)
        {
            return Exited(next.TrackingArea?.Handle ?? 0, _trackingArea.Handle);
        }

        var modifiers = (uint)CocoaInput.ToModifiers((ulong)next.ModifierFlags);
        if (type == NSEventType.ScrollWheel)
        {
            // A trackpad reports points and a wheel reports lines, and a line is one notch.
            var perUnit = next.HasPreciseScrollingDeltas ? UnitsPerPoint : WindowEvent.ScrollNotch;
            var sideways = next.ScrollingDeltaX * perUnit;
            var upward = next.ScrollingDeltaY * perUnit;
            return new(WindowEventKind.Scrolled, (int)Math.Round(sideways), (int)Math.Round(upward), 0, modifiers);
        }

        var location = next.LocationInWindow;
        var x = (int)Math.Round(location.X * Scale);
        var y = (int)Math.Round((_heightInPoints - location.Y) * Scale);
        var change = PointerChangeOf(type, next, static cocoaEvent => cocoaEvent.ButtonNumber);
        if (change.Kind == WindowEventKind.PointerMoved)
        {
            return new(WindowEventKind.PointerMoved, x, y, (uint)_held, modifiers);
        }

        return change.Kind == WindowEventKind.None ? default : Press(change.Button, change.Kind == WindowEventKind.PointerDown, x, y, modifiers);
    }

    /// <summary>Makes a button event and keeps track of the buttons held.</summary>
    /// <param name="button">The button.</param>
    /// <param name="pressed">Whether it went down.</param>
    /// <param name="x">The x in device pixels.</param>
    /// <param name="y">The y in device pixels.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <returns>The window event.</returns>
    private WindowEvent Press(PointerButtons button, bool pressed, int x, int y, uint modifiers)
    {
        _held = pressed ? _held | button : _held & ~button;
        return new(pressed ? WindowEventKind.PointerDown : WindowEventKind.PointerUp, x, y, (uint)button, modifiers);
    }
}
