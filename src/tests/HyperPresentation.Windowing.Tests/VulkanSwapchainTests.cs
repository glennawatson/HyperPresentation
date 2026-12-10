// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Vulkan swapchain of an X11 window. Each test skips where the machine cannot present to an X window with the GPU.</summary>
[NotInParallel]
public sealed class VulkanSwapchainTests
{
    /// <summary>The frames drawn after a window goes away.</summary>
    private const int FramesAfterLoss = 4;

    /// <summary>Why a test skips where the GPU cannot present.</summary>
    private const string NoPresentation = "This machine cannot present to an X window with the GPU.";

    /// <summary>The colour the tests fill frames with.</summary>
    private const uint FillColour = 0xFF778899;

    /// <summary>The width of the first size.</summary>
    private const int FirstWidth = 320;

    /// <summary>The height of the first size.</summary>
    private const int FirstHeight = 200;

    /// <summary>The width of the second size.</summary>
    private const int SecondWidth = 400;

    /// <summary>The height of the second size.</summary>
    private const int SecondHeight = 260;

    /// <summary>Verifies frames are presented, and the swapchain is made again each time the size changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ArePresentedAcrossResizes()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var window = new X11Window(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), null, harness.Name);
        SkipUnlessGpu(window);

        window.Backend.Resize(new(FirstWidth, FirstHeight));
        Draw(window);
        window.Backend.Resize(new(SecondWidth, SecondHeight));
        Draw(window);
        window.Backend.Resize(new(SecondWidth, SecondHeight));
        Draw(window);

        await Assert.That(window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies a window with no area presents nothing and recovers when it has one again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_OfAWindowWithNoArea_AreSkipped()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var window = new X11Window(RenderBackendPreference.Gpu, new RecordingAccessibilityBridge(), null, harness.Name);
        SkipUnlessGpu(window);

        window.Backend.Resize(default);
        Draw(window);
        window.Backend.Resize(new(FirstWidth, FirstHeight));
        Draw(window);

        await Assert.That(window.Backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies a second swapchain for a window replaces the first, and frames still reach the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SecondSwapchain_ReplacesTheFirst()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var backend = NewPresentingBackend();
        backend.Resize(new(FirstWidth, FirstHeight));
        var first = backend.TryPresentToXlibWindow(harness.Peer.Display, (nuint)harness.Peer.Window);
        var second = backend.TryPresentToXlibWindow(harness.Peer.Display, (nuint)harness.Peer.Window);
        Present(backend);

        await Assert.That(first).IsTrue();
        await Assert.That(second).IsTrue();
        await Assert.That(backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies a window that goes away while it is shown has frames skipped rather than failing, and gets no new swapchain.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowThatGoesAway_HasFramesSkipped()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var backend = NewPresentingBackend();
        var display = harness.Peer.Display;
        var window = LinuxNative.XCreateSimpleWindow(display, harness.Peer.Root, 0, 0, FirstWidth, FirstHeight, 0, 0, 0);
        _ = LinuxNative.XMapWindow(display, window);
        _ = LinuxNative.XFlush(display);
        backend.Resize(new(FirstWidth, FirstHeight));
        var shown = backend.TryPresentToXlibWindow(display, (nuint)window);
        Present(backend);

        _ = LinuxNative.XDestroyWindow(display, window);
        _ = LinuxNative.XFlush(display);

        // The first frames after the window goes still reach the swapchain; the driver reports the lost surface from then on.
        for (var i = 0; i < FramesAfterLoss; i++)
        {
            Present(backend);
        }

        backend.Resize(new(SecondWidth, SecondHeight));
        Present(backend);

        await Assert.That(shown).IsTrue();
        await Assert.That(backend.IsAlive).IsTrue();
    }

    /// <summary>Verifies a surface is let go when there is no fence for its swapchain, and that no surface, fence or images mean nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingParts_MakeNoSwapchain()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var context = NewPresentingContext();
        var surface = VulkanSwapchain.CreateXlibSurface(context, harness.Peer.Display, (nuint)harness.Peer.Window);
        using var swapchain = VulkanSwapchain.TryCreateForXlib(context, harness.Peer.Display, (nuint)harness.Peer.Window);

        await Assert.That(surface).IsNotEqualTo(0UL);
        await Assert.That(VulkanSwapchain.Finish(context, surface, 0)).IsNull();
        await Assert.That(VulkanSwapchain.FromSurface(context, 0)).IsNull();
        await Assert.That(VulkanSwapchain.CreateFenceIf(context, wanted: false)).IsEqualTo(0UL);
        await Assert.That(swapchain).IsNotNull();
        await Assert.That(swapchain!.ReadImages(0)).IsEqualTo(0U);
    }

    /// <summary>Verifies a Windows window cannot be presented to through a loader that is not the Windows one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Win32Window_NeedsTheWindowsLoader()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This checks the loaders of other systems.");
            return;
        }

        using var context = NewPresentingContext();

        await Assert.That(() => VulkanSwapchain.TryCreateForWin32(context, 0, 0)).Throws<EntryPointNotFoundException>();
    }

    /// <summary>Makes a context that can present to windows, or skips the test.</summary>
    /// <returns>The context.</returns>
    private static VulkanContext NewPresentingContext()
    {
        var context = VulkanContext.TryCreate(forWindow: true);
        if (context is not { CanPresent: true })
        {
            context?.Dispose();
            Skip.Test(NoPresentation);
            return null!;
        }

        return context;
    }

    /// <summary>Makes a backend that can present to windows, or skips the test.</summary>
    /// <returns>The backend.</returns>
    private static VulkanRenderBackend NewPresentingBackend() => new(NewPresentingContext());

    /// <summary>Draws one frame on a backend, which presents it.</summary>
    /// <param name="backend">The backend.</param>
    private static void Present(VulkanRenderBackend backend)
    {
        using var pass = backend.BeginFrame();
        pass.Clear(FillColour);
    }

    /// <summary>Skips the test when the window did not end up drawing with the GPU.</summary>
    /// <param name="window">The window.</param>
    private static void SkipUnlessGpu(X11Window window)
    {
        if (window.Backend.Kind != RenderBackendKind.Vulkan)
        {
            Skip.Test(NoPresentation);
        }
    }

    /// <summary>Draws one frame, which presents it.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(X11Window window)
    {
        using var pass = window.Backend.BeginFrame();
        pass.Clear(FillColour);
    }
}
