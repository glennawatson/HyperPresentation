// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Tells when one call has run for too many ticks of a clock. Ticks are counted rather than time, so a process that was stopped and
/// started again does not find every call it was in to be overdue.
/// </summary>
/// <param name="ticksAllowed">The ticks a call may run through.</param>
[DebuggerDisplay("X11Stall: call {_call} seen for {_ticks} ticks")]
internal sealed class X11Stall(int ticksAllowed)
{
    /// <summary>The count of the call last seen running.</summary>
    private int _call;

    /// <summary>How many ticks it has been seen for.</summary>
    private int _ticks;

    /// <summary>Looks at the calls once.</summary>
    /// <param name="calls">The count of calls started and ended, odd while one runs.</param>
    /// <returns><see langword="true"/> when the call running has run for more ticks than allowed.</returns>
    internal bool Tick(int calls)
    {
        if ((calls & 1) == 0 || calls != _call)
        {
            _call = calls;
            _ticks = 0;
            return false;
        }

        _ticks++;
        return _ticks > ticksAllowed;
    }
}
