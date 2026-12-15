// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Draws the same frame with the CPU backend and the Direct3D backend and compares the pixels. On Windows without a GPU the software rasteriser stands in.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DRenderBackendTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Direct3D only runs on Windows.";

    /// <summary>A tile drawn unscaled, a tile scaled up two times and a solid fill land on the same pixels in both backends.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuFrameMatchesTheCpuFrame()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3DRenderBackend();
        await GpuBackendChecks.MatchesTheCpuFrame(UnderTest(gpu));
    }

    /// <summary>Draws that overlap in a fading layer fade as one, as they do on the CPU backend, and a resize makes a new layer.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuLayersFadeAsOnTheCpu()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3DRenderBackend();
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(UnderTest(gpu));
        gpu.Resize(new(1, 1));
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(UnderTest(gpu));
    }

    /// <summary>Runs that change sampler and clip, a tile drawn again unchanged and after a write, and a frame bigger than the first vertex buffer all draw.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EdgeFramesDraw()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3DRenderBackend();
        await GpuBackendChecks.DrawsEdgeFrames(UnderTest(gpu));
    }

    /// <summary>A backend resized to nothing draws nothing, a bigger one draws again, and an unchanged size does nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ResizeToNothingStopsDrawingUntilItGrowsAgain()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3DRenderBackend();
        await GpuBackendChecks.StopsDrawingWhileEmpty(UnderTest(gpu));
    }

    /// <summary>A disposed backend refuses every call, disposing twice is harmless, and a pass refuses a surface another backend made.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DisposedBackendRefusesWork()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3DRenderBackend();
        await GpuBackendChecks.RefusesWorkOnceDisposed(UnderTest(gpu));
    }

    /// <summary>A tile whose view Direct3D made keeps its texture, and one whose view it refused is reported. This touches no GPU, so it runs everywhere.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TileViewRefusalIsReported()
    {
        const int refused = unchecked((int)0x80070057);

        await Assert.That(static () => KeepTexture(0)).ThrowsNothing();
        await Assert.That(static () => KeepTexture(refused)).Throws<InvalidOperationException>();
    }

    /// <summary>Wraps a backend with its read-back and size.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>The backend under test.</returns>
    private static GpuBackendUnderTest UnderTest(Direct3DRenderBackend gpu) => new(gpu, gpu.ReadPixels, () => gpu.Size);

    /// <summary>Checks a view result for a tile with no texture, which needs nothing released.</summary>
    /// <param name="made">The view result.</param>
    private static void KeepTexture(int made) => Direct3DRenderBackend.KeepTextureIfViewed(made, 0);
}
