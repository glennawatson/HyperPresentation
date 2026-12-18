// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperCodecs;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the part of a media player's frame that runs for every picture, after a decoder has made it: the conversion to premultiplied blue,
/// green, red and alpha bytes, the handoff to the presentation, the upload to the surface and the draw. The CPU and GPU render backends run the
/// same steps, which is what the player's CPU and GPU modes share; the modes differ in which decoder makes the picture, which needs a hardware
/// decoder and a video the benchmark does not ship, so the decode is not here.
/// </summary>
public class MediaPlayerBenchmarks
{
    /// <summary>The seconds each picture is shown.</summary>
    private const double FrameSeconds = 0.04;

    /// <summary>The smaller picture size, in pixels wide.</summary>
    private const int SmallWidth = 640;

    /// <summary>The smaller picture size, in pixels high.</summary>
    private const int SmallHeight = 360;

    /// <summary>The larger picture size, in pixels wide.</summary>
    private const int LargeWidth = 1920;

    /// <summary>The larger picture size, in pixels high.</summary>
    private const int LargeHeight = 1080;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The Vulkan backend, or <see langword="null"/> on a machine with no Vulkan driver.</summary>
    private VulkanRenderBackend? _gpu;

    /// <summary>The decoder's output.</summary>
    private VideoFrame _picture = null!;

    /// <summary>The slot a decoded picture goes into.</summary>
    private MediaPictureSlot _slot = null!;

    /// <summary>The presentation the CPU backend shows.</summary>
    private VideoPresentation _cpuPresentation = null!;

    /// <summary>The presentation the GPU backend shows.</summary>
    private VideoPresentation _gpuPresentation = null!;

    /// <summary>Gets or sets whether the picture is the larger size.</summary>
    [Params(false, true)]
    public bool Large { get; set; }

    /// <summary>Creates the backends, the picture and the presentations, and presents one picture on each so the buffers and surfaces exist.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var width = Large ? LargeWidth : SmallWidth;
        var height = Large ? LargeHeight : SmallHeight;
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(width, height));
        _picture = new(width, height, 0);
        _slot = new();
        _cpuPresentation = new(static () => { });
        _gpuPresentation = new(static () => { });
        FillAndShow();
        PresentCpu();
    }

    /// <summary>Releases the backends, the presentations and the slot.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _slot.Release();
        _cpuPresentation.Dispose();
        _gpuPresentation.Dispose();
        _cpu.Dispose();
        _gpu?.Dispose();
    }

    /// <summary>Converts a decoded picture and hands it to a presentation, the part both modes share before any upload.</summary>
    [Benchmark(Baseline = true)]
    public void FillAndShow()
    {
        _slot.Fill(_picture, MediaCodec.H264, FrameSeconds, CancellationToken.None);
        _slot.Show(_cpuPresentation);
    }

    /// <summary>Presents one picture on the CPU backend: convert, hand over, upload to the surface and draw it.</summary>
    [Benchmark]
    public void PresentCpu() => Present(_cpu, _cpuPresentation);

    /// <summary>Presents one picture on the GPU backend: convert, hand over, upload to the surface once and draw it.</summary>
    [Benchmark]
    public void PresentGpu()
    {
        // The GPU is opened on the first call, so a run that filters this benchmark out never touches the GPU.
        if (_gpu is null && VulkanContext.TryCreate() is { } context)
        {
            _gpu = new(context);
            _gpu.Resize(new(Large ? LargeWidth : SmallWidth, Large ? LargeHeight : SmallHeight));

            // Two pictures make the buffers the presentation and the backend keep, so a measured picture only reuses them.
            Present(_gpu, _gpuPresentation);
            Present(_gpu, _gpuPresentation);
        }

        if (_gpu is { } gpu)
        {
            Present(gpu, _gpuPresentation);
        }
    }

    /// <summary>Converts a picture, hands it over, and draws it on a backend.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="presentation">The presentation the backend shows.</param>
    private void Present(IRenderBackend backend, VideoPresentation presentation)
    {
        _slot.Fill(_picture, MediaCodec.H264, FrameSeconds, CancellationToken.None);
        _slot.Show(presentation);
        using var pass = backend.BeginFrame();
        if (presentation.GetSurface(backend.Surfaces) is { } surface)
        {
            pass.DrawSurface(surface, new(0, 0, surface.Width, surface.Height), false);
        }
    }
}
