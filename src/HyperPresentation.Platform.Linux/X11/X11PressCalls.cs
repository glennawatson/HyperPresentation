// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>What a press needs of a window's connection.</summary>
/// <param name="Query">Asks the server where the pointer is and what is held.</param>
/// <param name="Grab">Takes the pointer for the window; <see langword="false"/> when the server refuses.</param>
/// <param name="Ungrab">Lets the pointer go.</param>
/// <param name="Drag">Starts a drag to other windows at a place on the screen.</param>
[DebuggerDisplay("X11PressCalls")]
internal sealed record X11PressCalls(Func<X11PointerState> Query, Func<bool> Grab, Action Ungrab, Action<SelectionPayload, int, int> Drag)
{
    /// <summary>The pointer motion and button release events a resumed press asks for.</summary>
    private const uint GrabEvents = (1U << 3) | (1U << 6);

    /// <summary>The asynchronous grab mode, which keeps the pointer and keyboard running.</summary>
    private const int GrabModeAsync = 1;

    /// <summary>Makes the calls of a window on a connection.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="drag">The window's outgoing drag.</param>
    /// <returns>The calls.</returns>
    internal static X11PressCalls Of(nint display, nint window, X11OutgoingDrag drag) => new(
        () =>
        {
            var shown = NativeMethods.XQueryPointer(display, window, out _, out _, out var rootX, out var rootY, out var x, out var y, out var mask);
            return X11PointerState.Of(shown, new(rootX, rootY, x, y, mask));
        },
        () => NativeMethods.XGrabPointer(display, window, 0, GrabEvents, GrabModeAsync, GrabModeAsync, 0, 0, 0) == 0,
        () => _ = NativeMethods.XUngrabPointer(display, 0),
        (payload, rootX, rootY) =>
        {
            if (!drag.Start(payload))
            {
                return;
            }

            drag.Move(rootX, rootY);
        });
}
