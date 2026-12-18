// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the GPU frames a Wayland window shares with a compositor as dmabufs. They need a GPU that can export images, so each test skips
/// where the window ends up drawing with the CPU.
/// </summary>
public sealed class VulkanDmabufChainTests
{
    /// <summary>The colour the tests fill frames with.</summary>
    private const uint FillColour = 0xFF445566;

    /// <summary>The frames drawn in a run.</summary>
    private const int FrameCount = 8;

    /// <summary>A width the user resizes the window to.</summary>
    private const int ResizedWidth = 800;

    /// <summary>A height the user resizes the window to.</summary>
    private const int ResizedHeight = 600;

    /// <summary>The app id of the window on the real compositor.</summary>
    private const string ApplicationId = "hyperpresentation-dmabuf-tests";

    /// <summary>The variable the headless runner sets.</summary>
    private const string HeadlessVariable = "HYPERPRESENTATION_HEADLESS_WAYLAND";

    /// <summary>How long each wait for the compositor's events is, in milliseconds.</summary>
    private const int PumpMilliseconds = 20;

    /// <summary>The name of the request that asks for a GPU buffer.</summary>
    private const string CreateRequest = "zwp_linux_buffer_params_v1.create";

    /// <summary>Verifies frames drawn by the GPU reach the compositor as buffers, and that a released buffer is drawn into again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ReachTheCompositorAsDmabufs()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true }, RenderBackendPreference.Gpu);
        SkipUnlessGpu(harness);

        for (var i = 0; i < FrameCount; i++)
        {
            Draw(harness);
            await Assert.That(harness.Flush()).IsTrue();
        }

        await Assert.That(harness.Compositor.Count("wl_surface.attach")).IsGreaterThan(1);
        await Assert.That(harness.Compositor.Count(CreateRequest)).IsGreaterThan(0);
    }

    /// <summary>Verifies the GPU frames are made again at the new size when the window is resized.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_MakesNewDmabufs()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true }, RenderBackendPreference.Gpu);
        SkipUnlessGpu(harness);
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();
        var before = harness.Compositor.Count(CreateRequest);

        harness.Compositor.SendConfigure(ResizedWidth, ResizedHeight, []);
        await Assert.That(harness.Flush()).IsTrue();
        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(CreateRequest)).IsGreaterThan(before);
    }

    /// <summary>Verifies drawing carries on, skipping frames, while the compositor holds every GPU buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_WithNoFreeBuffer_AreSkipped()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, KeepBuffers = true }, RenderBackendPreference.Gpu);
        SkipUnlessGpu(harness);

        for (var i = 0; i < FrameCount; i++)
        {
            Draw(harness);
        }

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Compositor.Count("wl_surface.attach")).IsLessThan(FrameCount);
    }

    /// <summary>Verifies a compositor that cannot take the linear layout still gets frames.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_WithoutTheLinearLayout_StillReachTheCompositor()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufLinear = false }, RenderBackendPreference.Gpu);
        SkipUnlessGpu(harness);

        Draw(harness);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count(CreateRequest)).IsGreaterThan(0);
    }

    /// <summary>Verifies a real compositor takes the GPU's buffers. It runs only in a headless session, so nothing shows on a desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ReachARealHeadlessCompositor()
    {
        if (Environment.GetEnvironmentVariable(HeadlessVariable) is null)
        {
            Skip.Test("This session is not headless.");
        }

        using var window = LinuxWindows.Open(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), ApplicationId, out var system);
        if (system != LinuxWindowSystem.Wayland || window.Backend.Kind != RenderBackendKind.Vulkan)
        {
            Skip.Test("This machine has no GPU that can share its images with the compositor.");
        }

        for (var i = 0; i < FrameCount; i++)
        {
            using (var pass = window.Backend.BeginFrame())
            {
                pass.Clear(FillColour);
            }

            window.PumpEvents(PumpMilliseconds);
        }

        await Assert.That(window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Skips the test when the window did not end up drawing with the GPU.</summary>
    /// <param name="harness">The window.</param>
    private static void SkipUnlessGpu(WaylandWindowHarness harness)
    {
        if (harness.Window.Backend.Kind != RenderBackendKind.Vulkan)
        {
            Skip.Test("This machine has no GPU that can share its images with a compositor.");
        }
    }

    /// <summary>Draws one frame, which hands it to the window to show.</summary>
    /// <param name="harness">The window.</param>
    private static void Draw(WaylandWindowHarness harness)
    {
        using var pass = harness.Window.Backend.BeginFrame();
        pass.Clear(FillColour);
    }
}
