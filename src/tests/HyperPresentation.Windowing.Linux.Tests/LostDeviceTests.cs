// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Verifies that a window whose backend dies gets a new one and asks to be drawn again.</summary>
public sealed class LostDeviceTests
{
    /// <summary>The width and height of the tile.</summary>
    private const int Side = 4;

    /// <summary>Verifies an X11 window whose Vulkan device is lost starts Vulkan again, and an old factory still draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11Window_ReplacesALostVulkanDevice()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        if (VulkanContext.TryCreate(VulkanSurfaceKind.Xlib) is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using var window = new X11Window(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), context, display!);
        Skip.Unless(window.Backend.Kind == RenderBackendKind.Vulkan, "This machine has no Vulkan that draws into an X11 window.");
        var first = window.Backend;
        var factory = first.Surfaces;
        using var tile = Filled(factory);
        Draw(window, tile);
        window.Show();
        var asked = 0;
        using var following = window.Events.SubscribeSafe(
            found => asked += found.Kind == WindowEventKind.Exposed && window.Backend != first ? 1 : 0,
            static _ => { });

        _ = context.NoteResult(VkResultNames.DeviceLost);
        var dead = !first.IsAlive;
        window.PumpEvents(0);
        using var later = Filled(factory);
        Draw(window, tile);
        Draw(window, later);

        await Assert.That(dead).IsTrue();
        await Assert.That(window.Backend.Kind).IsEqualTo(RenderBackendKind.Vulkan);
        await Assert.That(window.Backend.IsAlive).IsTrue();
        await Assert.That(asked).IsGreaterThan(0);
    }

    /// <summary>Verifies an X11 window on the CPU replaces a dead backend with another CPU one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11Window_ReplacesADeadCpuBackend()
    {
        var display = await XServerHost.GetDisplayAsync(CancellationToken.None);
        Skip.Unless(display is not null, "This machine has no headless X server.");
        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, display!);
        var first = window.Backend;

        first.Dispose();
        window.PumpEvents(0);

        await Assert.That(window.Backend).IsNotSameReferenceAs(first);
        await Assert.That(window.Backend.Kind).IsEqualTo(RenderBackendKind.Cpu);
        await Assert.That(window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies a Wayland window replaces a dead backend with one of the same kind, on the GPU or the CPU.</summary>
    /// <param name="preference">The backends asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Cpu)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task WaylandWindow_ReplacesADeadBackend(RenderBackendPreference preference)
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true }, preference);
        var window = harness.Window;
        var first = window.Backend;
        var kind = first.Kind;

        first.Dispose();
        var replaced = harness.PumpUntil(() => window.Backend != first && window.Backend.IsAlive);

        await Assert.That(replaced).IsTrue();
        await Assert.That(window.Backend.Kind).IsEqualTo(kind);
    }

    /// <summary>Makes a white tile.</summary>
    /// <param name="factory">What makes it.</param>
    /// <returns>The tile.</returns>
    private static IRenderSurface Filled(IRenderSurfaceFactory factory)
    {
        var tile = factory.Create(Side, Side);
        _ = tile.Write(byte.MaxValue, static (target, in value) =>
        {
            target.Pixels.Fill(value);
            return true;
        });
        return tile;
    }

    /// <summary>Draws a tile on a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="tile">The tile.</param>
    private static void Draw(X11Window window, IRenderSurface tile)
    {
        using var pass = window.Backend.BeginFrame();
        pass.Clear(0);
        pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
    }
}
