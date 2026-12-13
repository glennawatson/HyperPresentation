// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>The current video's format and playback origin.</summary>
/// <param name="Codec">The selected video track's codec.</param>
[DebuggerDisplay("VideoClock: {Codec}, {Elapsed.Elapsed}")]
public sealed record VideoClock(MediaCodec Codec)
{
    /// <summary>The timestamp of the first picture.</summary>
    private double _start;

    /// <summary>Gets the monotonic clock that starts with the first picture.</summary>
    public Stopwatch Elapsed { get; } = new();

    /// <summary>Gets a picture's time relative to the first picture, starting the clock on the first call.</summary>
    /// <param name="time">The picture's timestamp in seconds; a picture with no known time is due at once.</param>
    /// <returns>The seconds after the first picture at which this picture is due.</returns>
    public double SecondsFromStart(double time)
    {
        var known = double.IsFinite(time) ? time : _start;
        if (!Elapsed.IsRunning)
        {
            _start = known;
            Elapsed.Start();
        }

        return known - _start;
    }
}
