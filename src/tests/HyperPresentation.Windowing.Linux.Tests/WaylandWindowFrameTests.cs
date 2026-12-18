// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Wayland window turns finished frames into buffers for the compositor, and how it follows events it has no use for.</summary>
public sealed class WaylandWindowFrameTests
{
    /// <summary>The colour the tests fill frames with.</summary>
    private const uint FillColour = 0xFF112233;

    /// <summary>The width the compositor gives the window first.</summary>
    private const uint FirstWidth = 640;

    /// <summary>The height the compositor gives the window first.</summary>
    private const uint FirstHeight = 480;

    /// <summary>A width the user resizes the window to.</summary>
    private const int ResizedWidth = 800;

    /// <summary>A height the user resizes the window to.</summary>
    private const int ResizedHeight = 600;

    /// <summary>The scale of twice the size.</summary>
    private const int DoubleScale = 2;

    /// <summary>The scale a compositor reports as 1.5 times.</summary>
    private const uint OneAndAHalf = 180;

    /// <summary>The frames drawn when no buffer is ever handed back.</summary>
    private const int ManyFrames = 12;

    /// <summary>The wl_pointer.frame event, which the window does not use.</summary>
    private const int PointerFrame = 5;

    /// <summary>The opcode of a registry event the protocol has not defined.</summary>
    private const int UnknownRegistryEvent = 2;

    /// <summary>The xdg_toplevel.configure_bounds event, which the window does not use.</summary>
    private const int ToplevelBounds = 2;

    /// <summary>The name of the request that makes a pool of frame buffers.</summary>
    private const string PoolRequest = "wl_shm.create_pool";

    /// <summary>The name of the request that shows a buffer.</summary>
    private const string AttachRequest = "wl_surface.attach";

    /// <summary>The name of the request that sets how a buffer maps to the window.</summary>
    private const string ScaleRequest = "wl_surface.set_buffer_scale";

    /// <summary>The name of the request that sets the size a buffer is shown at.</summary>
    private const string DestinationRequest = "wp_viewport.set_destination";

    /// <summary>The name of the display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the runtime folder variable.</summary>
    private const string RuntimeDirectory = "XDG_RUNTIME_DIR";

    /// <summary>Verifies a finished frame is copied into a buffer and committed, and that a buffer the compositor handed back is used again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_IsCommittedAndItsBufferReused()
    {
        using var harness = WaylandWindowHarness.Start();

        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(AttachRequest)).IsEqualTo(DoubleScale);
        await Assert.That(harness.Compositor.Count("wl_surface.damage_buffer")).IsEqualTo(DoubleScale);
        await Assert.That(harness.Compositor.Count(PoolRequest)).IsEqualTo(1);
    }

    /// <summary>Verifies a display added or taken away after the window opened is told, and other globals are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Displays_AddedOrRemoved_AreTold()
    {
        const uint Added = 99;
        using var harness = WaylandWindowHarness.Start();
        var told = 0;
        using var following = harness.Window.Events.SubscribeSafe(
            found => told += found.Kind == WindowEventKind.DisplaysChanged ? 1 : 0,
            static error => throw new InvalidOperationException("A window signal failed.", error));

        harness.Compositor.SendGlobal(Added, "wl_output", 1 + 1);
        harness.Compositor.SendGlobalRemoved(Added);
        harness.Compositor.SendGlobalRemoved(Added);

        await Assert.That(harness.PumpUntil(() => told >= 1 + 1)).IsTrue();
        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(told).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies frames are skipped, and nothing breaks, while the compositor holds every buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_WithNoFreeBuffer_IsSkipped()
    {
        using var harness = WaylandWindowHarness.Start(new() { KeepBuffers = true });

        for (var i = 0; i < ManyFrames; i++)
        {
            Draw(harness);
        }

        await Assert.That(harness.Flush()).IsTrue();

        var attached = harness.Compositor.Count(AttachRequest);
        await Assert.That(attached).IsGreaterThan(0);
        await Assert.That(attached).IsLessThan(ManyFrames);
    }

    /// <summary>Verifies a window that changed size makes a new pool of buffers for its frames.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_AfterAResize_UsesANewPool()
    {
        using var harness = WaylandWindowHarness.Start();
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        harness.Compositor.SendConfigure(ResizedWidth, ResizedHeight, []);
        await Assert.That(harness.Flush()).IsTrue();
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(PoolRequest)).IsEqualTo(DoubleScale);
    }

    /// <summary>Verifies a display scale is sent with the next frame, and only once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_AfterAScaleChange_SendsTheBufferScale()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendOutputScale(DoubleScale);
        await Assert.That(harness.Flush()).IsTrue();
        Draw(harness);
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(ScaleRequest)).IsEqualTo(1);
        await Assert.That(harness.Compositor.Last(ScaleRequest)!.Values[0]).IsEqualTo((uint)DoubleScale);
    }

    /// <summary>Verifies a compositor with fractional scales is told the size to show a frame at, again only when the size changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_WithAViewport_SendsTheDestination()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasFractionalScale = true });
        harness.Compositor.SendPreferredScale(OneAndAHalf);
        await Assert.That(harness.Flush()).IsTrue();

        Draw(harness);
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();
        var first = harness.Compositor.Count(DestinationRequest);
        harness.Compositor.SendConfigure(ResizedWidth, ResizedHeight, []);
        await Assert.That(harness.Flush()).IsTrue();
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(DestinationRequest)).IsEqualTo(DoubleScale);
        await Assert.That(harness.Compositor.Last(DestinationRequest)!.Values[0]).IsEqualTo((uint)ResizedWidth);
        await Assert.That(harness.Compositor.Requests.First(static found => found.Name == DestinationRequest).Values).IsEquivalentTo([FirstWidth, FirstHeight]);
    }

    /// <summary>Verifies events from a newer compositor that the window does not use are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusedEvents_AreIgnored()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendEvent("wl_pointer", PointerFrame);
        harness.Compositor.SendEvent("xdg_toplevel", ToplevelBounds, 1, 1);
        harness.Compositor.SendGlobalRemoved(1);
        harness.Compositor.SendEvent("wl_registry", UnknownRegistryEvent);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Events.Count).IsEqualTo(0);
    }

    /// <summary>Verifies pumping a window that was closed does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpEvents_AfterClose_DoesNothing()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.Dispose();

        harness.Window.PumpEvents(0);

        await Assert.That(harness.Events.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a Wayland socket named relative to the runtime folder is found, and is not found without the folder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsAvailable_ResolvesARelativeName()
    {
        using var compositor = new FakeWaylandCompositor(new());
        var name = Path.GetFileName(compositor.SocketPath);
        using var display = new EnvironmentVariableScope(WaylandDisplay, name);
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, Path.GetDirectoryName(compositor.SocketPath));
        var found = WaylandWindow.IsAvailable();
        using var none = new EnvironmentVariableScope(RuntimeDirectory, null);

        await Assert.That(found).IsTrue();
        await Assert.That(WaylandWindow.IsAvailable()).IsFalse();
    }

    /// <summary>Verifies a GPU window that the compositor can give buffers to draws with the GPU, or falls back to the CPU where there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gpu_WithADmabufCompositor_StartsOrFallsBack()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true }, RenderBackendPreference.Gpu);

        await Assert.That(harness.Window.Backend.IsAlive).IsTrue();
    }

    /// <summary>
    /// Verifies a window starts no GPU backend on a machine with no GPU Vulkan can use, whether or not its compositor takes dmabufs.
    /// </summary>
    /// <param name="hasDmabuf">Whether the compositor takes dmabufs.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Gpu_WithoutAGpu_StartsNoGpuBackend(bool hasDmabuf)
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = hasDmabuf });

        await Assert.That(harness.Window.StartVulkan(null)).IsNull();
    }

    /// <summary>Verifies a GPU context made for a window whose compositor takes no dmabufs is destroyed rather than leaked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gpu_ForACompositorWithoutDmabufs_LetsTheContextGo()
    {
        using var harness = WaylandWindowHarness.Start();
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("The machine has no GPU Vulkan can use.");
            return;
        }

        using (context)
        {
            var backend = harness.Window.StartVulkan(context);

            using (Assert.Multiple())
            {
                await Assert.That(backend).IsNull();
                await Assert.That(context.IsDisposed).IsTrue();
            }
        }
    }

    /// <summary>Verifies a GPU window falls back to the CPU when the compositor refuses the GPU buffers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gpu_WhenTheCompositorRefusesBuffers_FallsBackToTheCpu()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = FakeDmabufAnswer.Failed }, RenderBackendPreference.Gpu);

        await Assert.That(harness.Window.Backend.Kind).IsEqualTo(RenderBackendKind.Cpu);
    }

    /// <summary>Verifies a GPU window falls back to the CPU when the compositor never answers for the GPU buffers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gpu_WhenTheCompositorIsSilent_FallsBackToTheCpu()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = FakeDmabufAnswer.Silent }, RenderBackendPreference.Gpu);

        await Assert.That(harness.Window.Backend.Kind).IsEqualTo(RenderBackendKind.Cpu);
    }

    /// <summary>Draws one frame, which hands it to the window to show.</summary>
    /// <param name="harness">The window.</param>
    private static void Draw(WaylandWindowHarness harness)
    {
        using var pass = harness.Window.Backend.BeginFrame();
        pass.Clear(FillColour);
    }
}
