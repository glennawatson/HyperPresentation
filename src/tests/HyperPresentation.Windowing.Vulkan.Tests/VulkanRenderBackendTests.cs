// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Draws the same frame with the CPU backend and the Vulkan backend and compares the pixels. The test skips on machines with no Vulkan driver.</summary>
public sealed class VulkanRenderBackendTests
{
    /// <summary>A tile drawn unscaled, a tile scaled up two times and a solid fill land on the same pixels in both backends.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuFrameMatchesTheCpuFrame()
    {
        var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        var gpuPixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
        using (var gpu = new VulkanRenderBackend(context))
        {
            gpu.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
            BackendParityFrame.Draw(gpu);
            gpu.ReadPixels(gpuPixels);
        }

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawOnCpu(), gpuPixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>Draws that overlap in a fading layer fade as one, as they do on the CPU backend, and a resize makes a new layer.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuLayersFadeAsOnTheCpu()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using var gpu = new VulkanRenderBackend(context);
        GpuBackendUnderTest under = new(gpu, gpu.ReadPixels, () => gpu.Size);
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(under);
        gpu.Resize(new(1, 1));
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(under);
    }
}
