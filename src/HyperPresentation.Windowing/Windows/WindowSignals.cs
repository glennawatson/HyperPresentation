// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Windows;

/// <summary>The signals a platform window speaks through, one for each observable of <see cref="IPlatformWindow"/> that every system has.</summary>
[DebuggerDisplay("WindowSignals: ended {Exposed.IsDisposed}")]
public sealed class WindowSignals : IDisposable
{
    /// <summary>Gets the signal of the window needing to be drawn again.</summary>
    public Signal<RxVoid> Exposed { get; } = new();

    /// <summary>Gets the signal of the drawing area's new size.</summary>
    public Signal<SurfaceSize> Resized { get; } = new();

    /// <summary>Gets the signal of the user asking to close the window.</summary>
    public Signal<RxVoid> CloseRequested { get; } = new();

    /// <summary>Gets the signal of the window's new states.</summary>
    public Signal<WindowStates> StateChanged { get; } = new();

    /// <summary>Gets the signal of the window rebuilt on a new connection to its display server.</summary>
    public Signal<SurfaceSize> Reconnected { get; } = new();

    /// <summary>Gets the signal of a display added, removed or rearranged.</summary>
    public Signal<RxVoid> DisplaysChanged { get; } = new();

    /// <summary>Gets the signal of a key going down.</summary>
    public Signal<KeyInput> KeyDown { get; } = new();

    /// <summary>Gets the signal of a key coming up.</summary>
    public Signal<KeyInput> KeyUp { get; } = new();

    /// <summary>Gets the signal of a character typed.</summary>
    public Signal<TypedCharacter> TextInput { get; } = new();

    /// <summary>Gets the signal of a pointer button going down.</summary>
    public Signal<PointerInput> PointerDown { get; } = new();

    /// <summary>Gets the signal of a pointer button coming up.</summary>
    public Signal<PointerInput> PointerUp { get; } = new();

    /// <summary>Gets the signal of a move of the pointer.</summary>
    public Signal<PointerInput> PointerMoved { get; } = new();

    /// <summary>Gets the signal of a press that ended without its button coming up.</summary>
    public Signal<PointerInput> PointerCancelled { get; } = new();

    /// <summary>Gets the signal of the pointer leaving the drawing area.</summary>
    public Signal<RxVoid> PointerLeft { get; } = new();

    /// <summary>Gets the signal of a turn of the wheel or a scroll of a touchpad.</summary>
    public Signal<ScrollInput> Scrolled { get; } = new();

    /// <summary>Gets the signal of the text an input method takes away.</summary>
    public Signal<SurroundingDeletion> SurroundingDeleted { get; } = new();

    /// <summary>Gets the signal of the text an input method selects.</summary>
    public Signal<SurroundingSelection> SurroundingSelected { get; } = new();

    /// <summary>Tells everything that follows the window that it has ended.</summary>
    public void Dispose()
    {
        Exposed.CompleteAndDispose();
        Resized.CompleteAndDispose();
        CloseRequested.CompleteAndDispose();
        StateChanged.CompleteAndDispose();
        Reconnected.CompleteAndDispose();
        DisplaysChanged.CompleteAndDispose();
        KeyDown.CompleteAndDispose();
        KeyUp.CompleteAndDispose();
        TextInput.CompleteAndDispose();
        PointerDown.CompleteAndDispose();
        PointerUp.CompleteAndDispose();
        PointerMoved.CompleteAndDispose();
        PointerCancelled.CompleteAndDispose();
        PointerLeft.CompleteAndDispose();
        Scrolled.CompleteAndDispose();
        SurroundingDeleted.CompleteAndDispose();
        SurroundingSelected.CompleteAndDispose();
    }
}
