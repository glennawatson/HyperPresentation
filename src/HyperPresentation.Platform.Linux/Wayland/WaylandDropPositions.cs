// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Turns the place a <c>wl_data_device</c> drag reports into the window's drop position.</summary>
public static class WaylandDropPositions
{
    /// <summary>Turns a place in the surface's logical units into a position in device pixels.</summary>
    /// <param name="x">The left place, as <c>wl_data_device.enter</c> or <c>wl_data_device.motion</c> gives it, in surface coordinates.</param>
    /// <param name="y">The top place, in surface coordinates.</param>
    /// <param name="scale">The device pixels of one logical unit.</param>
    /// <returns>The position, rounded to whole pixels.</returns>
    public static DropPosition Of(double x, double y, double scale) =>
        new((int)Math.Round(x * scale), (int)Math.Round(y * scale));
}
