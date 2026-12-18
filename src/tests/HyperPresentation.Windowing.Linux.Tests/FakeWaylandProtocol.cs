// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>The requests of the Wayland interfaces the window speaks, in opcode order, for the fake compositor to read.</summary>
internal static class FakeWaylandProtocol
{
    /// <summary>The requests of each interface. Each entry is the request name, the argument letters and the interface a new object has, separated by colons.</summary>
    private static readonly Dictionary<string, string[]> Interfaces = new(StringComparer.Ordinal)
    {
        ["wl_display"] = ["sync:n:wl_callback", "get_registry:n:wl_registry"],
        ["wl_registry"] = ["bind:usuN:"],
        ["wl_compositor"] = ["create_surface:n:wl_surface", "create_region:n:wl_region"],
        ["wl_surface"] =
        [
            "destroy::",
            "attach:uii:",
            "damage:iiii:",
            "frame:n:wl_callback",
            "set_opaque_region:u:",
            "set_input_region:u:",
            "commit::",
            "set_buffer_transform:i:",
            "set_buffer_scale:i:",
            "damage_buffer:iiii:",
        ],
        ["wl_shm"] = ["create_pool:nhi:wl_shm_pool"],
        ["wl_shm_pool"] = ["create_buffer:niiiiu:wl_buffer", "destroy::", "resize:i:"],
        ["wl_buffer"] = ["destroy::"],
        ["xdg_wm_base"] = ["destroy::", "create_positioner:n:xdg_positioner", "get_xdg_surface:nu:xdg_surface", "pong:u:"],
        ["xdg_surface"] = ["destroy::", "get_toplevel:n:xdg_toplevel", "get_popup:nuu:xdg_popup", "set_window_geometry:iiii:", "ack_configure:u:"],
        ["xdg_toplevel"] =
        [
            "destroy::",
            "set_parent:u:",
            "set_title:s:",
            "set_app_id:s:",
            "show_window_menu:uuii:",
            "move:uu:",
            "resize:uuu:",
            "set_max_size:ii:",
            "set_min_size:ii:",
            "set_maximized::",
            "unset_maximized::",
            "set_fullscreen:u:",
            "unset_fullscreen::",
            "set_minimized::",
        ],
        ["wl_seat"] = ["get_pointer:n:wl_pointer", "get_keyboard:n:wl_keyboard", "get_touch:n:wl_touch", "release::"],
        ["wl_data_device_manager"] = ["create_data_source:n:wl_data_source", "get_data_device:nu:wl_data_device"],
        ["wl_data_source"] = ["offer:s:", "destroy::", "set_actions:u:"],
        ["wl_data_device"] = ["start_drag:uuuu:", "set_selection:uu:", "release::"],
        ["wl_data_offer"] = ["accept:us:", "receive:sh:", "destroy::", "finish::", "set_actions:uu:"],
        ["xdg_toplevel_icon_manager_v1"] = ["destroy::", "create_icon:n:xdg_toplevel_icon_v1", "set_icon:uu:"],
        ["xdg_toplevel_icon_v1"] = ["destroy::", "set_name:s:", "add_buffer:ui:"],
        ["zxdg_exporter_v2"] = ["destroy::", "export_toplevel:nu:zxdg_exported_v2"],
        ["zxdg_decoration_manager_v1"] = ["destroy::", "get_toplevel_decoration:nu:zxdg_toplevel_decoration_v1"],
        ["zxdg_toplevel_decoration_v1"] = ["destroy::", "set_mode:u:"],
        ["wp_fractional_scale_manager_v1"] = ["destroy::", "get_fractional_scale:nu:wp_fractional_scale_v1"],
        ["wp_viewporter"] = ["destroy::", "get_viewport:nu:wp_viewport"],
        ["wp_viewport"] = ["destroy::", "set_source:iiii:", "set_destination:ii:"],
        ["wp_cursor_shape_manager_v1"] = ["destroy::", "get_pointer:nu:wp_cursor_shape_device_v1"],
        ["wp_cursor_shape_device_v1"] = ["destroy::", "set_shape:uu:"],
        ["zwp_text_input_manager_v3"] = ["destroy::", "get_text_input:nu:zwp_text_input_v3"],
        ["zwp_text_input_v3"] =
        [
            "destroy::",
            "enable::",
            "disable::",
            "set_surrounding_text:sii:",
            "set_text_change_cause:u:",
            "set_content_type:uu:",
            "set_cursor_rectangle:iiii:",
            "commit::",
            "set_available_actions:a:",
            "show_input_panel::",
            "hide_input_panel::",
        ],
        ["wl_pointer"] = ["set_cursor:uuii:", "release::"],
        ["xdg_activation_v1"] = ["destroy::", "get_activation_token:n:xdg_activation_token_v1", "activate:su:"],
        ["xdg_activation_token_v1"] = ["set_serial:uu:", "set_app_id:s:", "set_surface:u:", "commit::", "destroy::"],
        ["zwp_linux_dmabuf_v1"] = ["destroy::", "create_params:n:zwp_linux_buffer_params_v1"],
        ["zwp_linux_buffer_params_v1"] = ["destroy::", "add:huuuuu:", "create:iiuu:"],
    };

    /// <summary>Finds how a request is laid out.</summary>
    /// <param name="interfaceName">The interface of the object the request is for.</param>
    /// <param name="opcode">The request number.</param>
    /// <returns>The layout, or <see langword="null"/> for a request the fake does not know.</returns>
    internal static WaylandRequestSpec? Find(string interfaceName, int opcode)
    {
        if (!Interfaces.TryGetValue(interfaceName, out var requests) || (uint)opcode >= (uint)requests.Length)
        {
            return null;
        }

        var parts = requests[opcode].Split(':');
        return new($"{interfaceName}.{parts[0]}", parts[1], parts[2].Length == 0 ? null : parts[2]);
    }
}
