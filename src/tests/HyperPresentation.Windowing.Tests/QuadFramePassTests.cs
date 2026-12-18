// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the frame pass the backends that draw quads share.</summary>
public sealed class QuadFramePassTests
{
    /// <summary>Half an opacity.</summary>
    private const double Half = 0.5;

    /// <summary>A colour.</summary>
    private const uint Color = 0xFF102030;

    /// <summary>Verifies each call adds its quads to the backend's, and disposing shows the frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calls_ReachTheBackendsQuads()
    {
        var target = new Target();
        var tile = new Tile();
        var pass = new QuadFramePass<Tile>(target);
        LayoutRect area = new(0, 0, 1, 1);

        var size = pass.Size;
        pass.Clear(Color);
        pass.SetClip(area);
        pass.FillRect(area, Color);
        pass.ClearClip();
        pass.DrawSurface(tile, area, smooth: true);
        pass.SetOpacity(Half);
        pass.FillRect(area, Color);
        pass.SetOpacity(1);
        pass.Dispose();

        await Assert.That(size).IsEqualTo(target.Size);
        await Assert.That(target.Presented).IsEqualTo(1);
        await Assert.That(target.Quads.Batches[0].IsClear).IsTrue();
        await Assert.That(target.Quads.Batches.ToArray().Any(batch => ReferenceEquals(batch.Tile, tile))).IsTrue();
        await Assert.That(target.Quads.Batches.ToArray().Any(static batch => batch.Layer == QuadLayer.End)).IsTrue();
    }

    /// <summary>Verifies a picture another backend made is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawSurface_OfAnotherBackend_IsRefused()
    {
        var pass = new QuadFramePass<Tile>(new Target());

        await Assert.That(() => pass.DrawSurface(new ForeignSurface(), default, smooth: false)).Throws<ArgumentException>();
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

    /// <summary>A backend that only counts the frames shown.</summary>
    private sealed class Target : IQuadFrameTarget<Tile>
    {
        /// <summary>The frame's side.</summary>
        private const int Side = 100;

        /// <inheritdoc/>
        public SurfaceSize Size => new(Side, Side);

        /// <inheritdoc/>
        public QuadBatcher<Tile> Quads { get; } = new();

        /// <summary>Gets the frames shown.</summary>
        public int Presented { get; private set; }

        /// <inheritdoc/>
        public void Present() => Presented++;
    }
}
