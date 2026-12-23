// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Automation;

/// <summary>
/// A window of controls for a test to drive, running with no display or as a real window on the desktop. The test finds elements as
/// a screen reader names them, and each step waits until the window is ready for it, so a test needs no sleeps. The app's own code
/// runs on the window's thread; reach it with <see cref="InvokeAsync(Action{UiWindow}, CancellationToken)"/>.
/// </summary>
[DebuggerDisplay("UiPage: {Window.Title}, {_steps.Count} steps waiting")]
public sealed class UiPage : IUiScope, IAsyncDisposable
{
    /// <summary>How long one pump waits for events while a step waits, in milliseconds, so a step's timeout is noticed soon.</summary>
    private const int BusyPumpMilliseconds = 10;

    /// <summary>How long one pump waits for events while no step waits, in milliseconds.</summary>
    private const int IdlePumpMilliseconds = 100;

    /// <summary>The steps waiting for the window to be ready for them. Only the window's thread touches it.</summary>
    private readonly List<IUiStep> _steps = [];

    /// <summary>Takes a step on the window's thread.</summary>
    private readonly Action<IUiStep> _accept;

    /// <summary>Ends when the window's thread has ended.</summary>
    private readonly TaskCompletionSource<bool> _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>One once the page was asked to close.</summary>
    private int _closing;

    /// <summary>One once the window's thread takes no more steps.</summary>
    private int _ended;

    /// <summary>What ended the window's thread, when the app's own code failed on it.</summary>
    private Exception? _failure;

    /// <summary>Initializes a new instance of the <see cref="UiPage"/> class.</summary>
    /// <param name="platform">The window the page sends input through.</param>
    /// <param name="headless">The headless window behind it, or <see langword="null"/> on the desktop.</param>
    /// <param name="window">The window of controls running in it.</param>
    /// <param name="options">How long steps wait.</param>
    private UiPage(DrivenWindow platform, HeadlessWindow? headless, UiWindow window, UiPageOptions options)
    {
        Platform = platform;
        Headless = headless;
        Window = window;
        Options = options;
        _accept = _steps.Add;
    }

    /// <summary>Gets the window of controls. It belongs to the window's thread: use it inside <see cref="InvokeAsync(Action{UiWindow}, CancellationToken)"/>.</summary>
    public UiWindow Window { get; }

    /// <summary>Gets the window the controls are attached to, which the page sends its input through. It belongs to the window's thread.</summary>
    public DrivenWindow Platform { get; }

    /// <summary>Gets the headless window behind <see cref="Platform"/>, or <see langword="null"/> when the page runs a real window on the desktop.</summary>
    public HeadlessWindow? Headless { get; }

    /// <summary>Gets how the page was opened and how long its steps wait.</summary>
    public UiPageOptions Options { get; }

    /// <summary>Gets a task that ends when the window has closed and its thread has ended.</summary>
    public Task Closed => _closed.Task;

    /// <summary>
    /// Gets a value indicating whether the window is at rest: no posted work waits, the layout is up to date and the frame is drawn,
    /// or only something that keeps moving asks for more frames. Read it on the window's thread.
    /// </summary>
    public bool IsAtRest => Unrest is null;

    /// <summary>Gets what keeps the window from rest, for a message, or <see langword="null"/> when it is at rest. Read it on the window's thread.</summary>
    public string? Unrest => UnrestOf(Window.Context.Waiting, Window.Host.NeedsLayout, Platform.IsFramePending && !Window.Host.IsAnimating);

    /// <summary>Gets or sets where the pointer last went.</summary>
    internal ScreenPoint Pointer { get; set; }

    /// <summary>Gets the lists a search of the tree fills.</summary>
    internal UiSearchScratch Scratch { get; } = new();

    /// <summary>Gets the elements as screen readers are told of them.</summary>
    /// <exception cref="InvalidOperationException">The window publishes no tree.</exception>
    internal ElementAccessibility Tree => Window.Host.Reader ?? throw new InvalidOperationException("The window no longer publishes its elements to readers.");

    /// <summary>Opens a page on a tree of elements, with the usual options.</summary>
    /// <param name="content">Makes the tree, on the window's thread.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Task<UiPage> LaunchAsync(Func<IElement> content, CancellationToken cancellationToken) => LaunchAsync(content, new(), cancellationToken);

    /// <summary>Opens a page on a tree of elements.</summary>
    /// <param name="content">Makes the tree, on the window's thread.</param>
    /// <param name="options">How the window opens and how long steps wait.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    public static Task<UiPage> LaunchAsync(Func<IElement> content, UiPageOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(options);
        return LaunchAsync(window => UiWindow.Attach(window, content(), options.Window), options, cancellationToken);
    }

    /// <summary>
    /// Opens a page on a window the caller attaches, as with <c>UiWindow.Show</c> for a layout's view and its view model. A new thread
    /// makes the headless window, calls <paramref name="attach"/> and then pumps the window until the page is disposed or the app closes it.
    /// </summary>
    /// <param name="attach">Attaches the app's controls to the window it is given, on the window's thread, and returns the running window.</param>
    /// <param name="options">How the window opens and how long steps wait.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    public static Task<UiPage> LaunchAsync(Func<DrivenWindow, UiWindow> attach, UiPageOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        return StartAsync(new(() => MakeHeadless(options), attach, options), cancellationToken);
    }

    /// <summary>Opens a page on a tree of elements in a real window on the desktop, pumped by a new thread.</summary>
    /// <param name="open">Opens the real window, on the window's thread, as the app does: with the <c>PlatformHost.OpenWindow</c> of its platform project.</param>
    /// <param name="content">Makes the tree, on the window's thread.</param>
    /// <param name="options">How the controls look and how long steps wait. The window's size is asked of the desktop through <see cref="UiPageOptions.Window"/>.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    public static Task<UiPage> LaunchOnDesktopAsync(Func<AccessibleWindow> open, Func<IElement> content, UiPageOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(options);
        return LaunchOnDesktopAsync(open, window => UiWindow.Attach(window, content(), options.Window), options, cancellationToken);
    }

    /// <summary>
    /// Opens a page on a real window on the desktop that the caller attaches, pumped by a new thread. The page sends its keys, text
    /// and pointer straight to the controls, so it does not move the system's pointer; what a person does to the window arrives too.
    /// Systems whose windows belong to the first thread, such as macOS, need <see cref="DriveOnThisThread"/> instead.
    /// </summary>
    /// <param name="open">Opens the real window, on the window's thread, as the app does: with the <c>PlatformHost.OpenWindow</c> of its platform project.</param>
    /// <param name="attach">Attaches the app's controls to the window it is given, on the window's thread, and returns the running window.</param>
    /// <param name="options">How long steps wait.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    public static Task<UiPage> LaunchOnDesktopAsync(Func<AccessibleWindow> open, Func<DrivenWindow, UiWindow> attach, UiPageOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(options);
        return StartAsync(new(() => new(new DrivenWindow(open()), null), attach, options), cancellationToken);
    }

    /// <summary>
    /// Runs a real window on the desktop on the calling thread, for systems whose windows belong to the first thread, such as
    /// macOS: opens and pumps the window here, runs <paramref name="drive"/> on another thread, and returns once
    /// <paramref name="drive"/> has ended and the window has closed.
    /// </summary>
    /// <param name="open">Opens the real window, as the app does: with the <c>PlatformHost.OpenWindow</c> of its platform project.</param>
    /// <param name="attach">Attaches the app's controls to the window it is given and returns the running window.</param>
    /// <param name="options">How long steps wait.</param>
    /// <param name="drive">Drives the page. The page is disposed when it ends.</param>
    /// <param name="cancellationToken">Cancels opening the page, and is given to <paramref name="drive"/>.</param>
    /// <returns>A task that ends as <paramref name="drive"/> ended, or with why the window did not open.</returns>
    public static Task DriveOnThisThread(
        Func<AccessibleWindow> open,
        Func<DrivenWindow, UiWindow> attach,
        UiPageOptions options,
        Func<UiPage, CancellationToken, Task> drive,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(attach);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(drive);
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        var launch = new TaskCompletionSource<UiPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var driven = DriveWhenOpenAsync(launch.Task, drive, cancellationToken);
        var previous = SynchronizationContext.Current;
        try
        {
            Open(new(() => new(new DrivenWindow(open()), null), attach, options), launch, cancellationToken);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        return driven;
    }

    /// <inheritdoc/>
    public UiLocator Locate(UiQuery query) => new(this, null, query, UiLocator.EveryMatch, Options.Timeout);

    /// <summary>Presses a key on whatever has the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PressAsync(Key key, CancellationToken cancellationToken) => PressAsync(key, KeyModifiers.None, cancellationToken);

    /// <summary>Presses a key, with modifier keys held, on whatever has the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PressAsync(Key key, KeyModifiers held, CancellationToken cancellationToken) => RunAsync(
        $"press {key}",
        _ =>
        {
            UiActions.SendKey(Platform, key, held);
            return UiOutcome.Acted;
        },
        cancellationToken);

    /// <summary>Types text into whatever has the keyboard, a character at a time.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the text.</returns>
    public Task TypeAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        return RunAsync(
            "type",
            _ =>
            {
                UiActions.SendText(Platform, text);
                return UiOutcome.Acted;
            },
            cancellationToken);
    }

    /// <summary>Moves the pointer to a place in the window, with whatever buttons are held still held, as the middle of a drag.</summary>
    /// <param name="x">Device pixels from the left of the drawing area.</param>
    /// <param name="y">Device pixels from the top of the drawing area.</param>
    /// <param name="held">The buttons held during the move.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the move.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task MovePointerAsync(int x, int y, PointerButtons held, CancellationToken cancellationToken) => RunAsync(
        "move the pointer",
        _ =>
        {
            Pointer = new(x, y);
            Platform.SendPointerMove(new(x, y, held, KeyModifiers.None));
            return UiOutcome.Acted;
        },
        cancellationToken);

    /// <summary>Presses a pointer button where the pointer is, and keeps it held, as the start of a drag.</summary>
    /// <param name="button">The button.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the press.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PointerDownAsync(PointerButtons button, CancellationToken cancellationToken) => RunAsync(
        "press the pointer",
        _ =>
        {
            Platform.SendPointerDown(new(Pointer.X, Pointer.Y, button, KeyModifiers.None));
            return UiOutcome.Acted;
        },
        cancellationToken);

    /// <summary>Lets a pointer button go where the pointer is, as the end of a drag.</summary>
    /// <param name="button">The button.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the release.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PointerUpAsync(PointerButtons button, CancellationToken cancellationToken) => RunAsync(
        "release the pointer",
        _ =>
        {
            Platform.SendPointerUp(new(Pointer.X, Pointer.Y, button, KeyModifiers.None));
            return UiOutcome.Acted;
        },
        cancellationToken);

    /// <summary>Changes the size of the window's drawing area. A real window asks the desktop, which may give another size or none.</summary>
    /// <param name="width">The new width in device pixels.</param>
    /// <param name="height">The new height in device pixels.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window is laid out and drawn at the new size.</returns>
    public Task ResizeAsync(int width, int height, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return RunAsync(
            "resize the window",
            _ =>
            {
                if (Headless is { } headless)
                {
                    headless.Resize(width, height);
                }
                else
                {
                    Platform.SetSize(LogicalLength(width, Platform.Scale), LogicalLength(height, Platform.Scale));
                }

                return UiOutcome.Acted;
            },
            cancellationToken);
    }

    /// <summary>Runs work on the window's thread, such as changing a view model or a control, then waits for the window to come to rest.</summary>
    /// <param name="work">The work, given the window of controls.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the work, and fails with what the work throws.</returns>
    public Task InvokeAsync(Action<UiWindow> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return RunAsync(
            "run work on the window's thread",
            _ =>
            {
                work(Window);
                return UiOutcome.Acted;
            },
            cancellationToken);
    }

    /// <summary>Runs work on the window's thread and gives back its result, such as a value read from a view model or a control.</summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="work">The work, given the window of controls.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The result, once the window has come to rest after the work.</returns>
    public Task<TResult> InvokeAsync<TResult>(Func<UiWindow, TResult> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return RunAsync(
            "run work on the window's thread",
            (UiStepMemo _, out TResult result) =>
            {
                result = work(Window);
                return UiOutcome.Acted;
            },
            cancellationToken);
    }

    /// <summary>Waits until the window is at rest: posted work has run, and the layout and the frame are up to date.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window is at rest.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task WaitForRestAsync(CancellationToken cancellationToken) => RunAsync("see the window at rest", static _ => UiOutcome.Done, cancellationToken);

    /// <summary>Writes the elements a screen reader is told of as an indented outline, to read in a failed test or compare with one kept.</summary>
    /// <param name="cancellationToken">Cancels the wait for the window to come to rest.</param>
    /// <returns>The outline.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<string> DescribeAsync(CancellationToken cancellationToken) => RunAsync(
        "describe the window",
        (UiStepMemo _, out string outline) =>
        {
            outline = UiTreeOutline.Write(Tree);
            return UiOutcome.Done;
        },
        cancellationToken);

    /// <summary>
    /// Copies the frame the window last drew. <see cref="ClipboardPictures.ToPng"/> makes a PNG file of it. A real window must draw
    /// on the CPU for this: open it with <c>RenderBackendPreference.Cpu</c>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait for the window to come to rest.</param>
    /// <returns>The picture, as RGBA. The task fails with <see cref="NotSupportedException"/> when the window draws on a GPU.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<ClipboardImage> ScreenshotAsync(CancellationToken cancellationToken) => RunAsync(
        "take a picture of the window",
        (UiStepMemo _, out ClipboardImage picture) =>
        {
            picture = UiPictures.Capture(Platform.Backend);
            return UiOutcome.Done;
        },
        cancellationToken);

    /// <summary>Closes the window, fails the steps still waiting and ends the window's thread.</summary>
    /// <returns>A task that ends when the thread has ended.</returns>
    public async ValueTask DisposeAsync()
    {
        Volatile.Write(ref _closing, 1);
        Platform.Wake();
        await _closed.Task.ConfigureAwait(false);
    }

    /// <summary>Works out the logical length to ask a real window for, to get a length in device pixels.</summary>
    /// <param name="pixels">The length in device pixels.</param>
    /// <param name="scale">The device pixels per logical pixel.</param>
    /// <returns>The logical length, at least 1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int LogicalLength(int pixels, double scale) => Math.Max(1, (int)Math.Round(pixels / scale));

    /// <summary>Says what keeps a window from rest.</summary>
    /// <param name="waiting">How many pieces of work posted to the window's thread wait.</param>
    /// <param name="needsLayout">Whether the controls wait to be laid out.</param>
    /// <param name="awaitsFrame">Whether a frame was asked for and not drawn, by something that does not keep moving.</param>
    /// <returns>The reason, or <see langword="null"/> at rest.</returns>
    internal static string? UnrestOf(int waiting, bool needsLayout, bool awaitsFrame)
    {
        if (waiting != 0)
        {
            return "work posted to the window's thread is waiting";
        }

        if (needsLayout)
        {
            return "the controls are waiting to be laid out";
        }

        return awaitsFrame ? "the system has not drawn the frame the window asked for" : null;
    }

    /// <summary>Writes the message of a step that ran out of time.</summary>
    /// <param name="timeout">How long the step waited.</param>
    /// <param name="what">What the step does.</param>
    /// <param name="reason">Why the last try did not go ahead.</param>
    /// <param name="unrest">What keeps the window from rest, or <see langword="null"/> at rest.</param>
    /// <returns>The message.</returns>
    internal static string TimeoutMessage(TimeSpan timeout, string what, string reason, string? unrest) => unrest is null
        ? $"Timed out after {timeout.TotalMilliseconds:0} ms waiting to {what}: {reason}."
        : $"Timed out after {timeout.TotalMilliseconds:0} ms waiting to {what}: {reason}; {unrest}.";

    /// <summary>Has the window's thread try a step each time the window comes to rest, until the step ends or the page's timeout passes.</summary>
    /// <param name="what">What the step does, for a message.</param>
    /// <param name="attempt">One try of the step.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    /// <returns>A task that ends with the step.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task RunAsync(string what, Func<UiStepMemo, UiOutcome> attempt, CancellationToken cancellationToken) =>
        RunAsync(what, attempt, Options.Timeout, cancellationToken);

    /// <summary>Has the window's thread try a step each time the window comes to rest, until the step ends.</summary>
    /// <param name="what">What the step does, for a message.</param>
    /// <param name="attempt">One try of the step.</param>
    /// <param name="timeout">The longest the step waits.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    /// <returns>A task that ends with the step.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task RunAsync(string what, Func<UiStepMemo, UiOutcome> attempt, TimeSpan timeout, CancellationToken cancellationToken) => RunAsync(
        what,
        (UiStepMemo memo, out bool done) =>
        {
            done = true;
            return attempt(memo);
        },
        timeout,
        cancellationToken);

    /// <summary>Has the window's thread try a step each time the window comes to rest, until the step ends or the page's timeout passes.</summary>
    /// <typeparam name="TResult">The type of what the step gives back.</typeparam>
    /// <param name="what">What the step does, for a message.</param>
    /// <param name="attempt">One try of the step.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    /// <returns>A task that ends with what the step gives back.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<TResult> RunAsync<TResult>(string what, UiAttempt<TResult> attempt, CancellationToken cancellationToken) =>
        RunAsync(what, attempt, Options.Timeout, cancellationToken);

    /// <summary>Has the window's thread try a step each time the window comes to rest, until the step ends.</summary>
    /// <typeparam name="TResult">The type of what the step gives back.</typeparam>
    /// <param name="what">What the step does, for a message.</param>
    /// <param name="attempt">One try of the step.</param>
    /// <param name="timeout">The longest the step waits.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    /// <returns>A task that ends with what the step gives back.</returns>
    internal Task<TResult> RunAsync<TResult>(string what, UiAttempt<TResult> attempt, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<TResult>(cancellationToken);
        }

        var step = new UiStep<TResult>(this, what, attempt, timeout, new(TaskCreationOptions.RunContinuationsAsynchronously), cancellationToken);
        _ = Window.Context.Sequencer.Schedule((IUiStep)step, _accept);

        // A step posted as the thread ends is run by nothing, so it is failed here; one the thread did take is failed only once.
        if (Volatile.Read(ref _ended) != 0)
        {
            step.Fail(ClosedFailure());
        }

        return step.Task;
    }

    /// <summary>Finds the elements a locator names now.</summary>
    /// <param name="locator">The locator.</param>
    /// <returns>The elements, in a list the next search fills again.</returns>
    internal List<AccessibleNode> Find(UiLocator locator)
    {
        UiTreeSearch.Find(Tree, locator, Scratch);
        return Scratch.Found;
    }

    /// <summary>Makes the headless window of a page and the window in front of it.</summary>
    /// <param name="options">How the window opens.</param>
    /// <returns>The windows.</returns>
    private static UiPageWindows MakeHeadless(UiPageOptions options)
    {
        var headless = new HeadlessWindow(options.Width, options.Height, options.Scale) { Traits = options.Traits ?? HeadlessWindow.DefaultTraits };
        return new(new(headless), headless);
    }

    /// <summary>Starts a thread that opens a page's window and pumps it.</summary>
    /// <param name="opening">How the window is made and the controls attached.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    /// <returns>The page, once its window is open.</returns>
    private static Task<UiPage> StartAsync(UiPageOpening opening, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(opening.Attach, "attach");
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<UiPage>(cancellationToken);
        }

        var launch = new TaskCompletionSource<UiPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(() => Open(opening, launch, cancellationToken)) { IsBackground = true, Name = "HyperPresentation automation" }.Start();
        return launch.Task;
    }

    /// <summary>Drives a page once it is open, then closes it.</summary>
    /// <param name="launch">The page, once its window is open.</param>
    /// <param name="drive">Drives the page.</param>
    /// <param name="cancellationToken">Given to <paramref name="drive"/>.</param>
    /// <returns>A task that ends as <paramref name="drive"/> ended, once the window has closed.</returns>
    private static async Task DriveWhenOpenAsync(Task<UiPage> launch, Func<UiPage, CancellationToken, Task> drive, CancellationToken cancellationToken)
    {
        var page = await launch.ConfigureAwait(false);
        await using (page.ConfigureAwait(false))
        {
            await drive(page, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The body of the window's thread: opens the window, then pumps it until it closes.</summary>
    /// <param name="opening">How the window is made and the controls attached.</param>
    /// <param name="launch">Told the page, or why it did not open.</param>
    /// <param name="cancellationToken">Cancels opening the page.</param>
    private static void Open(UiPageOpening opening, TaskCompletionSource<UiPage> launch, CancellationToken cancellationToken)
    {
        UiPageWindows windows;
        try
        {
            windows = opening.Make();
        }
        catch (Exception failure) when (UiFailures.IsReportable(failure))
        {
            launch.SetException(failure);
            return;
        }

        var platform = windows.Platform;
        UiWindow window;
        try
        {
            window = opening.Attach(platform);
        }
        catch (Exception failure) when (UiFailures.IsReportable(failure))
        {
            platform.Dispose();
            launch.SetException(failure);
            return;
        }

        if (!ReferenceEquals(window.Platform, platform))
        {
            window.Dispose();
            platform.Dispose();
            launch.SetException(new InvalidOperationException("The controls must be attached to the window the page gives."));
            return;
        }

        var page = new UiPage(platform, windows.Headless, window, opening.Options);
        SynchronizationContext.SetSynchronizationContext(window.Context);

        // Opening is the page's first step: it ends once the window has drawn its first frame and is at rest.
        page._steps.Add(new UiStep<UiPage>(page, "open the window", page.Opened, opening.Options.Timeout, launch, cancellationToken));
        page.Pump(launch.Task);
    }

    /// <summary>Pumps the window and tries the waiting steps after each pump, until the page or the app closes the window.</summary>
    /// <param name="opening">The task of opening the page; a page that did not open has nobody to close it, so it closes itself.</param>
    private void Pump(Task opening)
    {
        try
        {
            while (Window.IsOpen && Volatile.Read(ref _closing) == 0 && !opening.IsFaulted && !opening.IsCanceled)
            {
                // Headless frames are spaced only while something moves, so a window at rest answers each step at once. The display
                // spaces a real window's frames.
                Headless?.FrameDelay = Window.Host.IsAnimating ? Options.FrameDelay : TimeSpan.Zero;
                Window.Pump(_steps.Count > 0 ? BusyPumpMilliseconds : IdlePumpMilliseconds);
                RunSteps();
            }
        }
        catch (Exception failure) when (UiFailures.IsReportable(failure))
        {
            // Work the app posted to the window's thread failed; the steps waiting are told why the window is gone.
            _failure = failure;
        }

        End();
    }

    /// <summary>The try of the step that opens the page, which only needs the window at rest.</summary>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="page">This page.</param>
    /// <returns><see cref="UiOutcome.Done"/>.</returns>
    private UiOutcome Opened(UiStepMemo memo, out UiPage page)
    {
        page = this;
        return UiOutcome.Done;
    }

    /// <summary>Tries each waiting step, in the order they were asked for, and forgets those that ended.</summary>
    private void RunSteps()
    {
        for (var i = 0; i < _steps.Count;)
        {
            if (_steps[i].Run())
            {
                _steps.RemoveAt(i);
            }
            else
            {
                i++;
            }
        }
    }

    /// <summary>Fails the steps still waiting, closes the window and tells whoever waits for the page to close.</summary>
    private void End()
    {
        // The work waiting runs before the end is told, so a step failed by the thread that posted it has the reason the page
        // closed. A step posted between the two is taken by the second run.
        RunPostedWork();
        Volatile.Write(ref _ended, 1);
        RunPostedWork();

        var closed = ClosedFailure();
        foreach (var step in _steps)
        {
            step.Fail(closed);
        }

        _steps.Clear();
        Window.Dispose();
        Platform.Dispose();
        _ = _closed.TrySetResult(true);
    }

    /// <summary>Makes the failure of a step asked of a page that has closed.</summary>
    /// <returns>The failure.</returns>
    private InvalidOperationException ClosedFailure() => new("The page is closed.", _failure);

    /// <summary>Runs the work posted to the window's thread as the page ends, which takes in the steps still in the queue.</summary>
    private void RunPostedWork()
    {
        try
        {
            _ = Window.Context.Drain();
        }
        catch (Exception failure) when (UiFailures.IsReportable(failure))
        {
            // The app's own posted work failed as the window closed; the first failure is the one reported.
            _failure ??= failure;
        }
    }
}
