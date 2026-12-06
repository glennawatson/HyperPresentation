// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Text;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures mask and surface output for the same antialiased outline with warmed scratch storage.</summary>
public class OutlineRasterizerBenchmarks
{
    /// <summary>The output dimensions, in pixels.</summary>
    private const int Side = 48;

    /// <summary>The distance from an edge of the icon to a diagonal corner.</summary>
    private const float Near = 7.5F;

    /// <summary>The opposite diagonal corner.</summary>
    private const float Far = Side - Near;

    /// <summary>The color of the drawn icon.</summary>
    private const uint Ink = 0xCC2854A0;

    /// <summary>The icon contours.</summary>
    private readonly OutlineEdge[] _edges =
    [
        new(Near, 0, Side, Near), new(Side, Near, Far, Side), new(Far, Side, 0, Far), new(0, Far, Near, 0),
        new(Near, Near, Near, Far), new(Near, Far, Far, Far), new(Far, Far, Far, Near), new(Far, Near, Near, Near),
    ];

    /// <summary>The reusable rasterizer.</summary>
    private readonly OutlineRasterizer _rasterizer = new();

    /// <summary>The reusable mask.</summary>
    private readonly byte[] _mask = new byte[Side * Side];

    /// <summary>The reusable surface.</summary>
    private CpuPixelSurface _surface = null!;

    /// <summary>Prepares both output paths before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _surface = new(Side, Side);
        WriteMask();
        _ = WriteSurface();
    }

    /// <summary>Releases the surface.</summary>
    [GlobalCleanup]
    public void Cleanup() => _surface.Dispose();

    /// <summary>Draws the outline into a reusable byte mask.</summary>
    [Benchmark(Baseline = true)]
    public void WriteMask() => _rasterizer.WriteMask(_edges, Side, Side, _mask, Side);

    /// <summary>Draws the same outline into an existing backend surface.</summary>
    /// <returns>Whether the surface accepted the pixels.</returns>
    [Benchmark]
    public bool WriteSurface() => _rasterizer.WriteSurface(_surface, _edges, Ink);
}
