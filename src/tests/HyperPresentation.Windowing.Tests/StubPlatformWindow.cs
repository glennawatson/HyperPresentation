// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window that implements only what the interface requires, so the interface's default members can be called, and that notes when it is disposed.</summary>
internal sealed class StubPlatformWindow : IPlatformWindow
{
    /// <summary>The default scale.</summary>
    private const double UnitScale = 1;

    /// <summary>Gets the names of the required members called, in order.</summary>
    private readonly List<string> _calls = [];

    /// <inheritdoc/>
    public SurfaceSize ClientSize => default;

    /// <inheritdoc/>
    public ScreenPoint ScreenOrigin => default;

    /// <inheritdoc/>
    public long NativeHandle => 0;

    /// <inheritdoc/>
    public double Scale => UnitScale;

    /// <inheritdoc/>
    public PlatformTraits Traits { get; } = new(InputConventions.Gnome, RenderBackendKind.Cpu);

    /// <inheritdoc/>
    public IRenderBackend Backend => null!;

    /// <inheritdoc/>
    public IAccessibilityBridge Accessibility => null!;

    /// <inheritdoc/>
    public IObservable<RxVoid> Exposed { get; } = Signal.Never<RxVoid>();

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Resized { get; } = Signal.Never<SurfaceSize>();

    /// <inheritdoc/>
    public IObservable<RxVoid> CloseRequested { get; } = Signal.Never<RxVoid>();

    /// <inheritdoc/>
    public IObservable<WindowStates> StateChanged { get; } = Signal.Never<WindowStates>();

    /// <inheritdoc/>
    public IObservable<SurfaceSize> Reconnected { get; } = Signal.Never<SurfaceSize>();

    /// <inheritdoc/>
    public IObservable<RxVoid> DisplaysChanged { get; } = Signal.Never<RxVoid>();

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyDown { get; } = Signal.Never<KeyInput>();

    /// <inheritdoc/>
    public IObservable<KeyInput> KeyUp { get; } = Signal.Never<KeyInput>();

    /// <inheritdoc/>
    public IObservable<TypedCharacter> TextInput { get; } = Signal.Never<TypedCharacter>();

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerDown { get; } = Signal.Never<PointerInput>();

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerUp { get; } = Signal.Never<PointerInput>();

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerMoved { get; } = Signal.Never<PointerInput>();

    /// <inheritdoc/>
    public IObservable<PointerInput> PointerCancelled { get; } = Signal.Never<PointerInput>();

    /// <inheritdoc/>
    public IObservable<RxVoid> PointerLeft { get; } = Signal.Never<RxVoid>();

    /// <inheritdoc/>
    public IObservable<ScrollInput> Scrolled { get; } = Signal.Never<ScrollInput>();

    /// <inheritdoc/>
    public IObservable<SurroundingDeletion> SurroundingDeleted { get; } = Signal.Never<SurroundingDeletion>();

    /// <inheritdoc/>
    public IObservable<SurroundingSelection> SurroundingSelected { get; } = Signal.Never<SurroundingSelection>();

    /// <summary>Gets the text cursor places given.</summary>
    internal List<TextInputArea> Areas { get; } = [];

    /// <summary>Gets a value indicating whether the window was disposed.</summary>
    internal bool Disposed { get; private set; }

    /// <summary>Gets the number of members called that the interface requires.</summary>
    internal int RequiredCalls => _calls.Count;

    /// <inheritdoc/>
    public void SetTitle(string title) => _calls.Add(nameof(SetTitle));

    /// <inheritdoc/>
    public void SetFullScreen(bool on) => _calls.Add(nameof(SetFullScreen));

    /// <inheritdoc/>
    public void SetCursor(PointerCursor cursor) => _calls.Add(nameof(SetCursor));

    /// <inheritdoc/>
    public void SetClipboardText(string text) => _calls.Add(nameof(SetClipboardText));

    /// <inheritdoc/>
    public string? GetClipboardText() => null;

    /// <inheritdoc/>
    public void SetTextInputArea(in TextInputArea area) => Areas.Add(area);

    /// <inheritdoc/>
    public void RequestFrame() => _calls.Add(nameof(RequestFrame));

    /// <inheritdoc/>
    public void Wake() => _calls.Add(nameof(Wake));

    /// <inheritdoc/>
    public void PumpEvents(int timeoutMilliseconds) => _calls.Add(nameof(PumpEvents));

    /// <inheritdoc/>
    public void Show() => _calls.Add(nameof(Show));

    /// <inheritdoc/>
    public void Close() => _calls.Add(nameof(Close));

    /// <inheritdoc/>
    public void Dispose() => Disposed = true;
}
