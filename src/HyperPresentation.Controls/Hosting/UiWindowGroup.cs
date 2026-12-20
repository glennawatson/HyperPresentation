// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Runs several windows on one thread, as an app with a second window onto the same documents does. The app attaches its first
/// window; views it asks for, such as through a layout's <c>"window": true</c> interaction, open in windows the group makes with
/// the opener it was given. Every window shares one <see cref="WindowSynchronizationContext"/>, so view model work posted from any of
/// them runs on the thread, and a post wakes each window. <see cref="Run"/> reads every window's events until the windows the app
/// attached are closed, then closes the ones the group opened.
/// </summary>
[DebuggerDisplay("UiWindowGroup: {Count} windows")]
public sealed class UiWindowGroup : IWindowOpener, IDisposable
{
    /// <summary>How long one pass of the loop waits for events in all, shared between the windows, so a resting tool tip can show.</summary>
    private const int PumpMilliseconds = 100;

    /// <summary>Opens a platform window for a view the group shows.</summary>
    private readonly Func<AccessibleWindow> _open;

    /// <summary>The windows, the attached ones first in the order they came.</summary>
    private readonly List<GroupWindow> _windows = [];

    /// <summary>The windows one pass of the loop pumps, kept so a pass allocates nothing.</summary>
    private readonly List<UiWindow> _pumping = [];

    /// <summary>Initializes a new instance of the <see cref="UiWindowGroup"/> class.</summary>
    /// <param name="open">Opens a platform window, such as <c>LinuxPlatform.Open</c> with the app's id and render backend.</param>
    /// <param name="options">How the windows the group opens look; a view's layout title replaces the title.</param>
    public UiWindowGroup(Func<AccessibleWindow> open, UiWindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(options);
        _open = open;
        Options = options;
    }

    /// <summary>Gets how the windows the group opens look.</summary>
    public UiWindowOptions Options { get; private set; }

    /// <summary>Gets the context the windows share, or <see langword="null"/> before the first window is attached.</summary>
    public WindowSynchronizationContext? Context { get; private set; }

    /// <summary>Gets the number of windows in the group, open or closed but not yet let go.</summary>
    public int Count => _windows.Count;

    /// <summary>Gets a value indicating whether a window the app attached is still open, which keeps <see cref="Run"/> reading events.</summary>
    public bool IsOpen => _windows.Exists(static window => window.Attached && window.Window.IsOpen);

    /// <summary>
    /// Runs a tree in a window the app made, as <see cref="UiWindow.Attach(IPlatformWindow, IElement, UiWindowOptions, IDisposable)"/>
    /// does, sharing the group's context. Views the tree asks to open in a window of their own open alongside it. The app disposes the
    /// window it attached.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The tree, which must not be in another host.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <param name="owned">What the window disposes with itself, such as the platform window and its bridge.</param>
    /// <returns>The running window.</returns>
    public UiWindow Attach(IPlatformWindow window, IElement content, UiWindowOptions options, IDisposable? owned)
    {
        ArgumentNullException.ThrowIfNull(window);
        Context ??= new(window);
        var ui = UiWindow.Attach(window, content, options, owned, Context);
        ui.Host.Windows = this;
        _windows.Add(new(this, ui, true, new MultipleDisposable(), null));
        return ui;
    }

    /// <inheritdoc/>
    public IObservable<bool> Open(IElement content, IDisposable owned)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(owned);
        return new CreateSignal<bool>(observer => Show(content, owned, observer));
    }

    /// <summary>Changes how every window looks, such as after the app's colours or text size change; each keeps its own title.</summary>
    /// <param name="options">The new options.</param>
    public void Restyle(UiWindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Options = options;
        foreach (var window in _windows)
        {
            window.Window.Restyle(options with { Title = window.Window.Title });
        }
    }

    /// <summary>
    /// Reads every window's events until the windows the app attached are closed, then closes the windows the group opened. A window
    /// the group opened that the user closes is let go, and the signal that opened it ends.
    /// </summary>
    public void Run()
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(Context);
        try
        {
            while (IsOpen)
            {
                PumpOnce();
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
            CloseOpened();
        }
    }

    /// <summary>
    /// Reads the events each open window has queued, the wait shared between them, then lets go of each window the group opened
    /// that the user closed, ending the signal that opened it.
    /// </summary>
    public void PumpOnce()
    {
        _pumping.Clear();
        foreach (var window in _windows)
        {
            if (window.Window.IsOpen)
            {
                _pumping.Add(window.Window);
            }
        }

        var wait = _pumping.Count == 0 ? 0 : Math.Max(1, PumpMilliseconds / _pumping.Count);
        foreach (var window in _pumping)
        {
            // A window closed by an earlier window's events this pass, such as a view that ended, is not read again.
            if (window.IsOpen)
            {
                window.Pump(wait);
            }
        }

        _pumping.Clear();
        LetGoClosed();
    }

    /// <summary>Closes the windows the group opened; the windows the app attached stay with the app.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => CloseOpened();

    /// <summary>Opens a tree in a new window for one subscriber.</summary>
    /// <param name="content">The tree.</param>
    /// <param name="owned">What goes with the window.</param>
    /// <param name="observer">Told when the user closes the window.</param>
    /// <returns>The subscription; disposing it closes the window.</returns>
    private IDisposable Show(IElement content, IDisposable owned, IObserver<bool> observer)
    {
        if (Context is not { } context)
        {
            observer.OnError(new InvalidOperationException("A window group opens windows once the app has attached its first window."));
            return new MultipleDisposable();
        }

        AccessibleWindow opened;
        UiWindow ui;
        try
        {
            opened = _open();
        }
        catch (Exception failure)
        {
            observer.OnError(failure);
            return new MultipleDisposable();
        }

        try
        {
            ui = UiWindow.Attach(opened.Window, content, Options, opened, context);
        }
        catch (Exception failure)
        {
            opened.Dispose();
            observer.OnError(failure);
            return new MultipleDisposable();
        }

        ui.Host.Windows = this;
        var entry = new GroupWindow(this, ui, false, owned, observer);
        _windows.Add(entry);
        return Scope.Create(entry, static window => window.Group.LetGo(window, false));
    }

    /// <summary>Lets go of each window the group opened that the user closed, ending the signal that opened it.</summary>
    private void LetGoClosed()
    {
        for (var i = _windows.Count - 1; i >= 0; i--)
        {
            var window = _windows[i];
            if (!window.Attached && !window.Window.IsOpen)
            {
                LetGo(window, true);
            }
        }
    }

    /// <summary>Closes every window the group opened, ending the signals that opened them.</summary>
    private void CloseOpened()
    {
        for (var i = _windows.Count - 1; i >= 0; i--)
        {
            if (!_windows[i].Attached)
            {
                LetGo(_windows[i], true);
            }
        }
    }

    /// <summary>Closes a window the group opened and lets it go.</summary>
    /// <param name="window">The window.</param>
    /// <param name="tell">Whether to tell its subscriber it closed, which an unsubscribing subscriber is not.</param>
    private void LetGo(GroupWindow window, bool tell)
    {
        if (!_windows.Remove(window))
        {
            return;
        }

        window.Window.Dispose();
        window.Owned.Dispose();
        if (!tell || window.Observer is not { } observer)
        {
            return;
        }

        observer.OnNext(true);
        observer.OnCompleted();
    }

    /// <summary>A window in the group.</summary>
    /// <param name="Group">The group.</param>
    /// <param name="Window">The running window.</param>
    /// <param name="Attached">Whether the app attached it, so the app disposes it; otherwise the group opened it.</param>
    /// <param name="Owned">What goes with a window the group opened, disposed when it closes; nothing for an attached window.</param>
    /// <param name="Observer">The subscriber that opened it, told when the user closes it.</param>
    private sealed record GroupWindow(UiWindowGroup Group, UiWindow Window, bool Attached, IDisposable Owned, IObserver<bool>? Observer);
}
