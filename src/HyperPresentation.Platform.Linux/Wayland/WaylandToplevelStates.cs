// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Turns the states an <c>xdg_toplevel.configure</c> event lists into <see cref="WindowStates"/>.</summary>
/// <remarks>
/// The values are the <c>xdg_toplevel.state</c> enum of the xdg-shell protocol, stable version 1 (xdg_wm_base version 1):
/// maximized is 1, fullscreen is 2, resizing is 3 and activated is 4. States this layer does not report, such as the tiled ones
/// added in later versions, are ignored.
/// </remarks>
public static class WaylandToplevelStates
{
    /// <summary>The xdg_toplevel state of a maximised window.</summary>
    public static readonly uint Maximized = 1;

    /// <summary>The xdg_toplevel state of a window that fills the output.</summary>
    public static readonly uint FullScreen = 2;

    /// <summary>The xdg_toplevel state of the window that has the keyboard focus.</summary>
    public static readonly uint Activated = 4;

    /// <summary>The state of a window the compositor is not showing, sent from version 6 of <c>xdg_wm_base</c>.</summary>
    public static readonly uint Suspended = 9;

    /// <summary>Adds the state one configure value names to the states read so far.</summary>
    /// <param name="states">The states read so far.</param>
    /// <param name="state">One value of the configure event's state array.</param>
    /// <returns>The states with the one the value names added, or the same states for a value this layer does not report.</returns>
    public static WindowStates Add(WindowStates states, uint state)
    {
        if (state == Maximized)
        {
            return states | WindowStates.Maximized;
        }

        if (state == FullScreen)
        {
            return states | WindowStates.FullScreen;
        }

        if (state == Activated)
        {
            return states | WindowStates.Active;
        }

        return state == Suspended ? states | WindowStates.Hidden : states;
    }
}
