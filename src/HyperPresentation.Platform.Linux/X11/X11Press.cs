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

    /// <summary>Notes where the pointer moved to.</summary>
    /// <param name="pointer">The pointer.</param>
    internal void Move(in PointerInput pointer)
    {
        _x = pointer.X;
        _y = pointer.Y;
    }

    /// <summary>Notes a button going down.</summary>
    /// <param name="pointer">The pointer.</param>
    internal void Press(in PointerInput pointer)
    {
        Move(in pointer);
        _held |= pointer.Buttons;
    }

    /// <summary>Notes a button coming up.</summary>
    /// <param name="pointer">The pointer.</param>
    /// <param name="calls">The connection's pointer calls.</param>
    internal void Release(in PointerInput pointer, X11PressCalls calls)
    {
        Move(in pointer);
        Release(pointer.Buttons, calls);
    }

    /// <summary>Notes that buttons were let go, and lets the pointer go once none is held.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <param name="calls">The connection's pointer calls.</param>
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
    /// <param name="calls">The new connection's pointer calls.</param>
    /// <param name="moved">Told where the pointer of a press taken up again is.</param>
    /// <param name="cancelled">Told of a press that could not be.</param>
    internal void Resume(X11PressCalls calls, IObserver<PointerInput> moved, IObserver<PointerInput> cancelled)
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
            moved.OnNext(new(_x, _y, _held, KeyModifiers.None));
            return;
        }

        Cancel(cancelled);
        if (drag is null || !still)
        {
            return;
        }

        calls.Drag(drag, pointer.RootX, pointer.RootY);
    }

    /// <summary>Gives the press up: the app is told it was cancelled, if it knew of one.</summary>
    /// <param name="cancelled">Told of the press.</param>
    internal void Cancel(IObserver<PointerInput> cancelled)
    {
        var held = _held;
        _held = PointerButtons.None;
        _drag = null;
        _lost = false;
        if (held == PointerButtons.None)
        {
            return;
        }

        cancelled.OnNext(new(_x, _y, held, KeyModifiers.None));
    }
}
