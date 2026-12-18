// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>The settings the user changes while a video plays, which the playback worker reads on its own thread.</summary>
[DebuggerDisplay("MediaControls: gain {Gain}, loop {Loop}")]
public sealed class MediaControls
{
    /// <summary>The gain applied to the sound.</summary>
    private float _gain = 1;

    /// <summary>Whether playback starts again at the end, as 0 or 1.</summary>
    private int _loop;

    /// <summary>Gets the gain applied to the sound: 0 while muted, otherwise the volume.</summary>
    public float Gain => Volatile.Read(ref _gain);

    /// <summary>Gets a value indicating whether playback starts again at the end.</summary>
    public bool Loop => Volatile.Read(ref _loop) != 0;

    /// <summary>Sets the gain.</summary>
    /// <param name="gain">The gain from 0 to 1.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetGain(float gain) => Volatile.Write(ref _gain, gain);

    /// <summary>Sets whether playback starts again at the end.</summary>
    /// <param name="loop">Whether to loop.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetLoop(bool loop) => Volatile.Write(ref _loop, loop ? 1 : 0);
}
