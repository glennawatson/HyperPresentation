// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Lets the user type past an input method that takes keys and gives nothing back. The protocol has no sign that tells such a method
/// from one that is composing, so nothing is decided from typing or from time. Escape tells them apart: a method that works cancels what
/// it composes and hands the next Escape back, so several in a row that all vanish come from one that does not.
/// </summary>
[DebuggerDisplay("X11EscapeHatch: open {IsOpen}, {_swallowed} swallowed")]
internal sealed class X11EscapeHatch
{
    /// <summary>The Escape presses in a row that must vanish.</summary>
    internal const int Presses = 3;

    /// <summary>The Escape presses in a row that have vanished.</summary>
    private int _swallowed;

    /// <summary>Gets a value indicating whether keys now go round the input method.</summary>
    internal bool IsOpen => _swallowed >= Presses;

    /// <summary>Takes note of what the input method did with one event.</summary>
    /// <param name="keyPress">Whether the event was a key press.</param>
    /// <param name="escape">Whether it was the Escape key.</param>
    /// <param name="taken">Whether the method kept it.</param>
    /// <param name="answered">Whether the method changed what it shows as composed.</param>
    internal void See(bool keyPress, bool escape, bool taken, bool answered)
    {
        // A press handed back, committed text, which arrives as a press, and a changed composition all show a method at work.
        if (answered || (keyPress && !(taken && escape)))
        {
            _swallowed = 0;
        }
        else if (keyPress)
        {
            _swallowed++;
        }
    }

    /// <summary>Gives the input method the keys again.</summary>
    internal void Close() => _swallowed = 0;
}
