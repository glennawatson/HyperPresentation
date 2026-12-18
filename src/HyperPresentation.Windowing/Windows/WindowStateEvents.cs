// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Makes and reads the <see cref="WindowEventKind.StateChanged"/> event a platform window reports when its states change.</summary>
public static class WindowStateEvents
{
    /// <summary>Makes the event that says a window is now in some states.</summary>
    /// <param name="states">The states the window is in now.</param>
    /// <returns>The event, which carries the states in its <see cref="WindowEvent.Code"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowEvent Changed(WindowStates states) => new(WindowEventKind.StateChanged, 0, 0, (uint)states, 0);

    /// <summary>Reads the states from a state change event.</summary>
    /// <param name="windowEvent">The event.</param>
    /// <param name="states">Receives the states the window is in now.</param>
    /// <returns><see langword="true"/> when the event is a state change.</returns>
    public static bool TryRead(in WindowEvent windowEvent, out WindowStates states)
    {
        states = windowEvent.Kind == WindowEventKind.StateChanged ? (WindowStates)windowEvent.Code : WindowStates.None;
        return windowEvent.Kind == WindowEventKind.StateChanged;
    }

    /// <summary>Puts the states together from what a window reports.</summary>
    /// <param name="maximized">Whether the window is maximised.</param>
    /// <param name="fullScreen">Whether the window fills the screen.</param>
    /// <param name="active">Whether the window is the active one.</param>
    /// <returns>The states.</returns>
    public static WindowStates Of(bool maximized, bool fullScreen, bool active) =>
        (maximized ? WindowStates.Maximized : WindowStates.None)
        | (fullScreen ? WindowStates.FullScreen : WindowStates.None)
        | (active ? WindowStates.Active : WindowStates.None);

    /// <summary>Puts the states together from what a window reports, including whether it can be seen.</summary>
    /// <param name="maximized">Whether the window is maximised.</param>
    /// <param name="fullScreen">Whether the window fills the screen.</param>
    /// <param name="active">Whether the window is the active one.</param>
    /// <param name="hidden">Whether the window cannot be seen.</param>
    /// <returns>The states.</returns>
    public static WindowStates Of(bool maximized, bool fullScreen, bool active, bool hidden) =>
        Of(maximized, fullScreen, active) | (hidden ? WindowStates.Hidden : WindowStates.None);
}
