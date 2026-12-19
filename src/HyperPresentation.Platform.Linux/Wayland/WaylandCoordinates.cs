// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Moves places between the window and its surface, and follows displays.</summary>
internal static class WaylandCoordinates
{
    /// <summary>Converts a rectangle in device pixels to the surface's logical units, which the compositor takes.</summary>
    /// <param name="area">The rectangle in device pixels.</param>
    /// <param name="scale">Device pixels to a logical unit.</param>
    /// <returns>The rectangle on the surface.</returns>
    internal static TextInputArea ToSurface(in TextInputArea area, double scale) =>
        new((int)Math.Round(area.X / scale), (int)Math.Round(area.Y / scale), (int)Math.Round(area.Width / scale), (int)Math.Round(area.Height / scale));

    /// <summary>Handles wl_display events, where an error ends the connection.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    /// <exception cref="IOException">The compositor reported a protocol error.</exception>
    internal static void HandleDisplay(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode != 0)
        {
            return;
        }

        var objectId = reader.ReadUInt();
        var code = reader.ReadUInt();
        throw new IOException($"The Wayland compositor reported error {code} on object {objectId}: {reader.ReadString()}");
    }
}
