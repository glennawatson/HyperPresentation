// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Turns the first finger on a touchscreen into the pointer with its main button, as X11 does. Wayland sends touch apart from the pointer,
/// so a window that does not take it cannot be used by touch.
/// </summary>
/// <param name="moved">Told where the finger moves.</param>
/// <param name="pressed">Told when the finger touches.</param>
/// <param name="released">Told when the finger lifts.</param>
/// <param name="left">Told that nothing points at the window once the finger has lifted.</param>
[DebuggerDisplay("WaylandTouch: finger {_finger}")]
internal sealed class WaylandTouch(IObserver<PointerInput> moved, IObserver<PointerInput> pressed, IObserver<PointerInput> released, IObserver<RxVoid> left)
{
    /// <summary>The wl_touch.down event.</summary>
    private const int Down = 0;

    /// <summary>The wl_touch.up event.</summary>
    private const int Up = 1;

    /// <summary>The wl_touch.motion event.</summary>
    private const int Motion = 2;

    /// <summary>The wl_touch.cancel event.</summary>
    private const int Cancel = 4;

    /// <summary>The finger being followed, or <see langword="null"/> when none touches.</summary>
    private int? _finger;

    /// <summary>Where the finger is, in device pixels.</summary>
    private int _x;

    /// <summary>Where the finger is, in device pixels.</summary>
    private int _y;

    /// <summary>Handles one touch event.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    /// <param name="scale">Device pixels for each of the compositor's units.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>The serial of a finger going down, which lets the window start a move or a drag; otherwise 0.</returns>
    internal uint Handle(int opcode, ref WaylandMessageReader reader, double scale, KeyModifiers held)
    {
        switch (opcode)
        {
            case Down:
                {
                    return Press(ref reader, scale, held);
                }

            case Motion:
                {
                    Move(ref reader, scale, held);
                    break;
                }

            case Up:
                {
                    _ = reader.ReadUInt();
                    _ = reader.ReadUInt();
                    Lift(reader.ReadInt(), held);
                    break;
                }

            case Cancel:
                {
                    Lift(_finger ?? 0, held);
                    break;
                }
        }

        return 0;
    }

    /// <summary>Starts following a finger when none is followed.</summary>
    /// <param name="reader">The event arguments.</param>
    /// <param name="scale">The scale.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>The serial, or 0 for a second finger.</returns>
    private uint Press(ref WaylandMessageReader reader, double scale, KeyModifiers held)
    {
        var serial = reader.ReadUInt();
        _ = reader.ReadUInt();
        _ = reader.ReadUInt();
        var finger = reader.ReadInt();
        if (_finger is not null)
        {
            return 0;
        }

        _finger = finger;
        _x = (int)Math.Round(reader.ReadFixed() * scale);
        _y = (int)Math.Round(reader.ReadFixed() * scale);
        moved.OnNext(new(_x, _y, PointerButtons.None, held));
        pressed.OnNext(new(_x, _y, PointerButtons.Left, held));
        return serial;
    }

    /// <summary>Moves the pointer with the followed finger.</summary>
    /// <param name="reader">The event arguments.</param>
    /// <param name="scale">The scale.</param>
    /// <param name="held">The modifiers.</param>
    private void Move(ref WaylandMessageReader reader, double scale, KeyModifiers held)
    {
        _ = reader.ReadUInt();
        if (reader.ReadInt() != _finger)
        {
            return;
        }

        _x = (int)Math.Round(reader.ReadFixed() * scale);
        _y = (int)Math.Round(reader.ReadFixed() * scale);
        moved.OnNext(new(_x, _y, PointerButtons.Left, held));
    }

    /// <summary>Lets the button go when the followed finger leaves the screen.</summary>
    /// <param name="finger">The finger that left.</param>
    /// <param name="held">The modifiers.</param>
    private void Lift(int finger, KeyModifiers held)
    {
        if (finger != _finger)
        {
            return;
        }

        _finger = null;
        released.OnNext(new(_x, _y, PointerButtons.Left, held));
        left.OnNext(default);
    }
}
