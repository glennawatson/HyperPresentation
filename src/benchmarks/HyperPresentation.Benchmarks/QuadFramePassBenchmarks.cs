// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures one frame's drawing calls through the shared quad pass.</summary>
public class QuadFramePassBenchmarks
{
    /// <summary>The rectangles and pictures of one frame.</summary>
    private const int Shapes = 500;

    /// <summary>A colour.</summary>
    private const uint Color = 0xFF102030U;

    /// <summary>The backend.</summary>
    private readonly Target _target = new();

    /// <summary>The picture drawn.</summary>
    private readonly Tile _tile = new();

    /// <summary>The shared pass.</summary>
    private IFramePass _shared = null!;

    /// <summary>Makes the pass.</summary>
    [GlobalSetup]
    public void Setup() => _shared = new QuadFramePass<Tile>(_target);

    /// <summary>Draws a frame through the shared pass.</summary>
    /// <returns>The shared pass, returned so the frame is not removed.</returns>
    [Benchmark]
    public IFramePass SharedPass() => Draw(_shared);

    /// <summary>Draws one frame.</summary>
    /// <param name="pass">The pass.</param>
    /// <returns>The pass that drew it.</returns>
    private IFramePass Draw(IFramePass pass)
    {
        LayoutRect area = new(0, 0, 1, 1);
        pass.Clear(Color);
        for (var i = 0; i < Shapes; i++)
        {
            pass.SetClip(area);
            pass.FillRect(area, Color);
            pass.DrawSurface(_tile, area, smooth: true);
            pass.ClearClip();
        }

        pass.Dispose();
        return pass;
    }

    /// <summary>A backend's picture.</summary>
    private sealed class Tile : IRenderSurface
    {
        /// <inheritdoc/>
        public int Width => 1;

        /// <inheritdoc/>
        public int Height => 1;

        /// <inheritdoc/>
        public long ByteSize => 0;

        /// <inheritdoc/>
        public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => false;

        /// <inheritdoc/>
        public void Dispose()
        {
            // The surface holds nothing.
        }
    }

    /// <summary>A backend whose shown frame only starts the next one.</summary>
    private sealed class Target : IQuadFrameTarget<Tile>
    {
        /// <summary>The frame's side.</summary>
        private const int Side = 100;

        /// <inheritdoc/>
        public SurfaceSize Size => new(Side, Side);

        /// <inheritdoc/>
        public QuadBatcher<Tile> Quads { get; } = new();

        /// <inheritdoc/>
        public void Present() => Quads.Reset();
    }
}
