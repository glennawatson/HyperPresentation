// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Asks the window manager to change a state of a window, such as filling the screen, with the message the desktop standards define.</summary>
public static class X11WindowState
{
    /// <summary>The size of an X event in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The event type of a client message.</summary>
    private const int ClientMessage = 33;

    /// <summary>The offset of the window in a client message.</summary>
    private const int WindowOffset = 32;

    /// <summary>The offset of the message type in a client message.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>The offset of the format in a client message.</summary>
    private const int FormatOffset = 48;

    /// <summary>The offset of the first value in a client message.</summary>
    private const int DataOffset = 56;

    /// <summary>The number of bits in each value of the message.</summary>
    private const int ThirtyTwoBits = 32;

    /// <summary>The bytes of each value of the message, which is a C long.</summary>
    private const int ValueSize = 8;

    /// <summary>The wish to be told when a window's structure changes, and to have a say in it. Both bits are what the root window needs to read the message.</summary>
    private const nint StructureMask = (1 << 20) | (1 << 19);

    /// <summary>The action that turns a state off.</summary>
    private const nint Remove = 0;

    /// <summary>The action that turns a state on.</summary>
    private const nint Add = 1;

    /// <summary>The source of the message: an ordinary application.</summary>
    private const nint Application = 1;

    /// <summary>The value after the state atoms, which is the source.</summary>
    private const int SourceIndex = 3;

    /// <summary>The value that holds the state atom.</summary>
    private const int StateIndex = 1;

    /// <summary>The most state atoms read from a window.</summary>
    private const int MostStates = 64;

    /// <summary>Tells whether a window has a state, by reading the states the window manager has put on it.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The atom of <c>_NET_WM_STATE</c>.</param>
    /// <param name="first">The atom of one state.</param>
    /// <param name="second">The atom of another state, which the window must have too.</param>
    /// <returns><see langword="true"/> when the window has both.</returns>
    public static bool HasBoth(nint display, nint window, nint property, nint first, nint second) =>
        X11Property.Read(display, window, property, MostStates, false, 0) is { } states && states.Longs.Contains(first) && states.Longs.Contains(second);

    /// <summary>Reads the maximised and full screen states the window manager has put on a window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms of the states.</param>
    /// <returns>The states the window has, with <see cref="WindowStates.Active"/> never set because the property does not say it.</returns>
    /// <remarks>
    /// Source: the Extended Window Manager Hints specification, <c>_NET_WM_STATE</c> (version 1.5): the window manager keeps the list of state
    /// atoms on the window and tells the client of a change with a PropertyNotify event. Focus comes from FocusIn and FocusOut events.
    /// </remarks>
    public static WindowStates Read(nint display, nint window, in X11StateAtoms atoms)
    {
        if (X11Property.Read(display, window, (nint)atoms.State, MostStates, false, 0) is not { } states)
        {
            return WindowStates.None;
        }

        var maximized = states.Longs.Contains((nint)atoms.MaximizedHorizontal) && states.Longs.Contains((nint)atoms.MaximizedVertical);
        return WindowStateEvents.Of(maximized, states.Longs.Contains((nint)atoms.FullScreen), false, states.Longs.Contains((nint)atoms.Hidden));
    }

    /// <summary>Asks the window manager to make a window the active one and bring it to the front.</summary>
    /// <param name="display">The display.</param>
    /// <param name="root">The root window, which the message is sent to.</param>
    /// <param name="window">The window.</param>
    /// <param name="activeAtom">The atom of <c>_NET_ACTIVE_WINDOW</c>.</param>
    public static void Activate(nint display, nint root, nint window, nint activeAtom)
    {
        Span<byte> message = stackalloc byte[XEventSize];
        message.Clear();
        MemoryMarshal.Write(message, ClientMessage);
        MemoryMarshal.Write(message[WindowOffset..], window);
        MemoryMarshal.Write(message[MessageTypeOffset..], activeAtom);
        MemoryMarshal.Write(message[FormatOffset..], ThirtyTwoBits);
        MemoryMarshal.Write(message[DataOffset..], Application);
        _ = NativeMethods.XSendEvent(display, root, 0, StructureMask, message);
        _ = NativeMethods.XFlush(display);
    }

    /// <summary>Turns a window state on or off.</summary>
    /// <param name="display">The display.</param>
    /// <param name="root">The root window, which the message is sent to.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The atom of <c>_NET_WM_STATE</c>.</param>
    /// <param name="state">The atom of the state, such as <c>_NET_WM_STATE_FULLSCREEN</c>.</param>
    /// <param name="on">Whether the state is turned on.</param>
    public static void Change(nint display, nint root, nint window, nint property, nint state, bool on)
    {
        Span<byte> message = stackalloc byte[XEventSize];
        message.Clear();
        MemoryMarshal.Write(message, ClientMessage);
        MemoryMarshal.Write(message[WindowOffset..], window);
        MemoryMarshal.Write(message[MessageTypeOffset..], property);
        MemoryMarshal.Write(message[FormatOffset..], ThirtyTwoBits);
        MemoryMarshal.Write(message[DataOffset..], on ? Add : Remove);
        MemoryMarshal.Write(message[(DataOffset + (StateIndex * ValueSize))..], state);
        MemoryMarshal.Write(message[(DataOffset + (SourceIndex * ValueSize))..], Application);
        _ = NativeMethods.XSendEvent(display, root, 0, StructureMask, message);
        _ = NativeMethods.XFlush(display);
    }
}
