// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Draws the same frame with the CPU backend and the Direct3D 12 backend and compares the pixels. On Windows without a GPU the software rasteriser stands in.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Direct3D12RenderBackendTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Direct3D 12 only runs on Windows.";

    /// <summary>The number of rectangles that overflow the first vertex buffer.</summary>
    private const int ManyRects = 1000;

    /// <summary>A number of rectangles that overflows the buffer the first overflow made.</summary>
    private const int MoreRects = 2000;

    /// <summary>The number of tiles that overflow the first view heap.</summary>
    private const int ManyTiles = 1100;

    /// <summary>The side of the first, smaller frame of the resize test.</summary>
    private const int SmallFrameSize = BackendParityFrame.FrameSize - BackendParityFrame.Tolerance;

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

        var gpuPixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
        using (var gpu = new Direct3D12RenderBackend())
        {
            gpu.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
            BackendParityFrame.Draw(gpu);
            gpu.ReadPixels(gpuPixels);
        }

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawOnCpu(), gpuPixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>The same backend draws a second frame after a resize, which reuses its pipeline and uploads again.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SecondFrameAfterResizeMatchesTheCpuFrame()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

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
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var gpu = new Direct3D12RenderBackend();
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        GpuEdgeFrames.DrawMixedRuns(gpu);
        GpuEdgeFrames.DrawManyRects(gpu, ManyRects);
        GpuEdgeFrames.DrawManyRects(gpu, MoreRects);
        GpuEdgeFrames.DrawManyTiles(gpu, ManyTiles);

        await Assert.That(gpu.IsAlive).IsTrue();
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

        using var gpu = new Direct3D12RenderBackend();
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        gpu.Resize(default);
        GpuEdgeFrames.DrawManyRects(gpu, 1);
        var empty = gpu.Size;
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        GpuEdgeFrames.DrawManyRects(gpu, 1);

        await Assert.That(empty.IsEmpty).IsTrue();
        await Assert.That(gpu.Size.Width).IsEqualTo(GpuEdgeFrames.FrameSide);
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

        var gpu = new Direct3D12RenderBackend();
        gpu.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        using var foreign = cpu.Surfaces.Create(1, 1);
        var tooSmall = new byte[1];
        LayoutRect area = new(0, 0, 1, 1);
        using (var pass = gpu.BeginFrame())
        {
            await Assert.That(pass.Size.Width).IsEqualTo(GpuEdgeFrames.FrameSide);
            await Assert.That(() => pass.DrawSurface(foreign, area, smooth: false)).Throws<ArgumentException>();
        }

        await Assert.That(() => gpu.ReadPixels(tooSmall)).Throws<ArgumentOutOfRangeException>();
        gpu.Dispose();
        gpu.Dispose();

        await Assert.That(gpu.IsAlive).IsFalse();
        await Assert.That(() => gpu.BeginFrame()).Throws<ObjectDisposedException>();
        await Assert.That(() => gpu.Resize(new(1, 1))).Throws<ObjectDisposedException>();
        await Assert.That(() => gpu.ReadPixels(tooSmall)).Throws<ObjectDisposedException>();
    }
}
