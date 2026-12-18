// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Follows the pointer buttons held on a window, so that a drag survives the window being rebuilt. The server delivers the rest of
/// a press only to the window it began on, so a rebuilt window takes the pointer itself while the button is still held. When the
/// button was let go while the window was gone, where it was let go is unknown, so nothing is dropped or clicked: the app is told
/// the press was cancelled.
/// </summary>
[DebuggerDisplay("X11Press: {_held}")]
internal sealed class X11Press
{
    /// <summary>The buttons the app knows to be held.</summary>
    private PointerButtons _held;

    /// <summary>Where the pointer was last seen across the window.</summary>
    private int _x;

    /// <summary>Where the pointer was last seen down the window.</summary>
    private int _y;

    /// <summary>Whether the window was rebuilt during the press, which is taken up again when the new window shows.</summary>
    private bool _lost;

    /// <summary>The data a drag to other windows carried when the window was rebuilt.</summary>
    private SelectionPayload? _drag;

    /// <summary>Whether this holds the pointer for a resumed press.</summary>
    private bool _grabbed;

    /// <summary>Gets a value indicating whether a press or a drag waits to be taken up again.</summary>
    internal bool IsLost => _lost;

    /// <summary>Follows an event of the window.</summary>
    /// <param name="windowEvent">The event.</param>
    /// <param name="calls">The connection\x27s pointer calls.</param>
    internal void Follow(in WindowEvent windowEvent, X11PressCalls calls)
    {
        if (windowEvent.Kind is not (WindowEventKind.PointerDown or WindowEventKind.PointerUp or WindowEventKind.PointerMoved))
        {
            return;
        }

        _x = windowEvent.X;
        _y = windowEvent.Y;
        if (windowEvent.Kind == WindowEventKind.PointerDown)
        {
            _held |= windowEvent.Buttons;
        }
        else if (windowEvent.Kind == WindowEventKind.PointerUp)
        {
            Release(windowEvent.Buttons, calls);
        }
    }

    /// <summary>Notes that buttons were let go, and lets the pointer go once none is held.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <param name="calls">The connection\x27s pointer calls.</param>
    internal void Release(PointerButtons buttons, X11PressCalls calls)
    {
        _held &= ~buttons;
        if (_held != PointerButtons.None || !_grabbed)
        {
            return;
        }

        _grabbed = false;
        calls.Ungrab();
    }

    /// <summary>Notes that the window is being rebuilt.</summary>
    /// <param name="drag">The data of a drag to other windows that has not been dropped, if one is running.</param>
    internal void Lose(SelectionPayload? drag)
    {
        _grabbed = false;
        _drag = drag ?? _drag;
        _lost = _held != PointerButtons.None || _drag is not null;
    }

    /// <summary>
    /// Takes the press up again on the rebuilt window, once it shows. A drag to other windows starts again while its button is
    /// still held, and the control that began it lets go; any other press keeps the pointer until its button is released.
    /// </summary>
    /// <param name="calls">The new connection\x27s pointer calls.</param>
    /// <param name="events">Receives the events.</param>
    internal void Resume(X11PressCalls calls, IObserver<WindowEvent> events)
    {
        if (!_lost)
        {
            return;
        }

        var drag = _drag;
        var pointer = calls.Query();
        var still = (X11Input.ToHeldButtons(pointer.Mask) & (drag is null ? _held : PointerButtons.Left)) != PointerButtons.None;
        if (drag is null && still && calls.Grab())
        {
            _lost = false;
            _grabbed = true;
            _x = pointer.X;
            _y = pointer.Y;
            events.OnNext(new(WindowEventKind.PointerMoved, _x, _y, (uint)_held, 0));
            return;
        }

        Cancel(events);
        if (drag is null || !still)
        {
            return;
        }

        calls.Drag(drag, pointer.RootX, pointer.RootY);
    }

    /// <summary>Gives the press up: the app is told it was cancelled, if it knew of one.</summary>
    /// <param name="events">Receives the event.</param>
    internal void Cancel(IObserver<WindowEvent> events)
    {
        var held = _held;
        _held = PointerButtons.None;
        _drag = null;
        _lost = false;
        if (held == PointerButtons.None)
        {
            return;
        }

        events.OnNext(new(WindowEventKind.PointerCancelled, _x, _y, (uint)held, 0));
    }
}
