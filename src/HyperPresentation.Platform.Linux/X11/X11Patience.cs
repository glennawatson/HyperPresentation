// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>How long the X server and the input method may take before a window stops waiting for them.</summary>
/// <param name="Interval">The time between the questions asked of the server.</param>
/// <param name="Intervals">The intervals a question or an input method call may take.</param>
internal sealed record X11Patience(TimeSpan Interval, int Intervals)
{
    /// <summary>The seconds between questions.</summary>
    private const int Seconds = 2;

    /// <summary>The intervals allowed, which with the time between them make ten seconds, as for a new connection.</summary>
    private const int Allowed = 5;

    /// <summary>Gets the limits a window uses.</summary>
    internal static X11Patience Standard { get; } = new(TimeSpan.FromSeconds(Seconds), Allowed);
}
