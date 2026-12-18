// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// What is known of one connection to an X server: whether it has been lost, and whether a call waiting on the input method is
/// running or has been given up. The window's thread writes it and the watch reads it.
/// </summary>
/// <param name="wakesWaits">Whether a loss must wake an input method call that waits for an event.</param>
[DebuggerDisplay("X11Link: lost {IsLost}, input method given up {IsInputAbandoned}")]
internal sealed class X11Link(bool wakesWaits)
{
    /// <summary>A step of the thread's count that leaves it odd or even as it was.</summary>
    private const int WholeStep = 2;

    /// <summary>Set once the connection is lost.</summary>
    private int _lost;

    /// <summary>Counts up as input method calls start and end, so it is odd while one runs.</summary>
    private int _inputCalls;

    /// <summary>Set once the input method is given up.</summary>
    private int _abandoned;

    /// <summary>Counts up as the window's thread starts and ends its idle wait, so it is odd while the thread is busy.</summary>
    private int _windowCalls = 1;

    /// <summary>The thread the connection broke on, or 0. Xlib leaves the display locked to it for good.</summary>
    private int _brokenOn;

    /// <summary>Gets a value indicating whether a loss must wake an input method call that waits for an event.</summary>
    internal bool WakesWaits => wakesWaits;

    /// <summary>Gets a value indicating whether the connection is lost.</summary>
    internal bool IsLost => Volatile.Read(ref _lost) != 0;

    /// <summary>Gets a value indicating whether the input method stopped answering and is no longer called.</summary>
    internal bool IsInputAbandoned => Volatile.Read(ref _abandoned) != 0;

    /// <summary>Gets the count of input method calls started and ended.</summary>
    internal int InputCalls => Volatile.Read(ref _inputCalls);

    /// <summary>Gets a count that is odd while the window's thread is busy, and changes each time it makes progress.</summary>
    internal int WindowCalls => Volatile.Read(ref _windowCalls);

    /// <summary>Gets a value indicating whether the calling thread may use the display, which decides whether it can be closed.</summary>
    internal bool CanClose => Volatile.Read(ref _brokenOn) is var broken && (broken == 0 || broken == Environment.CurrentManagedThreadId);

    /// <summary>Records that Xlib found the connection broken, on the thread that found it.</summary>
    internal void Break()
    {
        Volatile.Write(ref _brokenOn, Environment.CurrentManagedThreadId);
        Lose();
    }

    /// <summary>Records that the window's thread has come round again.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Progress() => Interlocked.Add(ref _windowCalls, WholeStep);

    /// <summary>Records that the window's thread starts its idle wait.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Rest() => Interlocked.Increment(ref _windowCalls);

    /// <summary>Records that the idle wait ended.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Resume() => Rest();

    /// <summary>Records that the connection is lost.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Lose() => Volatile.Write(ref _lost, 1);

    /// <summary>Records that the input method is not to be called again.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void AbandonInput() => Volatile.Write(ref _abandoned, 1);

    /// <summary>Marks the start of a call that may wait for the input method.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void EnterInput() => Interlocked.Increment(ref _inputCalls);

    /// <summary>Marks its end.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void LeaveInput() => EnterInput();
}
