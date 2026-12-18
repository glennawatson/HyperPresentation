// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>The globals the platform layer needs, as the compositor advertised them.</summary>
[System.Diagnostics.DebuggerDisplay("WaylandGlobals: compositor {Compositor.Name}, seat {Seat.Name}")]
public sealed class WaylandGlobals
{
    /// <summary>The names of the displays the compositor offers.</summary>
    private readonly HashSet<uint> _outputs = [];

    /// <summary>Gets the compositor global.</summary>
    public WaylandGlobal Compositor { get; private set; }

    /// <summary>Gets the shared memory global.</summary>
    public WaylandGlobal Shm { get; private set; }

    /// <summary>Gets the xdg shell global.</summary>
    public WaylandGlobal WmBase { get; private set; }

    /// <summary>Gets the exporter that gives desktop dialogs a parent window.</summary>
    public WaylandGlobal Exporter { get; private set; }

    /// <summary>Gets the seat global, which stays empty on a machine with no input device.</summary>
    public WaylandGlobal Seat { get; private set; }

    /// <summary>Gets the clipboard manager global, which stays empty on a compositor that has none.</summary>
    public WaylandGlobal DataDeviceManager { get; private set; }

    /// <summary>Gets the first display global that reports a scale, which stays empty on a compositor too old to report one.</summary>
    public WaylandGlobal Output { get; private set; }

    /// <summary>Gets the global that reports scales that are not whole numbers, empty when the compositor has none.</summary>
    public WaylandGlobal FractionalScale { get; private set; }

    /// <summary>Gets the global that takes GPU images as buffers, empty when the compositor has none.</summary>
    public WaylandGlobal Dmabuf { get; private set; }

    /// <summary>Gets the global that shows a surface at another size than its buffer, empty when the compositor has none.</summary>
    public WaylandGlobal Viewporter { get; private set; }

    /// <summary>Gets the global that lets the compositor draw the window's title bar and frame, empty when the compositor has none.</summary>
    public WaylandGlobal Decoration { get; private set; }

    /// <summary>Gets the global that sets pointer shapes by name, empty when the compositor has none.</summary>
    public WaylandGlobal CursorShapes { get; private set; }

    /// <summary>Gets the global that brings windows forward, empty when the compositor has none.</summary>
    public WaylandGlobal Activation { get; private set; }

    /// <summary>Gets the global that connects the window to the desktop's input method, empty when the compositor has none.</summary>
    public WaylandGlobal TextInput { get; private set; }

    /// <summary>Gets the global that sets a window's icon, empty when the compositor has none.</summary>
    public WaylandGlobal ToplevelIcon { get; private set; }

    /// <summary>Keeps a global when it is one the platform layer uses.</summary>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="global">The advertised global.</param>
    public void Record(string? interfaceName, in WaylandGlobal global)
    {
        switch (interfaceName)
        {
            case WaylandProtocol.CompositorInterface:
                {
                    Compositor = global;
                    break;
                }

            case WaylandProtocol.ShmInterface:
                {
                    Shm = global;
                    break;
                }

            case WaylandProtocol.WmBaseInterface:
                {
                    WmBase = global;
                    break;
                }

            case WaylandProtocol.SeatInterface when Seat.Name == 0:
                {
                    Seat = global;
                    break;
                }

            case WaylandProtocol.ExporterInterface:
                {
                    Exporter = global;
                    break;
                }

            case WaylandProtocol.DataDeviceManagerInterface:
                {
                    DataDeviceManager = global;
                    break;
                }

            default:
                {
                    RecordRendering(interfaceName, global);
                    break;
                }
        }
    }

    /// <summary>Forgets a display the compositor took away.</summary>
    /// <param name="name">The global's name.</param>
    /// <returns><see langword="true"/> when the global was a display.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool RemoveOutput(uint name) => _outputs.Remove(name);

    /// <summary>Remembers a display, and keeps the first one new enough to use.</summary>
    /// <param name="global">The global.</param>
    private void RecordOutput(in WaylandGlobal global)
    {
        _ = _outputs.Add(global.Name);
        if (Output.Name == 0 && global.Version >= WaylandProtocol.OutputVersion)
        {
            Output = global;
        }
    }

    /// <summary>Keeps the globals that control buffers, scaling and window decoration.</summary>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="global">The advertised global.</param>
    private void RecordRendering(string? interfaceName, in WaylandGlobal global)
    {
        switch (interfaceName)
        {
            case WaylandProtocol.FractionalScaleManagerInterface:
                {
                    FractionalScale = global;
                    break;
                }

            case WaylandActivation.Interface:
                {
                    Activation = global;
                    break;
                }

            case WaylandDmabufPool.Interface:
                {
                    Dmabuf = global;
                    break;
                }

            case WaylandProtocol.ViewporterInterface:
                {
                    Viewporter = global;
                    break;
                }

            case WaylandProtocol.DecorationManagerInterface:
                {
                    Decoration = global;
                    break;
                }

            case WaylandCursorShapes.ManagerInterface:
                {
                    CursorShapes = global;
                    break;
                }

            case WaylandTextInput.ManagerInterface:
                {
                    TextInput = global;
                    break;
                }

            case WaylandToplevelIcon.ManagerInterface:
                {
                    ToplevelIcon = global;
                    break;
                }

            case WaylandProtocol.OutputInterface:
                {
                    RecordOutput(global);
                    break;
                }
        }
    }
}
