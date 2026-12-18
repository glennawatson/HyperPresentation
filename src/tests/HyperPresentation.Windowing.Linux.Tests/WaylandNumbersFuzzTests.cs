// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests that hold the request and event numbers to their places in the Wayland protocol files.</summary>
/// <remarks>A message is numbered by where it stands in its interface, so each list below is an interface written out in order.</remarks>
public sealed class WaylandNumbersFuzzTests
{
    /// <summary>The bytes of the header of a control message on a 64-bit kernel.</summary>
    private const int ControlHeader = 16;

    /// <summary>The request that lets an object go.</summary>
    private const string Destroy = "destroy";

    /// <summary>The request that applies what was set.</summary>
    private const string Commit = "commit";

    /// <summary>The <c>wl_compositor</c> version that brought <c>damage_buffer</c>.</summary>
    private const int DamageBufferSince = 4;

    /// <summary>The <c>wl_seat</c> version that brought releasing its devices.</summary>
    private const int SeatFrameSince = 5;

    /// <summary>The data device version that brought drag actions.</summary>
    private const int DragActionsSince = 3;

    /// <summary>The dmabuf version that brought layout modifiers.</summary>
    private const int ModifierEventsSince = 3;

    /// <summary>The <c>xdg_wm_base</c> version that brought the suspended state.</summary>
    private const int SuspendedSince = 6;

    /// <summary>The units a fractional scale is given in.</summary>
    private const int ScaleUnits = 120;

    /// <summary>The microseconds in a second.</summary>
    private const int MicrosecondsInASecond = 1_000_000;

    /// <summary>Gets the requests of <c>wl_surface</c>.</summary>
    private static string[] Surface { get; } =
        [Destroy, "attach", "damage", "frame", "set_opaque_region", "set_input_region", Commit, "set_buffer_transform", "set_buffer_scale", "damage_buffer"];

    /// <summary>Gets the events of <c>wl_keyboard</c>.</summary>
    private static string[] KeyboardEvents { get; } = ["keymap", "enter", "leave", "key", "modifiers"];

    /// <summary>Gets the events of <c>wl_output</c>.</summary>
    private static string[] OutputEvents { get; } = ["geometry", "mode", "done", "scale"];

    /// <summary>Gets the events of <c>wl_data_source</c>.</summary>
    private static string[] SourceEvents { get; } = ["target", "send", "cancelled"];

    /// <summary>Gets the events of <c>wl_data_device</c>.</summary>
    private static string[] DeviceEvents { get; } = ["data_offer", "enter", "leave", "motion", "drop", "selection"];

    /// <summary>Gets the requests of <c>wl_data_offer</c>.</summary>
    private static string[] OfferRequests { get; } = ["accept", "receive", Destroy, "finish", "set_actions"];

    /// <summary>Gets the requests of <c>xdg_wm_base</c>.</summary>
    private static string[] WmBaseRequests { get; } = [Destroy, "create_positioner", "get_xdg_surface", "pong"];

    /// <summary>Gets the requests of <c>xdg_surface</c>.</summary>
    private static string[] XdgSurfaceRequests { get; } = [Destroy, "get_toplevel", "get_popup", "set_window_geometry", "ack_configure"];

    /// <summary>Gets the requests of <c>xdg_toplevel</c>.</summary>
    private static string[] ToplevelRequests { get; } =
    [
        Destroy, "set_parent", "set_title", "set_app_id", "show_window_menu", "move", "resize", "set_max_size", "set_min_size", "set_maximized",
        "unset_maximized", "set_fullscreen", "unset_fullscreen", "set_minimized",
    ];

    /// <summary>Gets the requests of <c>zwp_text_input_v3</c>.</summary>
    private static string[] TextInputRequests { get; } =
        [
            Destroy, "enable", "disable", "set_surrounding_text", "set_text_change_cause", "set_content_type", "set_cursor_rectangle", Commit,
            "set_available_actions", "show_input_panel", "hide_input_panel",
        ];

    /// <summary>Gets the core interfaces of <c>wayland.xml</c>.</summary>
    private static Number[] Core { get; } =
    [
        .. Interface([WaylandProtocol.DisplaySync, WaylandProtocol.DisplayGetRegistry]),
        .. Interface([WaylandProtocol.RegistryBind]),
        .. Interface([WaylandProtocol.CompositorCreateSurface]),
        new(WaylandProtocol.SurfaceAttach, At(Surface, "attach")),
        new(WaylandProtocol.SurfaceCommit, At(Surface, Commit)),
        new(WaylandProtocol.SurfaceSetBufferScale, At(Surface, "set_buffer_scale")),
        new(WaylandProtocol.SurfaceDamageBuffer, At(Surface, "damage_buffer")),
        .. Interface([WaylandProtocol.SeatGetPointer, WaylandProtocol.SeatGetKeyboard]),
        .. Interface([WaylandProtocol.KeyboardKeymap]),
        new(WaylandProtocol.KeyboardKey, At(KeyboardEvents, "key")),
        new(WaylandProtocol.KeyboardModifiers, At(KeyboardEvents, "modifiers")),
        new(WaylandProtocol.OutputScale, At(OutputEvents, "scale")),
        .. Interface([WaylandProtocol.ManagerCreateDataSource, WaylandProtocol.ManagerGetDataDevice]),
        .. Interface([WaylandProtocol.DataSourceOffer, WaylandProtocol.DataSourceDestroy, WaylandProtocol.DataSourceSetActions]),
        new(WaylandProtocol.DataSourceSend, At(SourceEvents, "send")),
        new(WaylandProtocol.DataSourceCancelled, At(SourceEvents, "cancelled")),
        .. Interface([WaylandProtocol.DataDeviceStartDrag, WaylandProtocol.DataDeviceSetSelection]),
        new(WaylandProtocol.DataDeviceDataOffer, At(DeviceEvents, "data_offer")),
        new(WaylandProtocol.DataDeviceSelection, At(DeviceEvents, "selection")),
        .. Interface([WaylandProtocol.DataOfferAccept, WaylandProtocol.DataOfferReceive, WaylandProtocol.DataOfferDestroy]),
        new(WaylandProtocol.DataOfferFinish, At(OfferRequests, "finish")),
        new(WaylandProtocol.DataOfferSetActions, At(OfferRequests, "set_actions")),
        new(WaylandProtocol.DataOfferOffer, 0),
        new((int)WaylandProtocol.CopyAction, 1),
    ];

    /// <summary>Gets the shell, extension and input method interfaces.</summary>
    private static Number[] Extensions { get; } =
    [
        new(WaylandProtocol.WmBaseGetXdgSurface, At(WmBaseRequests, "get_xdg_surface")),
        new(WaylandProtocol.WmBasePong, At(WmBaseRequests, "pong")),
        new(WaylandProtocol.WmBasePing, 0),
        new(WaylandProtocol.XdgSurfaceGetToplevel, At(XdgSurfaceRequests, "get_toplevel")),
        new(WaylandProtocol.XdgSurfaceAckConfigure, At(XdgSurfaceRequests, "ack_configure")),
        new(WaylandProtocol.ToplevelSetTitle, At(ToplevelRequests, "set_title")),
        new(WaylandProtocol.ToplevelSetAppId, At(ToplevelRequests, "set_app_id")),
        new(WaylandProtocol.ToplevelMove, At(ToplevelRequests, "move")),
        new(WaylandProtocol.ToplevelResize, At(ToplevelRequests, "resize")),
        new(WaylandProtocol.ToplevelSetMaximized, At(ToplevelRequests, "set_maximized")),
        new(WaylandProtocol.ToplevelUnsetMaximized, At(ToplevelRequests, "unset_maximized")),
        new(WaylandProtocol.ToplevelSetFullscreen, At(ToplevelRequests, "set_fullscreen")),
        new(WaylandProtocol.ToplevelUnsetFullscreen, At(ToplevelRequests, "unset_fullscreen")),
        new(WaylandProtocol.ToplevelSetMinimized, At(ToplevelRequests, "set_minimized")),
        new((int)WaylandProtocol.ToplevelStateMaximized, 1),
        new(WaylandProtocol.DecorationManagerGetToplevelDecoration, 1),
        new(WaylandProtocol.ToplevelDecorationSetMode, 1),
        new(WaylandProtocol.ToplevelDecorationConfigure, 0),
        new((int)WaylandProtocol.DecorationModeServerSide, 1 + 1),
        new(WaylandProtocol.FractionalScaleManagerGetScale, 1),
        new(WaylandProtocol.FractionalScalePreferred, 0),
        new((int)WaylandProtocol.FractionalScaleUnits, ScaleUnits),
        new(WaylandProtocol.ViewporterGetViewport, 1),
        new(WaylandProtocol.ViewportSetDestination, 1 + 1),
        new(WaylandTextInput.ManagerGetTextInput, 1),
        new(WaylandTextInput.Enable, 1),
        new(WaylandTextInput.Disable, At(TextInputRequests, "disable")),
        new(WaylandTextInput.SetContentType, At(TextInputRequests, "set_content_type")),
        new(WaylandTextInput.SetCursorRectangle, At(TextInputRequests, "set_cursor_rectangle")),
        new(WaylandTextInput.Commit, At(TextInputRequests, Commit)),
        new(WaylandTextInput.ShowInputPanel, At(TextInputRequests, "show_input_panel")),
        new(WaylandTextInput.HideInputPanel, At(TextInputRequests, "hide_input_panel")),
        new(WaylandCursorShapes.ManagerGetPointer, 1),
        new(WaylandCursorShapes.DeviceSetShape, 1),
    ];

    /// <summary>Gets the versions bound, each at least the one that brought in what the library uses, and the kernel's numbers.</summary>
    private static Number[] Versions { get; } =
    [
        new((int)WaylandProtocol.CompositorVersion, DamageBufferSince),
        new((int)WaylandProtocol.ShmVersion, 1),
        new((int)WaylandProtocol.WmBaseVersion, SuspendedSince),
        new((int)WaylandProtocol.SeatVersion, SeatFrameSince),
        new((int)WaylandProtocol.OutputVersion, 1 + 1),
        new((int)WaylandProtocol.DataDeviceManagerVersion, DragActionsSince),
        new((int)WaylandTextInput.Version, 1 + 1),
        new((int)WaylandDmabufPool.Version, ModifierEventsSince),

        // SOL_SOCKET and SCM_RIGHTS, then where the level, the type and the data stand in a control message.
        new(WaylandConnection.SocketLevel, 1),
        new(WaylandConnection.RightsType, 1),
        new(WaylandConnection.LevelOffset, ControlHeader / (1 + 1)),
        new(WaylandConnection.TypeOffset, ControlHeader - sizeof(int)),
        new(WaylandConnection.DataOffset, ControlHeader),
        new(WaylandTransfers.WriteWaitMicroseconds, MicrosecondsInASecond),
        new(XkbKeymap.Groups, 1 << 1 << 1),
        new(XkbKeymap.Levels, 1 << 1 << 1),
    ];

    /// <summary>Verifies every number is the one the protocol, or the kernel, gives it.</summary>
    [Test]
    public void Numbers_MatchTheProtocolFiles()
    {
        Number[] all = [.. Core, .. Extensions, .. Versions];
        Gen.Int[0, all.Length - 1].Sample(at => all[at].Ours == all[at].Protocol, iter: FuzzCounts.Iterations);
    }

    /// <summary>Finds the number of a message.</summary>
    /// <param name="messages">The messages of an interface, in order.</param>
    /// <param name="name">The message.</param>
    /// <returns>Its place.</returns>
    private static int At(string[] messages, string name) => Array.IndexOf(messages, name);

    /// <summary>Numbers the messages that open an interface, which count from zero.</summary>
    /// <param name="ours">The library's numbers, in the protocol's order.</param>
    /// <returns>Each with its place.</returns>
    private static IEnumerable<Number> Interface(int[] ours) => ours.Select(static (number, place) => new Number(number, place));

    /// <summary>One copied number.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="Protocol">The protocol's value.</param>
    private sealed record Number(int Ours, int Protocol);
}
