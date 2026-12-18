// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the icon a window takes from its program on Wayland and X11.</summary>
public sealed class WindowIconTests
{
    /// <summary>The CARDINAL atom.</summary>
    private const nint Cardinal = 6;

    /// <summary>The most 32 bit units read of the property.</summary>
    private const int MostUnits = 1 << 20;

    /// <summary>The times a window is pumped.</summary>
    private const int Pumps = 5;

    /// <summary>The longest wait of one pump.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>A half transparent alpha byte.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>Half transparent magenta, premultiplied.</summary>
    private static readonly byte[] HalfMagenta = [HalfAlpha, 0, HalfAlpha, HalfAlpha];

    /// <summary>Verifies that a window names its theme icon, attaches every size and sets the icon, on a compositor that takes icons.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wayland_AWindow_SetsItsIcon()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasToplevelIcon = true });

        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count("xdg_toplevel_icon_manager_v1.set_icon") > 0)).IsTrue();
        await Assert.That(harness.Compositor.Count("xdg_toplevel_icon_v1.set_name")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("xdg_toplevel_icon_v1.add_buffer")).IsEqualTo(WindowIconFile.Sizes().Length);
    }

    /// <summary>Verifies that a compositor without the protocol is sent no icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wayland_WithoutTheProtocol_SetsNoIcon()
    {
        using var harness = WaylandWindowHarness.Start();

        await Assert.That(harness.Compositor.Count("xdg_toplevel_icon_manager_v1.create_icon")).IsEqualTo(0);
    }

    /// <summary>Verifies that the session's own compositor takes a window's icon without a protocol error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wayland_TheSessionsCompositor_TakesTheIcon()
    {
        Skip.When(!WaylandWindow.IsAvailable(), "No Wayland compositor is running.");

        using var window = new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), "org.hyperpresentation.IconTests");
        for (var i = 0; i < Pumps; i++)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        await Assert.That(window.ClientSize.IsEmpty).IsFalse();
    }

    /// <summary>Verifies that a program with no icon leaves a window's property alone, so it needs no display.</summary>
    [Test]
    public void X11_WithoutAnIcon_SetsNothing() => X11WindowIcon.Apply(0, 0, []);

    /// <summary>Verifies that straight pixels are premultiplied for shared memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Premultiply_ScalesColourByAlpha()
    {
        byte[] straight = [byte.MaxValue, 0, byte.MaxValue, HalfAlpha];
        var premultiplied = new byte[straight.Length];

        WaylandToplevelIcon.Premultiply(straight, premultiplied);

        await Assert.That(premultiplied.SequenceEqual(HalfMagenta)).IsTrue();
    }

    /// <summary>Verifies that the X server holds the program's icon in the window's <c>_NET_WM_ICON</c> as the build wrote it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11_AWindow_HasItsIcon()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var data = AppIconResources.Read(typeof(WindowIconTests).Assembly, AppIconResources.WindowIcon);
        var peer = harness.Peer;

        var read = X11Property.Read(peer.Display, (nint)harness.Window.NativeHandle, peer.Atom("_NET_WM_ICON"), MostUnits, false, Cardinal);

        await Assert.That(WindowIcons.Images(data).Length).IsEqualTo(WindowIconFile.Sizes().Length);
        await Assert.That(read).IsNotNull();

        // Xlib hands back 32 bit values as C longs.
        var values = read!.Value.Data;
        await Assert.That(values.Length).IsEqualTo(data.Length / sizeof(uint) * nint.Size);
        var narrowed = new byte[data.Length];
        for (var i = 0; i < data.Length / sizeof(uint); i++)
        {
            values.AsSpan(i * nint.Size, sizeof(uint)).CopyTo(narrowed.AsSpan(i * sizeof(uint)));
        }

        await Assert.That(narrowed.AsSpan().SequenceEqual(data)).IsTrue();
    }
}
