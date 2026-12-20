// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Windows;

/// <summary>
/// The part of a platform window that is the same on every system: an observable for each thing it reports. Derive from it and
/// <see cref="IPlatformWindow"/>, and speak through <see cref="Signals"/>.
/// </summary>
[DebuggerDisplay("ObservableWindow: {Signals}")]
public class ObservableWindow : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ObservableWindow"/> class.</summary>
    protected ObservableWindow()
    {
        // Only the window of a system is made, never this part of one.
    }

    /// <inheritdoc cref="IPlatformWindow.Exposed"/>
    public IObservable<RxVoid> Exposed => Signals.Exposed;

    /// <inheritdoc cref="IPlatformWindow.Resized"/>
    public IObservable<SurfaceSize> Resized => Signals.Resized;

    /// <inheritdoc cref="IPlatformWindow.CloseRequested"/>
    public IObservable<RxVoid> CloseRequested => Signals.CloseRequested;

    /// <inheritdoc cref="IPlatformWindow.StateChanged"/>
    public IObservable<WindowStates> StateChanged => Signals.StateChanged;

    /// <inheritdoc cref="IPlatformWindow.Reconnected"/>
    public IObservable<SurfaceSize> Reconnected => Signals.Reconnected;

    /// <inheritdoc cref="IPlatformWindow.DisplaysChanged"/>
    public IObservable<RxVoid> DisplaysChanged => Signals.DisplaysChanged;

    /// <inheritdoc cref="IPlatformWindow.KeyDown"/>
    public IObservable<KeyInput> KeyDown => Signals.KeyDown;

    /// <inheritdoc cref="IPlatformWindow.KeyUp"/>
    public IObservable<KeyInput> KeyUp => Signals.KeyUp;

    /// <inheritdoc cref="IPlatformWindow.TextInput"/>
    public IObservable<TypedCharacter> TextInput => Signals.TextInput;

    /// <inheritdoc cref="IPlatformWindow.PointerDown"/>
    public IObservable<PointerInput> PointerDown => Signals.PointerDown;

    /// <inheritdoc cref="IPlatformWindow.PointerUp"/>
    public IObservable<PointerInput> PointerUp => Signals.PointerUp;

    /// <inheritdoc cref="IPlatformWindow.PointerMoved"/>
    public IObservable<PointerInput> PointerMoved => Signals.PointerMoved;

    /// <inheritdoc cref="IPlatformWindow.PointerCancelled"/>
    public IObservable<PointerInput> PointerCancelled => Signals.PointerCancelled;

    /// <inheritdoc cref="IPlatformWindow.PointerLeft"/>
    public IObservable<RxVoid> PointerLeft => Signals.PointerLeft;

    /// <inheritdoc cref="IPlatformWindow.Scrolled"/>
    public IObservable<ScrollInput> Scrolled => Signals.Scrolled;

    /// <inheritdoc cref="IPlatformWindow.SurroundingDeleted"/>
    public IObservable<SurroundingDeletion> SurroundingDeleted => Signals.SurroundingDeleted;

    /// <inheritdoc cref="IPlatformWindow.SurroundingSelected"/>
    public IObservable<SurroundingSelection> SurroundingSelected => Signals.SurroundingSelected;

    /// <summary>Gets the signals behind the observables, which end when the window is disposed.</summary>
    protected WindowSignals Signals { get; } = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Ends the signals. A window that overrides it releases its own resources and calls this one.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Signals.Dispose();
        }
    }
}
