// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Repeats a held key. A Wayland compositor sends one press and says how fast a held key repeats, and the program does the repeating.
/// </summary>
[DebuggerDisplay("WaylandKeyRepeat: key {_code}, every {_interval} ms")]
internal sealed class WaylandKeyRepeat
{
    /// <summary>The milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The evdev codes of the keys that do not repeat: the modifiers and the locks.</summary>
    private static readonly HashSet<uint> Modifiers = [29, 42, 54, 56, 58, 69, 70, 97, 100, 125, 126];

    /// <summary>The time between repeats, or 0 when keys do not repeat.</summary>
    private int _interval;

    /// <summary>How long a key is held before it starts to repeat.</summary>
    private int _delay;

    /// <summary>The key that repeats.</summary>
    private uint _code;

    /// <summary>When the next repeat is due.</summary>
    private long _due;

    /// <summary>Whether a key is repeating.</summary>
    private bool _held;

    /// <summary>Takes the compositor's repeat settings.</summary>
    /// <param name="rate">Repeats a second; 0 turns repeating off.</param>
    /// <param name="delay">Milliseconds before the first repeat.</param>
    internal void Configure(int rate, int delay)
    {
        _interval = rate > 0 ? Math.Max(1, MillisecondsPerSecond / rate) : 0;
        _delay = Math.Max(0, delay);
        _held &= _interval > 0;
    }

    /// <summary>Starts repeating a key that was pressed, in place of any key before it.</summary>
    /// <param name="code">The evdev key code.</param>
    /// <param name="now">The time now, in milliseconds.</param>
    internal void Press(uint code, long now)
    {
        if (_interval == 0 || Modifiers.Contains(code))
        {
            return;
        }

        _code = code;
        _due = now + _delay;
        _held = true;
    }

    /// <summary>Stops repeating a key that was let go.</summary>
    /// <param name="code">The evdev key code.</param>
    internal void Release(uint code) => _held &= code != _code;

    /// <summary>Stops repeating, as when the keyboard leaves the window.</summary>
    internal void Stop() => _held = false;

    /// <summary>Shortens a wait for events so that it ends when the next repeat is due.</summary>
    /// <param name="timeout">The wait asked for, in milliseconds; below 0 waits without limit.</param>
    /// <param name="now">The time now, in milliseconds.</param>
    /// <returns>The wait to use.</returns>
    internal int Limit(int timeout, long now)
    {
        if (!_held)
        {
            return timeout;
        }

        var left = (int)Math.Clamp(_due - now, 0, int.MaxValue);
        return timeout < 0 ? left : Math.Min(timeout, left);
    }

    /// <summary>Takes the repeat that is due. A program that was busy gets one repeat, not all it missed.</summary>
    /// <param name="now">The time now, in milliseconds.</param>
    /// <param name="code">The evdev key code to repeat.</param>
    /// <returns><see langword="true"/> when a repeat was due.</returns>
    internal bool TryTake(long now, out uint code)
    {
        code = _code;
        if (!_held || now < _due)
        {
            return false;
        }

        _due = now + _interval;
        return true;
    }
}
