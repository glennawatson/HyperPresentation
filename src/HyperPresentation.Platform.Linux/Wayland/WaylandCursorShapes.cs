// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Names the app's pointer shapes in the cursor shape protocol, wp_cursor_shape_device_v1, so the compositor draws each from its
/// own cursor theme and the app loads none.
/// </summary>
public static class WaylandCursorShapes
{
    /// <summary>The wp_cursor_shape_manager_v1.get_pointer request.</summary>
    public static readonly int ManagerGetPointer = 1;

    /// <summary>The wp_cursor_shape_device_v1.set_shape request.</summary>
    public static readonly int DeviceSetShape = 1;

    /// <summary>The interface name of the global that sets pointer shapes by name; constant for the registry's <see langword="case"/> labels.</summary>
    /// <remarks>Internal: a case label needs a constant.</remarks>
    internal const string ManagerInterface = "wp_cursor_shape_manager_v1";

    /// <summary>The shape the compositor shows when the app asks for none: the default arrow.</summary>
    private const uint DefaultShape = 1;

    /// <summary>Gets the protocol's shape numbers, by <see cref="PointerCursor"/> value: default, default, pointer, crosshair, text, move, ew-resize, ns-resize.</summary>
    private static ReadOnlySpan<uint> Shapes => [0x01, 0x01, 0x04, 0x08, 0x09, 0x0D, 0x1A, 0x1B];

    /// <summary>Gets the protocol's shape for an app pointer shape.</summary>
    /// <param name="cursor">The app's shape.</param>
    /// <returns>The protocol's shape number.</returns>
    public static uint ShapeOf(PointerCursor cursor)
    {
        var index = (int)cursor;
        return (uint)index < (uint)Shapes.Length ? Shapes[index] : DefaultShape;
    }
}
