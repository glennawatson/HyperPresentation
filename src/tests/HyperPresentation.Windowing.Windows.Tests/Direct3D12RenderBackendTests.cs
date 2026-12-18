// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Draws the same frame with the CPU backend and the Direct3D 12 backend and compares the pixels. On Windows without a GPU the software rasteriser stands in.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12RenderBackendTests
{
    /// <summary>The DXGI result that says the graphics device was removed (DXGI_ERROR_DEVICE_REMOVED).</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>The number of tiles that overflow the first view heap.</summary>
    private const int ManyTiles = 1100;

    /// <summary>The side of the first, smaller frame of the resize test.</summary>
    private const int SmallFrameSize = BackendParityFrame.FrameSize - BackendParityFrame.Tolerance;

    /// <summary>A tile drawn unscaled, a tile scaled up two times and a solid fill land on the same pixels in both backends.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuFrameMatchesTheCpuFrame()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.MatchesTheCpuFrame(UnderTest(gpu));
    }

    /// <summary>Draws that overlap in a fading layer fade as one, as they do on the CPU backend, and a resize makes a new layer.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuLayersFadeAsOnTheCpu()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(UnderTest(gpu));
        gpu.Resize(new(1, 1));
        await GpuBackendChecks.FadesLayersAsTheCpuDoes(UnderTest(gpu));
    }

    /// <summary>The same backend draws a second frame after a resize, which reuses its pipeline and uploads again.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SecondFrameAfterResizeMatchesTheCpuFrame()
    {
        var gpuPixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
        using (var gpu = new Direct3D12RenderBackend())
        {
            gpu.Resize(new(SmallFrameSize, SmallFrameSize));
            BackendParityFrame.Draw(gpu);
            gpu.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
            BackendParityFrame.Draw(gpu);
            gpu.ReadPixels(gpuPixels);
        }

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawOnCpu(), gpuPixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>Runs that change sampler and clip, a tile drawn again unchanged and after a write, and frames bigger than the first buffers and view heap all draw.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EdgeFramesDraw()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.DrawsEdgeFrames(UnderTest(gpu));
        GpuEdgeFrames.DrawManyTiles(gpu, ManyTiles);

        await Assert.That(gpu.IsAlive).IsTrue();
    }

    /// <summary>A backend resized to nothing draws nothing, a bigger one draws again, and an unchanged size does nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ResizeToNothingStopsDrawingUntilItGrowsAgain()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.StopsDrawingWhileEmpty(UnderTest(gpu));
    }

    /// <summary>A disposed backend refuses every call, disposing twice is harmless, and a pass refuses a surface another backend made.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DisposedBackendRefusesWork()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.RefusesWorkOnceDisposed(UnderTest(gpu));
    }

    /// <summary>A tile disposed after it is drawn and before its frame ends is left out of the frame, uploaded or not, and the backend goes on drawing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TileDisposedBeforeTheFrameEnds_IsLeftOut()
    {
        using var gpu = new Direct3D12RenderBackend();
        await GpuBackendChecks.SkipsTilesDisposedBeforeTheFrameEnds(UnderTest(gpu));
    }

    /// <summary>A lost device turns the backend dead and drops its frames, while the window may still resize it and ask for frames.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LostDevice_DropsFramesAndTurnsTheBackendDead()
    {
        using var gpu = new Direct3D12RenderBackend();
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        gpu.Device.Shown(DeviceRemoved);
        var alive = gpu.IsAlive;
        gpu.Resize(new(GpuEdgeFrames.FrameSide + 1, GpuEdgeFrames.FrameSide));
        GpuEdgeFrames.DrawManyRects(gpu, 1);

        using (Assert.Multiple())
        {
            await Assert.That(alive).IsFalse();
            await Assert.That(gpu.Size.Width).IsEqualTo(GpuEdgeFrames.FrameSide + 1);
            await Assert.That(() => gpu.ReadPixels(new byte[GpuEdgeFrames.FrameSide * GpuEdgeFrames.FrameSide * sizeof(uint)])).Throws<ObjectDisposedException>();
        }
    }

    /// <summary>Wraps a backend with its read-back and size.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>The backend under test.</returns>
    private static GpuBackendUnderTest UnderTest(Direct3D12RenderBackend gpu) => new(gpu, gpu.ReadPixels, () => gpu.Size);
}
