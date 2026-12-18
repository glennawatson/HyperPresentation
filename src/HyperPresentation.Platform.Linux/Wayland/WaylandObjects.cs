// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>The object ids of one window's protocol objects. An id of zero means the object does not exist yet.</summary>
[System.Diagnostics.DebuggerDisplay("WaylandObjects: surface {Surface}, toplevel {Toplevel}")]
public sealed class WaylandObjects
{
    /// <summary>Gets or sets the wl_registry id.</summary>
    public uint Registry { get; set; }

    /// <summary>Gets or sets the sync wl_callback id.</summary>
    public uint Callback { get; set; }

    /// <summary>Gets or sets the wl_compositor id.</summary>
    public uint Compositor { get; set; }

    /// <summary>Gets or sets the wl_shm id.</summary>
    public uint Shm { get; set; }

    /// <summary>Gets or sets the xdg_wm_base id.</summary>
    public uint WmBase { get; set; }

    /// <summary>Gets or sets the wl_seat id.</summary>
    public uint Seat { get; set; }

    /// <summary>Gets or sets the wl_surface id.</summary>
    public uint Surface { get; set; }

    /// <summary>Gets or sets the xdg_surface id.</summary>
    public uint XdgSurface { get; set; }

    /// <summary>Gets or sets the zxdg_toplevel_decoration_v1 id, 0 when the compositor was not asked to draw the frame.</summary>
    public uint Decoration { get; set; }

    /// <summary>Gets or sets the xdg_toplevel id.</summary>
    public uint Toplevel { get; set; }

    /// <summary>Gets or sets the wl_pointer id.</summary>
    public uint Pointer { get; set; }

    /// <summary>Gets or sets the wp_cursor_shape_manager_v1 id, 0 when the compositor cannot set pointer shapes by name.</summary>
    public uint CursorShapes { get; set; }

    /// <summary>Gets or sets the wp_cursor_shape_device_v1 id of the pointer, 0 until there is a pointer and a manager.</summary>
    public uint CursorDevice { get; set; }

    /// <summary>Gets or sets the wl_touch id, 0 until the seat has a touchscreen.</summary>
    public uint Touch { get; set; }

    /// <summary>Gets or sets the wl_keyboard id.</summary>
    public uint Keyboard { get; set; }

    /// <summary>Gets or sets the wl_output id, 0 when the compositor offers no display that reports a scale.</summary>
    public uint Output { get; set; }

    /// <summary>Gets or sets the wp_fractional_scale_v1 id of the surface, 0 when the compositor only reports whole-number scales.</summary>
    public uint FractionalScale { get; set; }

    /// <summary>Gets or sets the wp_viewport id of the surface, 0 when the surface is shown at its buffer's size.</summary>
    public uint Viewport { get; set; }
}
