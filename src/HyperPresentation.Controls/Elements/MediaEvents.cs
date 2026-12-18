// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What the playback worker has to tell the thread that owns the player.</summary>
[Flags]
public enum MediaEvents
{
    /// <summary>No event.</summary>
    None = 0,

    /// <summary>The media was opened and its details are known.</summary>
    Opened = 1 << 0,

    /// <summary>The place in the media moved.</summary>
    Position = 1 << 1,

    /// <summary>The player started or stopped waiting for pictures.</summary>
    Buffering = 1 << 2,

    /// <summary>The media played to its end.</summary>
    Ended = 1 << 3,

    /// <summary>The media could not be opened or played.</summary>
    Failed = 1 << 4,

    /// <summary>The size of the pictures changed.</summary>
    Resized = 1 << 5,
}
