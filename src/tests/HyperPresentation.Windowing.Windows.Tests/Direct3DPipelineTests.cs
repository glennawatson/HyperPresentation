// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drives the Direct3D 11 pipeline directly, to reach the failures a backend never provokes. These run only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DPipelineTests
{
    /// <summary>The side of the frames in pixels.</summary>
    private const int Side = 8;

    /// <summary>
    /// A number of vertices that Direct3D cannot make a buffer for: the buffer's size in bytes, 20 for each vertex, wraps to 0 in 32 bits,
    /// and a buffer of no bytes is refused.
    /// </summary>
    private const int VerticesOfNoBytes = 1 << 30;

    /// <summary>A number of vertices that is more than the first vertex buffer holds and fits a buffer Direct3D makes.</summary>
    private const int MoreThanTheFirstBuffer = 5_000;

    /// <summary>A few vertices, which fit the first vertex buffer.</summary>
    private const int FewVertices = 6;

    /// <summary>Verifies that a vertex buffer Direct3D refuses to make leaves the old buffer in place, so the next frame draws instead of reading a missing buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BeginFrame_BufferRefused_KeepsTheOldBuffer()
    {
        using var device = new Direct3DDevice(0);
        device.Resize(Side, Side);
        using var pipeline = Direct3DPipeline.Create(device);

        var refused = BeginFrameWithTooManyVertices(pipeline);
        pipeline.BeginFrame(new QuadVertex[FewVertices]);
        device.Present();

        await Assert.That(refused).IsTrue();
    }

    /// <summary>Verifies that a frame with more vertices than the first buffer holds replaces it with a larger one and draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BeginFrame_MoreVerticesThanTheFirstBuffer_MakesALargerBuffer()
    {
        using var device = new Direct3DDevice(0);
        device.Resize(Side, Side);
        using var pipeline = Direct3DPipeline.Create(device);

        pipeline.BeginFrame(new QuadVertex[MoreThanTheFirstBuffer]);
        pipeline.BeginFrame(new QuadVertex[FewVertices]);
        device.Present();

        await Assert.That(device.Width).IsEqualTo(Side);
    }

    /// <summary>Starts a frame whose vertices need a buffer Direct3D refuses, and says whether it was refused with the exception a refusal gives.</summary>
    /// <param name="pipeline">The pipeline.</param>
    /// <returns><see langword="true"/> when the frame was refused with <see cref="InvalidOperationException"/>.</returns>
    private static bool BeginFrameWithTooManyVertices(Direct3DPipeline pipeline)
    {
        // The pipeline checks the size of the buffer before it reads a vertex, so one vertex stands for all of them.
        var vertex = default(QuadVertex);
        var many = MemoryMarshal.CreateReadOnlySpan(ref vertex, VerticesOfNoBytes);
        try
        {
            pipeline.BeginFrame(many);
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
