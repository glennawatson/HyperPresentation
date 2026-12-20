// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// The interface names, versions and opcodes of the Wayland protocols the platform layer speaks (core, wl_shm and xdg-shell). The
/// interface names and events the platform layer switches on stay constant for its <see langword="case"/> labels. An opcode with no
/// value written is zero.
/// </summary>
public static class WaylandProtocol
{
    /// <summary>The wl_compositor version the platform layer binds, which has damage_buffer on surfaces.</summary>
    public static readonly uint CompositorVersion = 4;

    /// <summary>The wl_shm version the platform layer binds.</summary>
    public static readonly uint ShmVersion = 1;

    /// <summary>The xdg_wm_base version the platform layer binds.</summary>
    public static readonly uint WmBaseVersion = 6;

    /// <summary>The wl_seat version the platform layer binds.</summary>
    public static readonly uint SeatVersion = 5;

    /// <summary>The wl_display.sync request.</summary>
    public static readonly int DisplaySync;

    /// <summary>The wl_display.get_registry request.</summary>
    public static readonly int DisplayGetRegistry = 1;

    /// <summary>The wl_registry.bind request.</summary>
    public static readonly int RegistryBind;

    /// <summary>The wl_compositor.create_surface request.</summary>
    public static readonly int CompositorCreateSurface;

    /// <summary>The wl_surface.attach request.</summary>
    public static readonly int SurfaceAttach = 1;

    /// <summary>The wl_surface.commit request.</summary>
    public static readonly int SurfaceCommit = 6;

    /// <summary>The wl_surface.damage_buffer request.</summary>
    public static readonly int SurfaceDamageBuffer = 9;

    /// <summary>The wl_surface.set_buffer_scale request.</summary>
    public static readonly int SurfaceSetBufferScale = 8;

    /// <summary>The wl_output.scale event.</summary>
    public static readonly int OutputScale = 3;

    /// <summary>The xdg_wm_base.get_xdg_surface request.</summary>
    public static readonly int WmBaseGetXdgSurface = 2;

    /// <summary>The xdg_wm_base.pong request.</summary>
    public static readonly int WmBasePong = 3;

    /// <summary>The xdg_wm_base.ping event.</summary>
    public static readonly int WmBasePing;

    /// <summary>The xdg_surface.get_toplevel request.</summary>
    public static readonly int XdgSurfaceGetToplevel = 1;

    /// <summary>The xdg_surface.ack_configure request.</summary>
    public static readonly int XdgSurfaceAckConfigure = 4;

    /// <summary>The xdg_toplevel.set_title request.</summary>
    public static readonly int ToplevelSetTitle = 2;

    /// <summary>The xdg_toplevel.set_app_id request.</summary>
    public static readonly int ToplevelSetAppId = 3;

    /// <summary>The xdg_toplevel.set_fullscreen request.</summary>
    public static readonly int ToplevelSetFullscreen = 11;

    /// <summary>The xdg_toplevel.set_maximized request.</summary>
    public static readonly int ToplevelSetMaximized = 9;

    /// <summary>The xdg_toplevel.unset_maximized request.</summary>
    public static readonly int ToplevelUnsetMaximized = 10;

    /// <summary>The xdg_toplevel state that says the window is maximised.</summary>
    public static readonly uint ToplevelStateMaximized = 1;

    /// <summary>The xdg_toplevel.unset_fullscreen request.</summary>
    public static readonly int ToplevelUnsetFullscreen = 12;

    /// <summary>The wl_seat.get_pointer request.</summary>
    public static readonly int SeatGetPointer;

    /// <summary>The wl_seat.get_keyboard request.</summary>
    public static readonly int SeatGetKeyboard = 1;

    /// <summary>The wl_seat.get_touch request.</summary>
    public static readonly int SeatGetTouch = 2;

    /// <summary>The wl_seat capability bit for a pointer.</summary>
    public static readonly uint SeatPointer = 1;

    /// <summary>The wl_seat capability bit for a keyboard.</summary>
    public static readonly uint SeatKeyboard = 2;

    /// <summary>The wl_seat capability bit for a touchscreen.</summary>
    public static readonly uint SeatTouch = 4;

    /// <summary>The wl_keyboard.leave event.</summary>
    public static readonly int KeyboardLeave = 2;

    /// <summary>The wl_keyboard.repeat_info event.</summary>
    public static readonly int KeyboardRepeatInfo = 5;

    /// <summary>The wl_keyboard key state for pressed.</summary>
    public static readonly uint KeyboardPressed = 1;

    /// <summary>The wl_pointer button state for pressed.</summary>
    public static readonly uint PointerPressed = 1;

    /// <summary>The wl_pointer axis number of the vertical wheel.</summary>
    public static readonly uint PointerVerticalAxis;

    /// <summary>The wl_keyboard.key event.</summary>
    public static readonly int KeyboardKey = 3;

    /// <summary>The wl_keyboard.modifiers event.</summary>
    public static readonly int KeyboardModifiers = 4;

    /// <summary>The wl_keyboard.keymap event, which carries a file descriptor.</summary>
    public static readonly int KeyboardKeymap;

    /// <summary>The zxdg_decoration_manager_v1.get_toplevel_decoration request.</summary>
    public static readonly int DecorationManagerGetToplevelDecoration = 1;

    /// <summary>The zxdg_toplevel_decoration_v1.set_mode request.</summary>
    public static readonly int ToplevelDecorationSetMode = 1;

    /// <summary>The xdg_toplevel.move request.</summary>
    public static readonly int ToplevelMove = 5;

    /// <summary>The xdg_toplevel.resize request.</summary>
    public static readonly int ToplevelResize = 6;

    /// <summary>The xdg_toplevel.set_minimized request.</summary>
    public static readonly int ToplevelSetMinimized = 13;

    /// <summary>The zxdg_toplevel_decoration_v1.configure event, which says who draws the title bar and frame.</summary>
    public static readonly int ToplevelDecorationConfigure;

    /// <summary>The zxdg_toplevel_decoration_v1 mode in which the compositor draws the title bar and frame.</summary>
    public static readonly uint DecorationModeServerSide = 2;

    /// <summary>The wp_fractional_scale_manager_v1.get_fractional_scale request.</summary>
    public static readonly int FractionalScaleManagerGetScale = 1;

    /// <summary>The wp_fractional_scale_v1.preferred_scale event.</summary>
    public static readonly int FractionalScalePreferred;

    /// <summary>The units of a preferred scale that make a scale of one.</summary>
    public static readonly double FractionalScaleUnits = 120;

    /// <summary>The wp_viewporter.get_viewport request.</summary>
    public static readonly int ViewporterGetViewport = 1;

    /// <summary>The wp_viewport.set_destination request.</summary>
    public static readonly int ViewportSetDestination = 2;

    /// <summary>The newest wl_data_device_manager version the platform layer implements.</summary>
    public static readonly uint DataDeviceManagerVersion = 3;

    /// <summary>The wl_data_device_manager.create_data_source request.</summary>
    public static readonly int ManagerCreateDataSource;

    /// <summary>The wl_data_device_manager.get_data_device request.</summary>
    public static readonly int ManagerGetDataDevice = 1;

    /// <summary>The wl_data_source.offer request.</summary>
    public static readonly int DataSourceOffer;

    /// <summary>The wl_data_source.destroy request.</summary>
    public static readonly int DataSourceDestroy = 1;

    /// <summary>The wl_data_source.send event, which carries a file descriptor.</summary>
    public static readonly int DataSourceSend = 1;

    /// <summary>The wl_data_source.cancelled event.</summary>
    public static readonly int DataSourceCancelled = 2;

    /// <summary>The wl_data_device.set_selection request.</summary>
    public static readonly int DataDeviceSetSelection = 1;

    /// <summary>The wl_data_device.start_drag request.</summary>
    public static readonly int DataDeviceStartDrag;

    /// <summary>The wl_data_source.set_actions request, from version 3.</summary>
    public static readonly int DataSourceSetActions = 2;

    /// <summary>The wl_data_device.data_offer event, which names a new object.</summary>
    public static readonly int DataDeviceDataOffer;

    /// <summary>The wl_data_offer.destroy request.</summary>
    public static readonly int DataOfferDestroy = 2;

    /// <summary>The wl_data_offer.receive request, which carries a file descriptor.</summary>
    public static readonly int DataOfferReceive = 1;

    /// <summary>The wl_data_offer.offer event, which names one kind of data the offer has.</summary>
    public static readonly int DataOfferOffer;

    /// <summary>The wl_data_device.selection event, which names the offer that is the clipboard.</summary>
    public static readonly int DataDeviceSelection = 5;

    /// <summary>The wl_data_offer.accept request.</summary>
    public static readonly int DataOfferAccept;

    /// <summary>The wl_data_offer.finish request, which says the drop is done with.</summary>
    public static readonly int DataOfferFinish = 3;

    /// <summary>The wl_data_offer.set_actions request.</summary>
    public static readonly int DataOfferSetActions = 4;

    /// <summary>The copy action of a drag, as a bit and as the preferred action.</summary>
    public static readonly uint CopyAction = 1;

    /// <summary>The wl_output version the platform layer binds, the first that reports a scale.</summary>
    public static readonly uint OutputVersion = 2;

    /// <summary>The wl_compositor interface name.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string CompositorInterface = "wl_compositor";

    /// <summary>The wl_shm interface name.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string ShmInterface = "wl_shm";

    /// <summary>The xdg_wm_base interface name.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string WmBaseInterface = "xdg_wm_base";

    /// <summary>The global that exports a toplevel for a dialog in another process.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string ExporterInterface = "zxdg_exporter_v2";

    /// <summary>The wl_seat interface name.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string SeatInterface = "wl_seat";

    /// <summary>The interface name of a display global.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string OutputInterface = "wl_output";

    /// <summary>The wl_pointer.enter event.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int PointerEnter = 0;

    /// <summary>The wl_pointer.leave event.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int PointerLeave = 1;

    /// <summary>The wl_pointer.motion event.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int PointerMotion = 2;

    /// <summary>The wl_pointer.button event.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int PointerButton = 3;

    /// <summary>The wl_pointer.axis event.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int PointerAxis = 4;

    /// <summary>The interface name of the global that reports scales that are not whole numbers.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string FractionalScaleManagerInterface = "wp_fractional_scale_manager_v1";

    /// <summary>The interface name of the global that lets a surface be shown at another size than its buffer.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string ViewporterInterface = "wp_viewporter";

    /// <summary>The interface name of the global that lets the compositor draw a window's title bar and frame.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string DecorationManagerInterface = "zxdg_decoration_manager_v1";

    /// <summary>The interface name of the clipboard and drag manager global.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const string DataDeviceManagerInterface = "wl_data_device_manager";

    /// <summary>The wl_data_device.enter event: a drag came over the window.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int DataDeviceEnter = 1;

    /// <summary>The wl_data_source.dnd_finished event (version 3): the drop target is done with the data.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int DataSourceDndFinished = 4;

    /// <summary>The wl_data_device.motion event (wl_data_device version 1): the drag moved over the window.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int DataDeviceMotion = 3;

    /// <summary>The wl_data_device.leave event: the drag left the window.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int DataDeviceLeave = 2;

    /// <summary>The wl_data_device.drop event: the drag was let go over the window.</summary>
    /// <remarks>Internal: it is used as a case label, which needs a constant.</remarks>
    internal const int DataDeviceDrop = 4;
}
