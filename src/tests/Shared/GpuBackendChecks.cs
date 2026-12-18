// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Testing;

/// <summary>The checks every GPU backend must pass, run the same way against each.</summary>
internal static class GpuBackendChecks
{
    /// <summary>The number of rectangles that overflow the first vertex buffer.</summary>
    private const int ManyRects = 1000;

    /// <summary>A number of rectangles that overflows the buffer the first overflow made.</summary>
    private const int MoreRects = 2000;

    /// <summary>Checks that a tile drawn unscaled, a tile scaled up two times and a solid fill land on the CPU backend's pixels.</summary>
    /// <param name="gpu">A new backend.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task MatchesTheCpuFrame(GpuBackendUnderTest gpu)
    {
        var pixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
        gpu.Backend.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
        BackendParityFrame.Draw(gpu.Backend);
        gpu.ReadPixels(pixels);

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawOnCpu(), pixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>
    /// Checks that draws that overlap in a fading layer fade as one, as they do on the CPU backend, with clears and clips inside
    /// layers and a layer left open at the end of the frame. The frame is drawn twice, so the second draws into a layer made before.
    /// </summary>
    /// <param name="gpu">A new backend.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task FadesLayersAsTheCpuDoes(GpuBackendUnderTest gpu)
    {
        var pixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
        gpu.Backend.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
        BackendParityFrame.DrawLayers(gpu.Backend);
        gpu.ReadPixels(pixels);
        var first = BackendParityFrame.MaxDifference(BackendParityFrame.DrawLayersOnCpu(), pixels);
        BackendParityFrame.Draw(gpu.Backend);
        BackendParityFrame.DrawLayers(gpu.Backend);
        gpu.ReadPixels(pixels);

        await Assert.That(first).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawLayersOnCpu(), pixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>Checks that runs changing sampler and clip, a tile drawn again unchanged and after a write, and a frame bigger than the first vertex buffer all draw.</summary>
    /// <param name="gpu">A new backend.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task DrawsEdgeFrames(GpuBackendUnderTest gpu)
    {
        gpu.Backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        GpuEdgeFrames.DrawMixedRuns(gpu.Backend);
        GpuEdgeFrames.DrawManyRects(gpu.Backend, ManyRects);
        GpuEdgeFrames.DrawManyRects(gpu.Backend, MoreRects);

        await Assert.That(gpu.Backend.IsAlive).IsTrue();
    }

    /// <summary>
    /// Checks that a tile disposed after it was drawn into a frame and before the frame ends is left out of the frame, whether or not it
    /// had been uploaded, and that the backend goes on drawing live tiles after it.
    /// </summary>
    /// <param name="gpu">A new backend.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task SkipsTilesDisposedBeforeTheFrameEnds(GpuBackendUnderTest gpu)
    {
        const int green = 1;
        var pixels = new byte[GpuEdgeFrames.FrameSide * GpuEdgeFrames.FrameSide * sizeof(uint)];
        gpu.Backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));

        GpuEdgeFrames.DrawTileDisposedBeforeTheFrameEnds(gpu.Backend, uploadedBefore: false);
        gpu.ReadPixels(pixels);
        var neverUploaded = pixels[green];
        GpuEdgeFrames.DrawTileDisposedBeforeTheFrameEnds(gpu.Backend, uploadedBefore: true);
        gpu.ReadPixels(pixels);
        var uploaded = pixels[green];
        GpuEdgeFrames.DrawLiveRedTile(gpu.Backend);
        gpu.ReadPixels(pixels);

        // The frame is white where nothing is drawn, so a green of 255 means the tile was left out, and the red tile has none.
        using (Assert.Multiple())
        {
            await Assert.That(neverUploaded).IsEqualTo(byte.MaxValue);
            await Assert.That(uploaded).IsEqualTo(byte.MaxValue);
            await Assert.That(pixels[green]).IsEqualTo((byte)0);
            await Assert.That(gpu.Backend.IsAlive).IsTrue();
        }
    }

    /// <summary>Checks that a backend resized to nothing draws nothing, a bigger one draws again, and an unchanged size does nothing.</summary>
    /// <param name="gpu">A new backend.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task StopsDrawingWhileEmpty(GpuBackendUnderTest gpu)
    {
        gpu.Backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        gpu.Backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        gpu.Backend.Resize(default);
        GpuEdgeFrames.DrawManyRects(gpu.Backend, 1);
        var empty = gpu.Size();
        gpu.Backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        GpuEdgeFrames.DrawManyRects(gpu.Backend, 1);

        await Assert.That(empty.IsEmpty).IsTrue();
        await Assert.That(gpu.Size().Width).IsEqualTo(GpuEdgeFrames.FrameSide);
    }

    /// <summary>Checks that a disposed backend refuses every call, disposing twice is harmless, and a pass refuses a surface another backend made.</summary>
    /// <param name="gpu">A new backend, which the check disposes.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    internal static async Task RefusesWorkOnceDisposed(GpuBackendUnderTest gpu)
    {
        var backend = gpu.Backend;
        backend.Resize(new(GpuEdgeFrames.FrameSide, GpuEdgeFrames.FrameSide));
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        using var foreign = cpu.Surfaces.Create(1, 1);
        using var tile = backend.Surfaces.Create(GpuEdgeFrames.FrameSide, 1);
        var tooSmall = new byte[1];

        // A tile holds at least four bytes for each of its pixels.
        await Assert.That(tile.ByteSize).IsGreaterThanOrEqualTo(GpuEdgeFrames.FrameSide * sizeof(uint));
        LayoutRect area = new(0, 0, 1, 1);
        using (var pass = backend.BeginFrame())
        {
            await Assert.That(pass.Size.Width).IsEqualTo(GpuEdgeFrames.FrameSide);
            await Assert.That(() => pass.DrawSurface(foreign, area, smooth: false)).Throws<ArgumentException>();
        }

        await Assert.That(() => gpu.ReadPixels(tooSmall)).Throws<ArgumentOutOfRangeException>();
        Disposal.Twice(backend);

        await Assert.That(backend.IsAlive).IsFalse();
        await Assert.That(() => backend.BeginFrame()).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.Resize(new(1, 1))).Throws<ObjectDisposedException>();
        await Assert.That(() => gpu.ReadPixels(tooSmall)).Throws<ObjectDisposedException>();
    }
}
