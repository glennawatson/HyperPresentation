// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>The states a platform window can be in at the same time.</summary>
[Flags]
public enum WindowStates
{
    /// <summary>The window is in none of the states.</summary>
    None = 0,

    /// <summary>The window is maximised: as big as the screen allows while keeping its frame.</summary>
    Maximized = 1 << 0,

    /// <summary>The window fills the screen with nothing round it.</summary>
    FullScreen = 1 << 1,

    /// <summary>The window is the one the user is working in, which gets the keyboard.</summary>
    Active = 1 << 2,

    /// <summary>The window cannot be seen: it is minimised, or the system says it is not being shown.</summary>
    Hidden = 1 << 3,
}
