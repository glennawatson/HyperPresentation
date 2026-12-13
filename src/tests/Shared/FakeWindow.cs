// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Testing;

/// <summary>A platform window that draws on the CPU backend and takes its events from the test.</summary>
[DebuggerDisplay("FakeWindow: {Title}")]
internal sealed class FakeWindow : IPlatformWindow, IAccessibilityBridge
{
    /// <summary>The events the test raises.</summary>
    private readonly Signal<WindowEvent> _events = new();

    /// <summary>The backend.</summary>
    private CpuRenderBackend _backend = new(static (_, _, _) => { });

    /// <summary>Initializes a new instance of the <see cref="FakeWindow"/> class.</summary>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    internal FakeWindow(int width, int height)
    {
        ClientSize = new(width, height);
        _backend.Resize(ClientSize);
    }

    /// <inheritdoc/>
    public SurfaceSize ClientSize { get; }

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin => default;

    /// <inheritdoc/>
    public long NativeHandle => 0;

    /// <inheritdoc/>
    public double Scale { get; set; } = 1;

    /// <inheritdoc/>
    public IRenderBackend Backend => _backend;

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility => HasBridge ? this : null!;

    /// <inheritdoc/>
    public IObservable<WindowEvent> Events => _events;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive => true;

    /// <summary>Gets or sets a value indicating whether the window has an accessibility bridge.</summary>
    internal bool HasBridge { get; set; } = true;

    /// <summary>Gets the size last asked for with <see cref="SetSize"/>.</summary>
    internal SurfaceSize AskedSize { get; private set; }

    /// <summary>Gets or sets what happens when the event loop is pumped, such as raising events.</summary>
    internal Action? WhenPumped { get; set; }

    /// <summary>Gets the number of times the event loop was pumped.</summary>
    internal int Pumped { get; private set; }

    /// <summary>Gets the number of times a post woke the window's wait for events; the test drives the window, so nothing waits.</summary>
    internal int Woken { get; private set; }

    /// <summary>Gets a value indicating whether the window was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <summary>Gets the CPU backend, to read the frame.</summary>
    internal CpuRenderBackend Cpu => _backend;

    /// <summary>Gets or sets the text on the test window's clipboard.</summary>
    internal string? ClipboardText { get; set; }

    /// <summary>Gets or sets the answer a system message box gives, or <see langword="null"/> for a window with no system message box.</summary>
    internal MessageResult? SystemAnswer { get; set; }

    /// <summary>Gets or sets the colour a system colour chooser gives, or <see langword="null"/> for a window with no system chooser.</summary>
    internal uint? SystemColor { get; set; }

    /// <summary>Gets or sets a value indicating whether the window offers a system file chooser.</summary>
    internal bool HasSystemFilePicker { get; set; }

    /// <summary>Gets the paths a system file chooser returns when <see cref="HasSystemFilePicker"/> is set.</summary>
    internal List<string> SystemPaths { get; } = [];

    /// <summary>Gets the messages shown as system message boxes.</summary>
    internal List<MessageRequest> SystemMessages { get; } = [];

    /// <summary>Gets the requests shown as system file choosers.</summary>
    internal List<FilePickerRequest> SystemFileRequests { get; } = [];

    /// <summary>Gets the title last set.</summary>
    internal string Title { get; private set; } = string.Empty;

    /// <summary>Gets the cursor last set.</summary>
    internal PointerCursor Cursor { get; private set; }

    /// <summary>Gets the number of frames asked for.</summary>
    internal int FramesAsked { get; private set; }

    /// <summary>Gets a value indicating whether the window was shown.</summary>
    internal bool Shown { get; private set; }

    /// <summary>Gets the tree attached for screen readers.</summary>
    internal IAccessibleTree? Tree { get; private set; }

    /// <inheritdoc/>
    public void SetTitle(string title) => Title = title;

    /// <inheritdoc/>
    public void SetFullScreen(bool on)
    {
        // The test window has no screen.
    }

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor) => Cursor = cursor;

    /// <inheritdoc/>
    public void SetClipboardText(string text) => ClipboardText = text;

    /// <inheritdoc/>
    public IObservable<uint>? PickColor(uint initial) => SystemColor is { } color ? Signal.Return(color) : null;

    /// <inheritdoc/>
    public IObservable<string[]>? PickPaths(FilePickerRequest request)
    {
        if (!HasSystemFilePicker)
        {
            return null;
        }

        SystemFileRequests.Add(request);
        return Signal.Return(SystemPaths.ToArray());
    }

    /// <inheritdoc/>
    public IObservable<MessageResult>? ShowMessage(MessageRequest request)
    {
        if (SystemAnswer is not { } answer)
        {
            return null;
        }

        SystemMessages.Add(request);
        return Signal.Return(answer);
    }

    /// <inheritdoc/>
    public string? GetClipboardText() => ClipboardText;

    /// <inheritdoc/>
    public void RequestFrame() => FramesAsked++;

    /// <inheritdoc/>
    public void Wake() => Woken++;

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds)
    {
        Pumped++;
        WhenPumped?.Invoke();
    }

    /// <inheritdoc/>
    public void SetSize(int width, int height) => AskedSize = new(width, height);

    /// <inheritdoc/>
    public void Show() => Shown = true;

    /// <inheritdoc/>
    public void Close() => Raise(new(WindowEventKind.CloseRequested, 0, 0, 0, 0));

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree) => Tree = tree;

    /// <inheritdoc/>
    public void Dispose()
    {
        IsDisposed = true;
        _events.Dispose();
        _backend.Dispose();
    }

    /// <summary>Replaces the backend with a new one, as a fall back from the GPU does.</summary>
    internal void SwapBackend()
    {
        _backend.Dispose();
        _backend = new(static (_, _, _) => { });
        _backend.Resize(ClientSize);
    }

    /// <summary>Raises an event.</summary>
    /// <param name="windowEvent">The event.</param>
    internal void Raise(WindowEvent windowEvent) => _events.OnNext(windowEvent);
}
