// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation;

/// <summary>
/// A window that code can use as a person does: it stands in front of another window, a headless one or a real one on the desktop,
/// passes everything on, and adds the keys, text and pointer its <c>Send</c> methods are given to the input the window itself reads.
/// Attach the controls to this window, not to the one behind it. It owns the window behind it and disposes it with itself.
/// Everything but <see cref="RequestFrame"/> and <see cref="Wake"/> belongs to the thread that calls <see cref="PumpEvents"/>.
/// </summary>
[DebuggerDisplay("DrivenWindow: {Inner}")]
public sealed partial class DrivenWindow : IPlatformWindow, IAccessibilityBridge
{
    /// <summary>What is disposed with this window: the window behind it, with its bridge when it came with one.</summary>
    private readonly IDisposable _owned;

    /// <summary>Follows the input and the frames of the window behind this one.</summary>
    private readonly IDisposable[] _following;

    /// <summary>One while a frame is asked for and not yet drawn.</summary>
    private int _frameAsked;

    /// <summary>One once the window has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="DrivenWindow"/> class in front of a window.</summary>
    /// <param name="window">The window behind this one, which this one disposes with itself.</param>
    public DrivenWindow(IPlatformWindow window)
        : this(window, window)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrivenWindow"/> class in front of a window a platform opened.</summary>
    /// <param name="opened">The window and its bridge to screen readers, which this one disposes with itself.</param>
    public DrivenWindow(AccessibleWindow opened)
        : this(Opened(opened).Window, opened)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrivenWindow"/> class.</summary>
    /// <param name="window">The window behind this one.</param>
    /// <param name="owned">What is disposed with this window.</param>
    private DrivenWindow(IPlatformWindow window, IDisposable owned)
    {
        ArgumentNullException.ThrowIfNull(window);
        Inner = window;
        _owned = owned;
        _following =
        [
            window.Exposed.SubscribeSafe(_ => Expose()),
            window.CloseRequested.SubscribeSafe(_closeRequested.OnNext),
            window.KeyDown.SubscribeSafe(_keyDown.OnNext),
            window.KeyUp.SubscribeSafe(_keyUp.OnNext),
            window.TextInput.SubscribeSafe(_textInput.OnNext),
            window.PointerDown.SubscribeSafe(_pointerDown.OnNext),
            window.PointerUp.SubscribeSafe(_pointerUp.OnNext),
            window.PointerMoved.SubscribeSafe(_pointerMoved.OnNext),
            window.PointerCancelled.SubscribeSafe(_pointerCancelled.OnNext),
            window.PointerLeft.SubscribeSafe(_pointerLeft.OnNext),
            window.Scrolled.SubscribeSafe(_scrolled.OnNext),
        ];
    }

    /// <summary>Gets the window behind this one.</summary>
    public IPlatformWindow Inner { get; }

    /// <summary>
    /// Gets a value indicating whether a frame is asked for and not yet drawn. A real window that is hidden or minimised may draw
    /// no frame, and so stays waiting for one.
    /// </summary>
    public bool IsFramePending => Volatile.Read(ref _frameAsked) != 0;

    /// <inheritdoc/>
    public SurfaceSize ClientSize => Inner.ClientSize;

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin => Inner.ScreenOrigin;

    /// <inheritdoc/>
    public long NativeHandle => Inner.NativeHandle;

    /// <inheritdoc/>
    public double Scale => Inner.Scale;

    /// <inheritdoc/>
    public PlatformTraits Traits => Inner.Traits;

    /// <inheritdoc/>
    public IRenderBackend Backend => Inner.Backend;

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility => this;

    /// <summary>Gets a value indicating whether the controls keep their tree for readers up to date: always, because the page reads it.</summary>
    public bool IsAssistiveTechnologyActive => true;

    /// <inheritdoc/>
    public ISystemMonitor? SystemMonitor => Inner.SystemMonitor;

    /// <inheritdoc/>
    public bool IsMaximized => Inner.IsMaximized;

    /// <inheritdoc/>
    public bool IsFullScreen => Inner.IsFullScreen;

    /// <inheritdoc/>
    public bool IsActive => Inner.IsActive;

    /// <inheritdoc/>
    public bool HasSystemFrame => Inner.HasSystemFrame;

    /// <inheritdoc/>
    public partial IObservable<RxVoid> Exposed { get; }

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Resized => Inner.Resized;

    /// <inheritdoc/>
    public partial IObservable<RxVoid> CloseRequested { get; }

    /// <inheritdoc/>
    public IObservable<WindowStates> StateChanged => Inner.StateChanged;

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Reconnected => Inner.Reconnected;

    /// <inheritdoc/>
    public IObservable<RxVoid> DisplaysChanged => Inner.DisplaysChanged;

    /// <inheritdoc/>
    public partial IObservable<KeyInput> KeyDown { get; }

    /// <inheritdoc/>
    public partial IObservable<KeyInput> KeyUp { get; }

    /// <inheritdoc/>
    public partial IObservable<TypedCharacter> TextInput { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerDown { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerUp { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerMoved { get; }

    /// <inheritdoc/>
    public partial IObservable<PointerInput> PointerCancelled { get; }

    /// <inheritdoc/>
    public partial IObservable<RxVoid> PointerLeft { get; }

    /// <inheritdoc/>
    public partial IObservable<ScrollInput> Scrolled { get; }

    /// <inheritdoc/>
    public IObservable<SurroundingDeletion> SurroundingDeleted => Inner.SurroundingDeleted;

    /// <inheritdoc/>
    public IObservable<SurroundingSelection> SurroundingSelected => Inner.SurroundingSelected;

    /// <inheritdoc/>
    public IObservable<string[]> FileDrops => Inner.FileDrops;

    /// <inheritdoc/>
    public IObservable<RxVoid>? Turns => Inner.Turns;

    /// <inheritdoc/>
    public IObservable<DroppedFiles> Drops => Inner.Drops;

    /// <inheritdoc/>
    public IObservable<TextComposition> Compositions => Inner.Compositions;

    /// <summary>
    /// Gives this window as a platform's opened window, for code that takes one, such as the <c>Open</c> method of a generated app
    /// class. Whoever takes it may dispose it; the window behind is disposed once.
    /// </summary>
    /// <returns>This window with itself as its bridge to screen readers.</returns>
    public AccessibleWindow ToAccessibleWindow() => new(this, this);

    /// <summary>Presses a key, as the keyboard does.</summary>
    /// <param name="key">The key and the modifiers held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendKeyDown(KeyInput key) => _keyDown.OnNext(key);

    /// <summary>Lets a key go.</summary>
    /// <param name="key">The key and the modifiers held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendKeyUp(KeyInput key) => _keyUp.OnNext(key);

    /// <summary>Types a character.</summary>
    /// <param name="typed">The character and the modifiers held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendText(TypedCharacter typed) => _textInput.OnNext(typed);

    /// <summary>Presses a pointer button.</summary>
    /// <param name="pointer">Where the pointer is and the button.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendPointerDown(PointerInput pointer) => _pointerDown.OnNext(pointer);

    /// <summary>Lets a pointer button go.</summary>
    /// <param name="pointer">Where the pointer is and the button.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendPointerUp(PointerInput pointer) => _pointerUp.OnNext(pointer);

    /// <summary>Moves the pointer.</summary>
    /// <param name="pointer">Where the pointer is and the buttons held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendPointerMove(PointerInput pointer) => _pointerMoved.OnNext(pointer);

    /// <summary>Ends a press without its button coming up.</summary>
    /// <param name="pointer">Where the pointer is and the button.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendPointerCancel(PointerInput pointer) => _pointerCancelled.OnNext(pointer);

    /// <summary>Takes the pointer off the window.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendPointerLeave() => _pointerLeft.OnNext(default);

    /// <summary>Turns the wheel.</summary>
    /// <param name="scroll">How far, and the modifiers held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SendScroll(ScrollInput scroll) => _scrolled.OnNext(scroll);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<string[]>? PickPaths(FilePickerRequest request) => Inner.PickPaths(request);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<MessageResult>? ShowMessage(MessageRequest request) => Inner.ShowMessage(request);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<uint>? PickColor(uint initial) => Inner.PickColor(initial);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTitle(string title) => Inner.SetTitle(title);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetFullScreen(bool on) => Inner.SetFullScreen(on);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Raise() => Inner.Raise();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Raise(string activationToken) => Inner.Raise(activationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetSize(int width, int height) => Inner.SetSize(width, height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetMaximized(bool on) => Inner.SetMaximized(on);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginMove() => Inner.BeginMove();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BeginResize(WindowEdges edges) => Inner.BeginResize(edges);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Minimize() => Inner.Minimize();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AskToClose() => Inner.AskToClose();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetCursor(PointerCursor cursor) => Inner.SetCursor(cursor);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetClipboardText(string text) => Inner.SetClipboardText(text);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetClipboardText() => Inner.GetClipboardText();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTextInputArea(in TextInputArea area) => Inner.SetTextInputArea(in area);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StartTextInput(in TextInputState state) => Inner.StartTextInput(in state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => Inner.StopTextInput();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetClipboardFiles(string[] paths) => Inner.SetClipboardFiles(paths);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string[]? GetClipboardFiles() => Inner.GetClipboardFiles();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetClipboardImage(ClipboardImage image, CancellationToken cancellationToken) => Inner.SetClipboardImage(image, cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ClipboardImage? GetClipboardImage(CancellationToken cancellationToken) => Inner.GetClipboardImage(cancellationToken);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool StartFileDrag(string[] paths) => Inner.StartFileDrag(paths);

    /// <inheritdoc/>
    public void RequestFrame()
    {
        Volatile.Write(ref _frameAsked, 1);
        Inner.RequestFrame();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Wake() => Inner.Wake();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PumpEvents(int timeoutMilliseconds) => Inner.PumpEvents(timeoutMilliseconds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Show() => Inner.Show();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Inner.Close();

    /// <summary>Gives the tree of controls to the screen reader bridge of the window behind this one.</summary>
    /// <param name="tree">The tree.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Attach(IAccessibleTree tree) => Inner.Accessibility.Attach(tree);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        foreach (var following in _following)
        {
            following.Dispose();
        }

        CompleteObservables();
        _owned.Dispose();
    }

    /// <summary>Refuses a missing window.</summary>
    /// <param name="opened">The window a platform opened.</param>
    /// <returns>The same window.</returns>
    private static AccessibleWindow Opened(AccessibleWindow opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        return opened;
    }

    /// <summary>Passes on a frame the window behind this one draws.</summary>
    private void Expose()
    {
        // Cleared before the frame is drawn, so a frame that asks for the next one leaves the window waiting again.
        Volatile.Write(ref _frameAsked, 0);
        _exposed.OnNext(default);
    }
}
