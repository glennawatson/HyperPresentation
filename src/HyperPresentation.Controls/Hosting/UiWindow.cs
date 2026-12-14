// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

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

    /// <summary>The published tree, or <see langword="null"/> when the window has no accessibility bridge.</summary>
    private readonly ElementAccessibility? _readers;

    /// <summary>The shapes and text made for the backend the look was made for.</summary>
    private BackendResources _resources;

    /// <summary>The scale the look was made for.</summary>
    private double _scale;

    /// <summary>The cursor last shown.</summary>
    private PointerCursor _cursor;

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
        Host = ElementHost.Attach(content, MakeLook(window.Backend, window.Scale));
        Host.Logger = options.Logger;
        Host.Clipboard = new WindowClipboard(window);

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
        bridge.Attach(_readers);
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

    /// <summary>Gets or sets the window's title; the host's <see cref="ElementHost.Title"/>, which a layout's <c>title</c> binding sets, is the same.</summary>
    public string Title
    {
        get => Host.Title;
        set => Host.Title = value;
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

    /// <summary>Gets the pointer shape for what is under the pointer or held: the text beam over a usable field, the two-headed arrow over a divider, otherwise the arrow.</summary>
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
        SheetView { Dragging: SheetDrag.Sheets } => PointerCursor.Move,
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
    public Task PlayVideoAsync(ImageView view, string path, CancellationToken cancellationToken)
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
        return presentation.StartAsync(path, cancellationToken);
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
        if (!Host.ToolTipShown && Host.Hovered is { ToolTip.Length: > 0 } && _rest.ElapsedMilliseconds >= Options.ToolTipDelay)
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

        // Animated or changing colours can leave shapes no frame draws any more; they are let go once the frame is presented.
        _ = _resources.Shapes.Trim();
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
        Context.Leave(_window);

        // The window unpublishes the tree through its bridge as it closes, so it goes before the tree and the surfaces it drew.
        _owned?.Dispose();
        _readers?.Dispose();
        Host.Dispose();
        _resources.Dispose();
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
        _subscriptions.Add(Host.Invalidated.SubscribeSafe(_ => _window.RequestFrame(), onError));
        _subscriptions.Add(Host.TitleChanged.SubscribeSafe(ShowTitle, onError));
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

    /// <summary>Handles one window event.</summary>
    /// <param name="windowEvent">The event.</param>
    private void OnEvent(WindowEvent windowEvent)
    {
        switch (windowEvent.Kind)
        {
            case WindowEventKind.CloseRequested:
            {
                Close();
                return;
            }

            case WindowEventKind.Exposed or WindowEventKind.Resized:
            {
                Draw();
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
        return new(Options.Palette, ControlMetrics.For(scale, Options.TextPoints), _resources.Shapes, _resources.Text) { ReduceMotion = Options.ReduceMotion, ScrollBars = Options.ScrollBars };
    }
}
