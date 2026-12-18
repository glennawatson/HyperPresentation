// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>The application and window elements every screen reader expects above a window's contents.</summary>
public static class AccessibleShell
{
    /// <summary>Makes the application element, whose only child is the window.</summary>
    /// <param name="host">The host of the window's elements.</param>
    /// <param name="id">The application element's number.</param>
    /// <param name="window">The window element's number.</param>
    /// <returns>The application element.</returns>
    public static AccessibleNode Application(ElementHost host, int id, int window)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new(
            id,
            -1,
            AccessibleRole.Application,
            host.Title,
            string.Empty,
            AccessibleStates.Enabled | AccessibleStates.Showing,
            default,
            [window],
            0,
            0,
            0,
            string.Empty,
            [],
            null,
            0);
    }

    /// <summary>Makes the window element, placed where the window is on the screen.</summary>
    /// <param name="host">The host of the window's elements.</param>
    /// <param name="id">The window element's number.</param>
    /// <param name="application">The application element's number.</param>
    /// <param name="children">The numbers of the window's contents and overlays.</param>
    /// <returns>The window element.</returns>
    public static AccessibleNode Window(ElementHost host, int id, int application, int[] children)
    {
        ArgumentNullException.ThrowIfNull(host);
        var platform = host.Platform;
        var origin = platform?.ScreenOrigin ?? default;
        var size = platform?.ClientSize ?? default;
        return new(
            id,
            application,
            AccessibleRole.Window,
            host.Title,
            string.Empty,
            WindowStates(host),
            new(origin.X, origin.Y, size.Width, size.Height),
            children,
            0,
            0,
            0,
            string.Empty,
            [],
            null,
            platform?.NativeHandle ?? 0);
    }

    /// <summary>Gets whether a point is inside some bounds. The right and bottom edges are outside.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <param name="x">The horizontal place.</param>
    /// <param name="y">The vertical place.</param>
    /// <returns><see langword="true"/> when the point is inside.</returns>
    public static bool Covers(in AccessibleBounds bounds, int x, int y) =>
        x >= bounds.X && y >= bounds.Y && x < bounds.X + bounds.Width && y < bounds.Y + bounds.Height;

    /// <summary>Gets the window element's states, which say whether the window has the keyboard.</summary>
    /// <param name="host">The host of the window's elements.</param>
    /// <returns>The states.</returns>
    public static AccessibleStates WindowStates(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var active = host.Platform?.IsActive == true ? AccessibleStates.Active : AccessibleStates.None;
        return AccessibleStates.Enabled | AccessibleStates.Showing | active;
    }

    /// <summary>Moves an element from the window's own coordinates to the screen's.</summary>
    /// <param name="host">The host of the window's elements.</param>
    /// <param name="node">The element, placed within the window.</param>
    /// <returns>The element placed on the screen.</returns>
    public static AccessibleNode? OnScreen(ElementHost host, AccessibleNode? node)
    {
        ArgumentNullException.ThrowIfNull(host);
        var origin = host.Platform?.ScreenOrigin ?? default;
        return node is null || origin == default
            ? node
            : node with { Bounds = new(node.Bounds.X + origin.X, node.Bounds.Y + origin.Y, node.Bounds.Width, node.Bounds.Height) };
    }
}
