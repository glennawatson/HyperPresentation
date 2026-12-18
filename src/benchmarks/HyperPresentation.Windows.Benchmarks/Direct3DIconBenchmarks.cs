// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures baked icons on the Direct3D 11 and Direct3D 12 render backends: a bar of tool buttons and a screen's first frame.</summary>
public class Direct3DIconBenchmarks
{
    /// <summary>The Direct3D 11 backend.</summary>
    private Direct3DRenderBackend _direct3D = null!;

    /// <summary>The bars drawn on the Direct3D 11 backend.</summary>
    private IconRig _direct3DRig = null!;

    /// <summary>The Direct3D 12 backend.</summary>
    private Direct3D12RenderBackend _direct3D12 = null!;

    /// <summary>The bars drawn on the Direct3D 12 backend.</summary>
    private IconRig _direct3D12Rig = null!;

    /// <summary>Creates the bars on each backend and warms the caches.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _direct3D = new();
        _direct3D.Resize(new(IconRig.FrameWidth, IconRig.FrameHeight));
        _direct3DRig = new(_direct3D, BakeTarget.Direct3D11);
        _direct3D12 = new();
        _direct3D12.Resize(new(IconRig.FrameWidth, IconRig.FrameHeight));
        _direct3D12Rig = new(_direct3D12, BakeTarget.Direct3D12);
    }

    /// <summary>Releases the bars and the backends.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _direct3DRig.Dispose();
        _direct3D12Rig.Dispose();
        _direct3D.Dispose();
        _direct3D12.Dispose();
    }

    /// <summary>Records the bar of glyph buttons and hands it to Direct3D 11.</summary>
    [Benchmark(Baseline = true)]
    public void Direct3DGlyphBarFrame() => _direct3DRig.GlyphBarFrame();

    /// <summary>Records the bar of buttons that show a baked icon and hands it to Direct3D 11.</summary>
    [Benchmark]
    public void Direct3DIconBarFrame() => _direct3DRig.IconBarFrame();

    /// <summary>Opens the screen, records its first frame with nothing cached and leaves, on Direct3D 11.</summary>
    [Benchmark]
    public void Direct3DOpenFirstFrameAndLeave() => _direct3DRig.OpenFirstFrameAndLeave();

    /// <summary>Records the bar of glyph buttons and hands it to Direct3D 12.</summary>
    [Benchmark]
    public void Direct3D12GlyphBarFrame() => _direct3D12Rig.GlyphBarFrame();

    /// <summary>Records the bar of buttons that show a baked icon and hands it to Direct3D 12.</summary>
    [Benchmark]
    public void Direct3D12IconBarFrame() => _direct3D12Rig.IconBarFrame();

    /// <summary>Opens the screen, records its first frame with nothing cached and leaves, on Direct3D 12.</summary>
    [Benchmark]
    public void Direct3D12OpenFirstFrameAndLeave() => _direct3D12Rig.OpenFirstFrameAndLeave();
}
