// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The time a playing video follows: a place in the media that moves with the monotonic clock while it runs. When the video has sound,
/// each write of sound corrects the place to what is being heard, so the pictures stay with the sound; a silent video just keeps the
/// monotonic clock.
/// </summary>
/// <param name="time">The source of the monotonic time.</param>
[DebuggerDisplay("MediaClock: {Position} s, running {IsRunning}")]
public sealed class MediaClock(TimeProvider time)
{
    /// <summary>The seconds the place may differ from the sound before it jumps to it; below this it only moves part of the way.</summary>
    private const double JumpSeconds = 0.05;

    /// <summary>The share of a small difference one correction removes.</summary>
    private const double Gain = 0.25;

    /// <summary>Keeps the place and the moment it was set together.</summary>
    private readonly Lock _gate = new();

    /// <summary>The place in the media, in seconds, at <see cref="_since"/>.</summary>
    private double _seconds;

    /// <summary>The moment <see cref="_seconds"/> was true, while the clock runs.</summary>
    private long _since;

    /// <summary>Whether the place moves with time.</summary>
    private bool _running;

    /// <summary>Gets a value indicating whether the place moves with time.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _running;
            }
        }
    }

    /// <summary>Gets the place in the media in seconds.</summary>
    public double Position
    {
        get
        {
            lock (_gate)
            {
                return Now();
            }
        }
    }

    /// <summary>Stops the clock at a place.</summary>
    /// <param name="seconds">The place in seconds.</param>
    public void Hold(double seconds)
    {
        lock (_gate)
        {
            _seconds = seconds;
            _running = false;
        }
    }

    /// <summary>Stops the clock where it is.</summary>
    public void Pause()
    {
        lock (_gate)
        {
            _seconds = Now();
            _running = false;
        }
    }

    /// <summary>Starts the clock from where it was held, unless it already runs.</summary>
    /// <returns><see langword="true"/> when this call started it.</returns>
    public bool Start()
    {
        lock (_gate)
        {
            if (_running)
            {
                return false;
            }

            _since = time.GetTimestamp();
            _running = true;
            return true;
        }
    }

    /// <summary>Moves a running clock toward what the listener hears.</summary>
    /// <param name="heard">The place in the media of the sound being heard, in seconds.</param>
    public void Correct(double heard)
    {
        lock (_gate)
        {
            if (!_running)
            {
                return;
            }

            var now = Now();
            var difference = heard - now;
            _seconds = now + (Math.Abs(difference) > JumpSeconds ? difference : difference * Gain);
            _since = time.GetTimestamp();
        }
    }

    /// <summary>Gets the place now; the caller holds the gate.</summary>
    /// <returns>The place in seconds.</returns>
    private double Now() => _running ? _seconds + time.GetElapsedTime(_since).TotalSeconds : _seconds;
}
