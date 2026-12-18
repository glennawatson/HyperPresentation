// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Turns the first finger on a touchscreen into the pointer with its main button, as X11 does. Wayland sends touch apart from the pointer,
/// so a window that does not take it cannot be used by touch.
/// </summary>
[DebuggerDisplay("WaylandTouch: finger {_finger}")]
internal sealed class WaylandTouch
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
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="events">Receives the pointer events.</param>
    /// <returns>The serial of a finger going down, which lets the window start a move or a drag; otherwise 0.</returns>
    internal uint Handle(int opcode, ref WaylandMessageReader reader, double scale, uint modifiers, IObserver<WindowEvent> events)
    {
        switch (opcode)
        {
            case Down:
                {
                    return Press(ref reader, scale, modifiers, events);
                }

            case Motion:
                {
                    Move(ref reader, scale, modifiers, events);
                    break;
                }

            case Up:
                {
                    _ = reader.ReadUInt();
                    _ = reader.ReadUInt();
                    Lift(reader.ReadInt(), modifiers, events);
                    break;
                }

            case Cancel:
                {
                    Lift(_finger ?? 0, modifiers, events);
                    break;
                }
        }

        return 0;
    }

    /// <summary>Starts following a finger when none is followed.</summary>
    /// <param name="reader">The event arguments.</param>
    /// <param name="scale">The scale.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="events">Receives the pointer events.</param>
    /// <returns>The serial, or 0 for a second finger.</returns>
    private uint Press(ref WaylandMessageReader reader, double scale, uint modifiers, IObserver<WindowEvent> events)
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
        events.OnNext(new(WindowEventKind.PointerMoved, _x, _y, 0, modifiers));
        events.OnNext(new(WindowEventKind.PointerDown, _x, _y, (uint)PointerButtons.Left, modifiers));
        return serial;
    }

    /// <summary>Moves the pointer with the followed finger.</summary>
    /// <param name="reader">The event arguments.</param>
    /// <param name="scale">The scale.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="events">Receives the pointer events.</param>
    private void Move(ref WaylandMessageReader reader, double scale, uint modifiers, IObserver<WindowEvent> events)
    {
        _ = reader.ReadUInt();
        if (reader.ReadInt() != _finger)
        {
            return;
        }

        _x = (int)Math.Round(reader.ReadFixed() * scale);
        _y = (int)Math.Round(reader.ReadFixed() * scale);
        events.OnNext(new(WindowEventKind.PointerMoved, _x, _y, (uint)PointerButtons.Left, modifiers));
    }

    /// <summary>Lets the button go when the followed finger leaves the screen.</summary>
    /// <param name="finger">The finger that left.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <param name="events">Receives the pointer events.</param>
    private void Lift(int finger, uint modifiers, IObserver<WindowEvent> events)
    {
        if (finger != _finger)
        {
            return;
        }

        _finger = null;
        events.OnNext(new(WindowEventKind.PointerUp, _x, _y, (uint)PointerButtons.Left, modifiers));
        events.OnNext(new(WindowEventKind.PointerLeft, 0, 0, 0, 0));
    }
}
