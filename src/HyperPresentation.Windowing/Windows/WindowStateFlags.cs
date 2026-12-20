// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>Puts <see cref="WindowStates"/> together from what a window reports.</summary>
public static class WindowStateFlags
{
    /// <summary>Puts the states together.</summary>
    /// <param name="maximized">Whether the window is maximised.</param>
    /// <param name="fullScreen">Whether the window fills the screen.</param>
    /// <param name="active">Whether the window is the active one.</param>
    /// <returns>The states.</returns>
    public static WindowStates Of(bool maximized, bool fullScreen, bool active) =>
        (maximized ? WindowStates.Maximized : WindowStates.None)
        | (fullScreen ? WindowStates.FullScreen : WindowStates.None)
        | (active ? WindowStates.Active : WindowStates.None);

    /// <summary>Puts the states together, including whether the window can be seen.</summary>
    /// <param name="maximized">Whether the window is maximised.</param>
    /// <param name="fullScreen">Whether the window fills the screen.</param>
    /// <param name="active">Whether the window is the active one.</param>
    /// <param name="hidden">Whether the window cannot be seen.</param>
    /// <returns>The states.</returns>
    public static WindowStates Of(bool maximized, bool fullScreen, bool active, bool hidden) =>
        Of(maximized, fullScreen, active) | (hidden ? WindowStates.Hidden : WindowStates.None);
}
