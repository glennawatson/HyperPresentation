// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>What a window message tells an app about the system.</summary>
public enum Win32SystemMessage
{
    /// <summary>The message tells nothing about the system.</summary>
    None = 0,

    /// <summary>A preference may have changed, such as the theme, the language or power saving.</summary>
    Preferences = 1,

    /// <summary>A display was added, removed or changed.</summary>
    Displays = 2,

    /// <summary>The computer is about to sleep or hibernate.</summary>
    Suspending = 3,

    /// <summary>The computer woke again.</summary>
    Resumed = 4,

    /// <summary>The session is asking whether it may end.</summary>
    SessionEnding = 5,
}
