// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Runs a tree of elements in a platform window: draws a frame only when the tree asks for one, routes the window's input to
/// it, keeps the look, the cached shapes and the fonts in step with the window's render backend and display scale, shows a
/// control's tool tip once the pointer rests on it, and publishes the tree to screen readers. It needs nothing of the platform
/// beyond <see cref="IPlatformWindow"/>, so the same window runs on Wayland, X11, Win32 and Cocoa.
/// </summary>
[DebuggerDisplay("UiWindow: {Options.Title}, open {IsOpen}")]
public sealed class UiWindow : IDisposable
{
    /// <summary>How long one pump of the event loop waits for events, in milliseconds, so a resting pointer's tool tip can show.</summary>
    private const int PumpMilliseconds = 100;

    /// <summary>The smallest change of scale that is reported.</summary>
    private const double ScaleStep = 0.001;

    /// <summary>The window.</summary>
    private readonly IPlatformWindow _window;

    /// <summary>Something the window owns and disposes with itself, such as the platform window and its bridge.</summary>
    private readonly IDisposable? _owned;

    /// <summary>The subscriptions to the window and the tree.</summary>
    private readonly MultipleDisposable _subscriptions = [];

    /// <summary>The image views with a video frame or active playback.</summary>
    private readonly Dictionary<ImageView, VideoPresentation> _videoViews = [];

    /// <summary>Measures the time moving pictures follow.</summary>
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>Measures how long the pointer has rested.</summary>
    private readonly Stopwatch _rest = new();

    /// <summary>Signals each request to close the window.</summary>
    private readonly Signal<QuitRequest> _closeRequested = new();

    /// <summary>Signals the window gaining and losing the keyboard.</summary>
    private readonly Signal<bool> _activeChanged = new();

    /// <summary>Signals the window's scale changing.</summary>
    private readonly Signal<double> _scaleChanged = new();

    /// <summary>The published tree, or <see langword="null"/> when the window has no accessibility bridge.</summary>
    private readonly ElementAccessibility? _readers;

    /// <summary>Signals what the system tells the app, on the window thread.</summary>
    private readonly Signal<SystemNotice> _systemNotices = new();

    /// <summary>Signals the system preferences when they change.</summary>
    private readonly Signal<SystemPreferences> _preferencesChanged = new();

    /// <summary>Signals when the window stops or starts being seen.</summary>
    private readonly Signal<bool> _hiddenChanged = new();

    /// <summary>Signals when a display is added, removed or rearranged.</summary>
    private readonly Signal<RxVoid> _displaysChanged = new();

    /// <summary>The icons of the screens open in this window, which belong to the window alone.</summary>
    private readonly IconSet _icons;

    /// <summary>Whether the window last had the keyboard.</summary>
    private bool _active;

    /// <summary>Whether the window cannot be seen.</summary>
    private bool _hidden;

    /// <summary>Delivers a notice posted from another thread, made when the first one is.</summary>
    private SendOrPostCallback? _deliverPosted;

    /// <summary>The scale last signalled, or 0 before the first.</summary>
    private double _signalledScale;

    /// <summary>The shapes and text made for the backend the look was made for.</summary>
    private BackendResources _resources;

    /// <summary>The scale the look was made for.</summary>
    private double _scale;

    /// <summary>The cursor last shown.</summary>
    private PointerCursor _cursor;

    /// <summary>The element whose text the input method was last told about, or <see langword="null"/>.</summary>
    private IElement? _typing;

    /// <summary>What the input method was last told about it.</summary>
    private TextInputState _told;

    /// <summary>Whether the window has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="UiWindow"/> class.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">How the window looks.</param>
    /// <param name="owned">What the window disposes with itself.</param>
    /// <param name="context">The context the window's thread runs posted work in, which a post to it wakes the window for.</param>
    private UiWindow(IPlatformWindow window, IElement content, UiWindowOptions options, IDisposable? owned, WindowSynchronizationContext context)
    {
        _window = window;
        _owned = owned;
        Options = options;
        _resources = BackendResources.Create(window.Backend);
        _icons = new(BakeTargets.ForBackend(window.Traits.GpuBackend));
        Host = ElementHost.Attach(content, MakeLook(window.Backend, window.Scale));
        Host.Conventions = window.Traits.Conventions;
        Host.Logger = options.Logger;
        Host.Clipboard = new WindowClipboard(window);
        Host.Media = options.Media;
        if (options.KeyBindings is { } keys)
        {
            Host.KeyBindings = keys;
        }

        // A theme the tree's layout gave before it was in a window wins over the options' palette.
        if (Host.Theme is { } theme)
        {
            Options = Options with { Palette = Options.Themes.For(theme) };
            Host.Look = MakeLook(window.Backend, window.Scale);
        }

        // A title the tree's layout gave before it was in a window wins over the options' first title.
        if (Host.Title.Length > 0)
        {
            Options = options with { Title = Host.Title };
        }
        else
        {
            Host.Title = options.Title;
        }

        context.Join(window);
        Context = context;
        Host.Platform = window;
        if (window.Accessibility is not { } bridge)
        {
            return;
        }

        _readers = ElementAccessibility.Attach(Host);
        _readers.Context = context;
        bridge.Attach(new WindowAccessibleTree(_readers, context));
    }

    /// <summary>Gets how the window looks.</summary>
    public UiWindowOptions Options { get; private set; }

    /// <summary>Gets the host of the tree.</summary>
    public ElementHost Host { get; }

    /// <summary>Gets the platform window the tree runs in, for the system services it offers, such as its file chooser and message box.</summary>
    public IPlatformWindow Platform => _window;

    /// <summary>Gets a value indicating whether the window is still open.</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>
    /// Gets the context that runs posted work on the thread that pumps the window. <see cref="Run"/> makes it the thread's current
    /// context, so awaits and schedulers built on it come back to the elements' thread; <see cref="Pump"/> runs what is waiting.
    /// </summary>
    public WindowSynchronizationContext Context { get; }

    /// <summary>
    /// Gets each request a person makes to close the window, before it closes. Set <see cref="QuitRequest.Cancel"/> to keep it open.
    /// <see cref="Close"/> and disposing close without asking.
    /// </summary>
    public IObservable<QuitRequest> CloseRequested => _closeRequested;

    /// <summary>Gets whether the window has the keyboard, each time that changes.</summary>
    public IObservable<bool> ActiveChanged => _activeChanged;

    /// <summary>Gets the window's scale each time it changes, as when it moves to a display of another scale.</summary>
    public IObservable<double> ScaleChanged => _scaleChanged;

    /// <summary>Gets a signal of the window becoming hidden, as when it is minimised, and being seen again.</summary>
    public IObservable<bool> HiddenChanged => _hiddenChanged;

    /// <summary>Gets a signal of a display being added, removed or rearranged.</summary>
    public IObservable<RxVoid> DisplaysChanged => _displaysChanged;

    /// <summary>Gets the system preferences as last read: the theme, contrast, motion, text size, language and power saving.</summary>
    public SystemPreferences Preferences => _window.SystemMonitor?.Preferences ?? SystemPreferences.Unknown;

    /// <summary>Gets a signal of the system preferences changing, on the window thread.</summary>
    public IObservable<SystemPreferences> PreferencesChanged => _preferencesChanged;

    /// <summary>
    /// Gets what the system tells the app, on the window thread: preference changes, sleep, waking and the end of the session. Set
    /// <see cref="SystemNotice.Cancel"/> while handling <see cref="SystemNoticeKind.SessionEnding"/> to ask the session not to end.
    /// </summary>
    public IObservable<SystemNotice> SystemNotices => _systemNotices;

    /// <summary>Gets or sets the window's title; the host's <see cref="ElementHost.Title"/>, which a layout's <c>title</c> binding sets, is the same.</summary>
    public string Title
    {
        get => Host.Title;
        set => Host.Title = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the window covers its screen; the host's <see cref="ElementHost.IsFullScreen"/>, which a
    /// layout's <c>fullScreen</c> binding sets, is the same.
    /// </summary>
    public bool IsFullScreen
    {
        get => Host.IsFullScreen;
        set => Host.IsFullScreen = value;
    }

    /// <summary>Runs a tree in a window: shows it, sets its title and size, and follows its events from now on.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The tree, which must not be in another host.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <returns>The running window; dispose it to stop following the window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static UiWindow Attach(IPlatformWindow window, IElement content, UiWindowOptions options) => Attach(window, content, options, null);

    /// <summary>Runs a tree in a window it owns: as <see cref="Attach(IPlatformWindow, IElement, UiWindowOptions)"/>, and disposes <paramref name="owned"/> with itself.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The tree, which must not be in another host.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <param name="owned">What the window disposes with itself, such as the platform window and its bridge.</param>
    /// <returns>The running window.</returns>
    public static UiWindow Attach(IPlatformWindow window, IElement content, UiWindowOptions options, IDisposable? owned)
    {
        ArgumentNullException.ThrowIfNull(window);
        return Attach(window, content, options, owned, new(window));
    }

    /// <summary>
    /// Runs a tree in a window that shares a context with other windows one thread pumps, as the windows of a
    /// <see cref="UiWindowGroup"/> do: as <see cref="Attach(IPlatformWindow, IElement, UiWindowOptions, IDisposable)"/>, and posts to
    /// the context wake this window too until it is disposed.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The tree, which must not be in another host.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <param name="owned">What the window disposes with itself, such as the platform window and its bridge.</param>
    /// <param name="context">The context the windows share.</param>
    /// <returns>The running window.</returns>
    public static UiWindow Attach(IPlatformWindow window, IElement content, UiWindowOptions options, IDisposable? owned, WindowSynchronizationContext context)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(context);
        var ui = new UiWindow(window, content, options, owned, context);
        ui.Follow();
        window.SetTitle(ui.Options.Title);
        if (options.Width > 0 && options.Height > 0)
        {
            window.SetSize(options.Width, options.Height);
        }

        window.Show();

        // Window managers only take a full screen request for a window that is shown, so a state given before is sent now.
        if (ui.Host.IsFullScreen)
        {
            window.SetFullScreen(true);
        }

        window.RequestFrame();
        return ui;
    }

    /// <summary>
    /// Runs a layout's view in a window and binds it to its view model: attaches the view's tree first, so bindings that reach the
    /// window, such as the layout's <c>title</c>, find it, then binds, and ends the bindings when the window is disposed.
    /// </summary>
    /// <typeparam name="TViewModel">The view model's type.</typeparam>
    /// <param name="window">The window.</param>
    /// <param name="view">The generated view.</param>
    /// <param name="viewModel">The view model.</param>
    /// <param name="options">How the window opens and looks; its logger takes the bindings' failures.</param>
    /// <param name="owned">What the window disposes with itself, such as the platform window and its bridge.</param>
    /// <returns>The running window.</returns>
    public static UiWindow Show<TViewModel>(IPlatformWindow window, IView<TViewModel> view, TViewModel viewModel, UiWindowOptions options, IDisposable? owned)
    {
        ArgumentNullException.ThrowIfNull(view);
        var ui = Attach(window, view.Root, options, owned);
        try
        {
            ui._subscriptions.Add(view.Bind(viewModel, options.Logger));
        }
        catch
        {
            ui.Dispose();
            throw;
        }

        return ui;
    }

    /// <summary>Gets the pointer shape for what is under the pointer or held, such as the text beam over a usable field or what the app set over its sheets.</summary>
    /// <param name="under">The element under the pointer, or held.</param>
    /// <param name="host">The element host.</param>
    /// <returns>The shape.</returns>
    public static PointerCursor CursorFor(IElement? under, ElementHost host) => under switch
    {
        null => PointerCursor.Arrow,
        _ when !ElementInput.IsUsable(under) => PointerCursor.Arrow,
        TextField => PointerCursor.Text,
        RichLabel { HoverLink: >= 0 } => PointerCursor.Hand,
        Canvas canvas => CanvasCursor(host, canvas),
        SheetView sheets => SheetPointer.CursorOf(host, sheets),
        SplitView { IsStacked: true } => PointerCursor.ResizeDown,
        SplitView or Table { Resizing: >= 0 } or Table { HoverEdge: >= 0 } => PointerCursor.ResizeAcross,
        _ => PointerCursor.Arrow,
    };

    /// <summary>Changes how the window looks, such as its colours or text size, and lays the tree out again.</summary>
    /// <param name="options">The new options; the title is set again too.</param>
    public void Restyle(UiWindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Options = options;
        Host.Logger = options.Logger;
        if (options.KeyBindings is { } keys)
        {
            Host.KeyBindings = keys;
        }

        Host.Title = options.Title;
        _window.SetTitle(options.Title);
        Host.Look = MakeLook(_window.Backend, _window.Scale);
    }

    /// <summary>Ends <see cref="Run"/> after the events being read, as when a view model's Close is chosen; dispose the window after.</summary>
    public void Close()
    {
        IsOpen = false;
        foreach (var pair in _videoViews)
        {
            ReleaseVideo(pair.Key, pair.Value);
        }

        _videoViews.Clear();
    }

    /// <summary>Plays the first decodable video track in an image view while the window pumps events. Audio is not played.</summary>
    /// <param name="view">An image view attached to this window.</param>
    /// <param name="path">The media file to open.</param>
    /// <param name="cancellationToken">Cancels playback. The most recent picture stays on screen until replaced.</param>
    /// <returns>A task that completes when decoding and presenting the video ends.</returns>
    /// <exception cref="InvalidOperationException">The window is closed or the view belongs to another window.</exception>
    /// <exception cref="NotSupportedException">HyperCodecs does not support the file or its video track.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PlayVideoAsync(ImageView view, [StringLength(int.MaxValue, MinimumLength = 1)] string path, CancellationToken cancellationToken) =>
        PlayVideoAsync(view, path, Acceleration.Auto, cancellationToken);

    /// <summary>Plays the first decodable video track in an image view while the window pumps events. Audio is not played.</summary>
    /// <param name="view">An image view attached to this window.</param>
    /// <param name="path">The media file to open.</param>
    /// <param name="acceleration">Where the pictures are decoded and shown; <see cref="Acceleration.Auto"/> follows the system and this window's render backend.</param>
    /// <param name="cancellationToken">Cancels playback. The most recent picture stays on screen until replaced.</param>
    /// <returns>A task that completes when decoding and presenting the video ends.</returns>
    /// <exception cref="InvalidOperationException">The window is closed or the view belongs to another window.</exception>
    /// <exception cref="NotSupportedException">HyperCodecs does not support the file or its video track.</exception>
    public Task PlayVideoAsync(ImageView view, [StringLength(int.MaxValue, MinimumLength = 1)] string path, Acceleration acceleration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentException.ThrowIfNullOrEmpty(path);
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsOpen || !ReferenceEquals(ElementChanges.Owner(view), Host))
        {
            throw new InvalidOperationException("The image view must belong to this open window.");
        }

        view.ReleaseVideo();
        var presentation = new VideoPresentation(_window.RequestFrame);
        view.Video = presentation;
        _videoViews[view] = presentation;
        view.Invalidate(true);
        var gpu = _window.Backend.Kind != RenderBackendKind.Cpu;
        return presentation.StartAsync(path, new(Host.Media ?? new ManagedMediaPlatform(), acceleration, gpu, false, TimeProvider.System), cancellationToken);
    }

    /// <summary>Reads the window's events until it closes.</summary>
    public void Run()
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(Context);
        try
        {
            while (IsOpen)
            {
                Pump(PumpMilliseconds);
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Reads the events the window has queued, waiting up to a while for one, and shows a resting pointer's tool tip.</summary>
    /// <param name="timeoutMilliseconds">How long to wait for an event.</param>
    public void Pump(int timeoutMilliseconds)
    {
        // Work posted while the window waited runs first, so a view model's changes are in the tree before its next frame.
        _ = Context.Drain();
        _window.PumpEvents(Context.Waiting > 0 ? 0 : timeoutMilliseconds);
        _ = Context.Drain();
        _ = Host.ExpireToast();
        if (!Host.ToolTipShown && ElementToolTips.TextOf(Host.Hovered).Length > 0 && _rest.ElapsedMilliseconds >= Options.ToolTipDelay)
        {
            Host.ToolTipShown = true;
        }
    }

    /// <summary>Draws a frame of the tree now.</summary>
    public void Draw()
    {
        KeepLook();
        UpdateVideoSizes();
        var size = _window.ClientSize;
        Host.Resize(new(0, 0, size.Width, size.Height));
        Host.Clock = _clock.Elapsed.TotalSeconds;
        using (var pass = _window.Backend.BeginFrame())
        {
            pass.Clear(Options.Palette.Window.Background);
            ElementPainter.Paint(pass, Host);
        }

        if (Host.IsAnimating)
        {
            // Something moving asks for the next frame; the window paces it to the display.
            _window.RequestFrame();
        }

        TellInputMethod();

        // Animated or changing colours can leave shapes no frame draws any more; they are let go once the frame is presented.
        _ = _resources.Shapes.Trim();
        _ = _resources.Text.Trim();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Close();
        _subscriptions.Dispose();
        Complete(_closeRequested);
        Complete(_activeChanged);
        Complete(_scaleChanged);
        Complete(_systemNotices);
        Complete(_preferencesChanged);
        Complete(_hiddenChanged);
        Complete(_displaysChanged);
        Context.Leave(_window);

        // The window unpublishes the tree through its bridge as it closes, so it goes before the tree and the surfaces it drew.
        _owned?.Dispose();
        _readers?.Dispose();
        Host.Dispose();
        _icons.Dispose();
        _resources.Dispose();
    }

    /// <summary>Ends a signal.</summary>
    /// <typeparam name="T">What it carries.</typeparam>
    /// <param name="signal">The signal.</param>
    private static void Complete<T>(Signal<T> signal)
    {
        signal.OnCompleted();
        signal.Dispose();
    }

    /// <summary>Releases this window's video without disturbing newer playback started in another window.</summary>
    /// <param name="view">The video view.</param>
    /// <param name="video">The playback this window owns.</param>
    private static void ReleaseVideo(ImageView view, VideoPresentation video)
    {
        if (ReferenceEquals(view.Video, video))
        {
            view.ReleaseVideo();
        }
        else
        {
            video.Dispose();
        }
    }

    /// <summary>Keeps the app's cursor over its content or during its drag, and uses the arrow over the bars.</summary>
    /// <param name="host">The element host.</param>
    /// <param name="canvas">The canvas under the pointer or held.</param>
    /// <returns>The pointer shape.</returns>
    private static PointerCursor CanvasCursor(ElementHost host, Canvas canvas)
    {
        if (!canvas.HasScrollExtent)
        {
            return canvas.Cursor;
        }

        var content = host.Pressed == canvas
            ? canvas.BarPress is null
            : ElementCanvasScrolling.VisibleBox(canvas).Contains(host.PointerAt.X, host.PointerAt.Y);
        return content ? canvas.Cursor : PointerCursor.Arrow;
    }

    /// <summary>
    /// Tells the input method about the focused control as it was last drawn: switched off for the control it leaves, then on for the one
    /// it moves to, and again only when something about it changes.
    /// </summary>
    private void TellInputMethod()
    {
        var state = ElementInputMethod.StateOf(Host.Look, Host.Focused);
        var typing = state is null ? null : Host.Focused;

        // A field that turns read-only, or back, starts afresh, so that nothing composed stays in it.
        if (!ReferenceEquals(typing, _typing) || (state?.IsReadOnly ?? false) != _told.IsReadOnly)
        {
            if (_typing is not null)
            {
                ElementInputMethod.EndComposition(_typing);
                _window.StopTextInput();
            }

            _typing = typing;
            _told = default;
        }

        if (state is not { } told || told == _told)
        {
            return;
        }

        _told = told;
        _window.StartTextInput(told);
    }

    /// <summary>Applies newly decoded dimensions before the next layout and releases detached videos.</summary>
    private void UpdateVideoSizes()
    {
        foreach (var (view, video) in _videoViews)
        {
            if (!ReferenceEquals(view.Video, video) || !ReferenceEquals(ElementChanges.Owner(view), Host))
            {
                ReleaseVideo(view, video);
                _ = _videoViews.Remove(view);
                continue;
            }

            var size = video.Size;
            if (size == view.VideoSize)
            {
                continue;
            }

            view.VideoSize = size;
            view.Invalidate(true);
        }
    }

    /// <summary>Follows the window's events and the tree's requests for frames.</summary>
    private void Follow()
    {
        var onError = LogMessages.SignalFailures(Options.Logger);
        _subscriptions.Add(_window.Events.SubscribeSafe(HandleEvent, onError));
        _subscriptions.Add(_window.Compositions.SubscribeSafe(composition => ElementInputMethod.Compose(Host, composition), onError));
        _subscriptions.Add(Host.Invalidated.SubscribeSafe(_ => _window.RequestFrame(), onError));
        _subscriptions.Add(Host.TitleChanged.SubscribeSafe(ShowTitle, onError));
        _subscriptions.Add(Host.FullScreenChanged.SubscribeSafe(_window.SetFullScreen, onError));
        _subscriptions.Add(Host.ThemeChanged.SubscribeSafe(ShowTheme, onError));
        if (_window.SystemMonitor is { } monitor)
        {
            _subscriptions.Add(monitor.Notices.SubscribeSafe(Hear, onError));
        }
    }

    /// <summary>Takes a notice to the window thread.</summary>
    /// <param name="notice">The notice.</param>
    private void Hear(SystemNotice notice)
    {
        if (Environment.CurrentManagedThreadId == Context.Thread)
        {
            Deliver(notice);
            return;
        }

        // A cached callback and the notice as its state, so a notice from the monitor's thread makes no closure.
        Context.Post(_deliverPosted ??= state => Deliver((SystemNotice)state!), notice);
    }

    /// <summary>Raises a notice, then answers it so the system need not wait longer.</summary>
    /// <param name="notice">The notice.</param>
    private void Deliver(SystemNotice notice)
    {
        try
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            _systemNotices.OnNext(notice);
            if (notice.Kind == SystemNoticeKind.PreferencesChanged)
            {
                _preferencesChanged.OnNext(notice.Preferences);
            }
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or AccessViolationException))
        {
            LogMessages.CarriedOn(Options.Logger, ex, "Handling a system notice failed.");
        }
        finally
        {
            notice.Answer();
        }
    }

    /// <summary>Signals a change in whether the window can be seen.</summary>
    /// <param name="windowEvent">A state change event.</param>
    private void ReportHidden(in WindowEvent windowEvent)
    {
        _ = WindowStateEvents.TryRead(windowEvent, out var states);
        var hidden = (states & WindowStates.Hidden) != 0;
        if (hidden == _hidden)
        {
            return;
        }

        _hidden = hidden;
        _hiddenChanged.OnNext(hidden);
    }

    /// <summary>Draws the window in a theme and keeps it in the options, so a restyle keeps it.</summary>
    /// <param name="theme">The theme.</param>
    private void ShowTheme(ThemeKind theme)
    {
        Options = Options with { Palette = Options.Themes.For(theme) };
        Host.Look = MakeLook(_window.Backend, _window.Scale);
        _window.RequestFrame();
    }

    /// <summary>Shows a new title in the window and keeps it in the options, so a restyle keeps it.</summary>
    /// <param name="title">The title.</param>
    private void ShowTitle(string title)
    {
        Options = Options with { Title = title };
        _window.SetTitle(title);
    }

    /// <summary>Handles one window event, reporting a handler that fails.</summary>
    /// <param name="windowEvent">The event.</param>
    private void HandleEvent(WindowEvent windowEvent)
    {
        try
        {
            OnEvent(windowEvent);
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or AccessViolationException))
        {
            // An exception that escaped would end the subscription, leaving a window that ignores every later event, closing included.
            LogMessages.CarriedOn(Options.Logger, ex, "Handling a window event failed.");
        }
    }

    /// <summary>Signals the keyboard arriving or leaving.</summary>
    private void ReportActive()
    {
        var active = _window.IsActive;
        if (active == _active)
        {
            return;
        }

        _active = active;
        _activeChanged.OnNext(active);
    }

    /// <summary>Signals a scale other than the last one.</summary>
    private void ReportScale()
    {
        var scale = _window.Scale;
        if (Math.Abs(scale - (_signalledScale > 0 ? _signalledScale : _scale)) < ScaleStep)
        {
            return;
        }

        _signalledScale = scale;
        _scaleChanged.OnNext(scale);
    }

    /// <summary>Handles one window event.</summary>
    /// <param name="windowEvent">The event.</param>
    private void OnEvent(WindowEvent windowEvent)
    {
        switch (windowEvent.Kind)
        {
            case WindowEventKind.CloseRequested:
            {
                var request = new QuitRequest();
                _closeRequested.OnNext(request);
                if (!request.Cancel)
                {
                    Close();
                }

                return;
            }

            case WindowEventKind.Exposed or WindowEventKind.Resized or WindowEventKind.Reconnected:
            {
                if (windowEvent.Kind == WindowEventKind.Reconnected)
                {
                    // The new connection has been told nothing.
                    _typing = null;
                }

                ReportScale();
                Draw();
                return;
            }

            case WindowEventKind.StateChanged:
            {
                // Gaining or losing the keyboard draws nothing new, so screen readers are told here rather than after a frame.
                _readers?.Sync();
                ReportActive();
                ReportHidden(windowEvent);
                break;
            }

            case WindowEventKind.DisplaysChanged:
            {
                _displaysChanged.OnNext(RxVoid.Default);
                ReportScale();
                return;
            }

            case WindowEventKind.PointerMoved:
            {
                _rest.Restart();
                break;
            }

            default:
            {
                break;
            }
        }

        _ = ElementInput.Handle(Host, windowEvent);
        ShowCursor();
    }

    /// <summary>Shows the pointer shape for what is held, or else what is under the pointer.</summary>
    private void ShowCursor()
    {
        var cursor = CursorFor(Host.Pressed ?? Host.Hovered, Host);
        if (cursor == _cursor)
        {
            return;
        }

        _cursor = cursor;
        _window.SetCursor(cursor);
    }

    /// <summary>Makes the look again when the backend or the scale has changed since the last frame.</summary>
    private void KeepLook()
    {
        var backend = _window.Backend;
        if (backend != _resources.Backend || Math.Abs(_window.Scale - _scale) > double.Epsilon)
        {
            Host.Look = MakeLook(backend, _window.Scale);
        }
    }

    /// <summary>Makes the look for a backend and scale, making new shapes and text when the backend is new.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="scale">The display scale.</param>
    /// <returns>The look.</returns>
    private ControlLook MakeLook(IRenderBackend backend, double scale)
    {
        if (backend != _resources.Backend)
        {
            // Cached shapes and text are surfaces of one backend, so a backend that changed, as after a GPU fallback, needs new ones.
            _resources.Dispose();
            _resources = BackendResources.Create(backend);
        }

        _scale = scale;
        _icons.UseShapes(_resources.Shapes);
        return new(Options.Palette, ControlMetrics.For(scale, Options.TextPoints, Options.Density), _resources.Shapes, _resources.Text)
        {
            ReduceMotion = Options.ReduceMotion,
            ScrollBars = Options.ScrollBars,
            Icons = _icons,
        };
    }
}
