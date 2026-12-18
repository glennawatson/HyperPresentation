// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Linux.Tests;

/// <summary>Tests which advertised globals are recorded.</summary>
public sealed class WaylandGlobalsTests
{
    /// <summary>The seat interface.</summary>
    private const string Seat = "wl_seat";

    /// <summary>The output interface.</summary>
    private const string Output = "wl_output";

    /// <summary>The interfaces the library binds.</summary>
    private static readonly string[] Interfaces =
    [
        "wl_compositor", "wl_shm", "xdg_wm_base", Seat, "zxdg_exporter_v2", "wl_data_device_manager", "wp_fractional_scale_manager_v1",
        "zwp_linux_dmabuf_v1", "wp_viewporter", "zxdg_decoration_manager_v1", "wp_cursor_shape_manager_v1", "zwp_text_input_manager_v3", "xdg_activation_v1", "xdg_toplevel_icon_manager_v1", Output,
    ];

    /// <summary>Verifies each interface is recorded under its own name and under no name that differs from it in one place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Record_TakesTheExactNameAlone()
    {
        var global = new WaylandGlobal(1, WaylandProtocol.OutputVersion);
        var none = new WaylandGlobals();
        foreach (var name in Interfaces)
        {
            for (var at = 0; at < name.Length; at++)
            {
                none.Record(string.Concat(name.AsSpan(0, at), "?", name.AsSpan(at + 1)), in global);
            }

            none.Record($"{name}?", in global);
        }

        none.Record(null, in global);
        none.Record(string.Empty, in global);
        var all = new WaylandGlobals();
        foreach (var name in Interfaces)
        {
            all.Record(name, in global);
        }

        using (Assert.Multiple())
        {
            await Assert.That(Recorded(none).Count(static taken => taken != default)).IsEqualTo(0);
            await Assert.That(Recorded(all).Count(taken => taken == global)).IsEqualTo(Interfaces.Length);
        }
    }

    /// <summary>Verifies the first seat and the first output that reports a scale are the ones kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Record_KeepsTheFirstSeatAndScaledOutput()
    {
        var old = new WaylandGlobal(1, WaylandProtocol.OutputVersion - 1);
        var first = new WaylandGlobal(1 + 1, WaylandProtocol.OutputVersion);
        var second = new WaylandGlobal(1 + 1 + 1, WaylandProtocol.OutputVersion);
        var globals = new WaylandGlobals();

        globals.Record(Output, in old);
        var passedOver = globals.Output;
        globals.Record(Output, in first);
        globals.Record(Output, in second);
        globals.Record(Seat, in first);
        globals.Record(Seat, in second);

        using (Assert.Multiple())
        {
            await Assert.That(passedOver).IsEqualTo(default);
            await Assert.That(globals.Output).IsEqualTo(first);
            await Assert.That(globals.Seat).IsEqualTo(first);
        }
    }

    /// <summary>Lists everything recorded.</summary>
    /// <param name="globals">The globals.</param>
    /// <returns>Each recorded global, or the empty one.</returns>
    private static WaylandGlobal[] Recorded(WaylandGlobals globals) =>
    [
        globals.Compositor, globals.Shm, globals.WmBase, globals.Seat, globals.Exporter, globals.DataDeviceManager, globals.FractionalScale,
        globals.Dmabuf, globals.Viewporter, globals.Decoration, globals.CursorShapes, globals.TextInput, globals.Activation, globals.ToplevelIcon, globals.Output,
    ];
}
