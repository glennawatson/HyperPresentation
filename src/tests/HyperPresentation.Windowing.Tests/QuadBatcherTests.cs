// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how quads are gathered into runs: clears, the runs a change of texture or sampler starts, growth, and reset.</summary>
public sealed class QuadBatcherTests
{
    /// <summary>The colour of every quad.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The size of a quad, in pixels.</summary>
    private const int Size = 10;

    /// <summary>The vertices of one quad.</summary>
    private const int QuadVertices = 6;

    /// <summary>The runs a clear and a quad make.</summary>
    private const int TwoRuns = 2;

    /// <summary>The runs three changes of tile or sampler make among four quads.</summary>
    private const int ThreeRuns = 3;

    /// <summary>More quads than the first array holds vertices for.</summary>
    private const int ManyQuads = 800;

    /// <summary>Verifies that a clear is a run of its own, and a quad after it starts another.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AClear_IsARunOfItsOwn()
    {
        var batcher = new QuadBatcher<string>();

        batcher.AddClear(White);
        batcher.AddQuad(null, smooth: false, new(0, 0, Size, Size), White);

        await Assert.That(batcher.Batches.Length).IsEqualTo(TwoRuns);
        await Assert.That(batcher.Batches[0].IsClear).IsTrue();
        await Assert.That(batcher.Batches[0].Color).IsEqualTo(White);
        await Assert.That(batcher.Batches[1].IsClear).IsFalse();
    }

    /// <summary>Verifies that a change of tile or of sampler starts a run, and the same tile and sampler join one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ATileOrSamplerChange_StartsARun()
    {
        var batcher = new QuadBatcher<string>();
        var area = new HyperPresentation.Core.Layout.LayoutRect(0, 0, Size, Size);

        batcher.AddQuad("a", smooth: false, area, White);
        batcher.AddQuad("a", smooth: false, area, White);
        batcher.AddQuad("a", smooth: true, area, White);
        batcher.AddQuad("b", smooth: true, area, White);

        await Assert.That(batcher.Batches.Length).IsEqualTo(ThreeRuns);
        await Assert.That(batcher.Batches[0].Count).IsEqualTo(QuadVertices + QuadVertices);
    }

    /// <summary>Verifies that more quads than the first array holds grow it, keeping every vertex, and a reset starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManyQuads_GrowTheArray_AndResetEmptiesIt()
    {
        var batcher = new QuadBatcher<string>();
        var area = new HyperPresentation.Core.Layout.LayoutRect(0, 0, Size, Size);

        for (var i = 0; i < ManyQuads; i++)
        {
            batcher.AddQuad(null, smooth: false, area, White);
        }

        var vertices = batcher.Vertices.Length;
        var runs = batcher.Batches.Length;
        batcher.Reset();

        await Assert.That(vertices).IsEqualTo(ManyQuads * QuadVertices);
        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(batcher.Vertices.Length).IsEqualTo(0);
        await Assert.That(batcher.Batches.Length).IsEqualTo(0);
    }
}
