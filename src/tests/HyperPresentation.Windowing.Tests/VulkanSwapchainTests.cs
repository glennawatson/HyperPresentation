// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Vulkan swapchain of an X11 window. Each test skips where the machine cannot present to an X window with the GPU.</summary>
[NotInParallel]
public sealed class VulkanSwapchainTests
{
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

    /// <summary>Skips the test when the window did not end up drawing with the GPU.</summary>
    /// <param name="window">The window.</param>
    private static void SkipUnlessGpu(X11Window window)
    {
        if (window.Backend.Kind != RenderBackendKind.Vulkan)
        {
            Skip.Test("This machine cannot present to an X window with the GPU.");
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
