// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// A size no window can have, sent by another program, is ignored. Any program may send an X11 window a configure event, and a
/// compositor passes on whatever it works out.
/// </summary>
public sealed class LinuxForeignSizeTests
{
    /// <summary>Verifies an X11 window keeps its size when another program sends it an impossible one.</summary>
    /// <param name="width">The width sent.</param>
    /// <param name="height">The height sent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(65_535, 65_535)]
    [Arguments(20_000, 100)]
    [Arguments(100, 20_000)]
    [Arguments(-5, 100)]
    public async Task X11_ImpossibleSize_IsIgnored(int width, int height)
    {
        using var harness = await X11WindowHarness.StartAsync();
        var before = harness.Window.ClientSize;

        harness.Peer.SendConfigure((nint)harness.Window.NativeHandle, width, height);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.ClientSize).IsEqualTo(before);
        await Assert.That(harness.Events).DoesNotContain(found => found.Value is SurfaceSize size && (size.Width == width || size.Height == height));
    }

    /// <summary>Verifies an event that does not hold its arguments is left out, and the window goes on.</summary>
    /// <param name="kind">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("xdg_toplevel", 0)]
    [Arguments("xdg_surface", 0)]
    [Arguments("xdg_wm_base", 0)]
    [Arguments("wl_display", 0)]
    public async Task Wayland_AShortEvent_IsLeftOut(string kind, int opcode)
    {
        using var harness = WaylandWindowHarness.Start();
        var before = harness.Window.ClientSize;

        harness.Compositor.SendEvent(kind, opcode, []);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.ClientSize).IsEqualTo(before);
    }

    /// <summary>Verifies a Wayland window keeps its size when the compositor sends it an impossible one.</summary>
    /// <param name="width">The width sent.</param>
    /// <param name="height">The height sent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1 << 30, 1 << 30)]
    [Arguments(int.MaxValue, 1)]
    [Arguments(1, int.MaxValue)]
    public async Task Wayland_ImpossibleSize_IsIgnored(int width, int height)
    {
        using var harness = WaylandWindowHarness.Start();
        var before = harness.Window.ClientSize;

        harness.Compositor.SendConfigure(width, height, []);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Window.ClientSize).IsEqualTo(before);
    }
}
