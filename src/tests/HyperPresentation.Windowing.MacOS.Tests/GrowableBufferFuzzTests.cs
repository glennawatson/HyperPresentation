// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes how the Metal vertex buffers grow, which needs no Mac.</summary>
public sealed class GrowableBufferFuzzTests
{
    /// <summary>The most vertices a fuzzed frame has.</summary>
    private const int MostVertices = 200_000;

    /// <summary>The longest run of frames.</summary>
    private const int LongestRun = 40;

    /// <summary>Verifies that for any sizes the next capacity is at least what is needed and the first capacity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task NextCapacity_AnySizes_CoversWhatIsNeeded()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Int).Sample(
            (current, needed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var next = GrowableBuffer.NextCapacity(current, needed);
                return next >= needed && next >= GrowableBuffer.FirstCapacity;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that over any run of frames the capacity covers each frame, never shrinks, and at most one buffer is alive at any time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Ensure_AnyRun_KeepsOneBufferThatCoversEachFrame()
    {
        var checkedCases = 0;
        Gen.Int[0, MostVertices].List[1, LongestRun].Sample(
            frames =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var log = new BufferLog();
                var factory = new FakeBufferFactory(log);
                FakeBuffer? buffer = null;
                var capacity = 0;
                var ok = true;
                foreach (var vertices in frames)
                {
                    var before = capacity;
                    _ = GrowableBuffer.Ensure(ref buffer, ref capacity, vertices, factory);
                    ok &= capacity >= vertices && capacity >= before && buffer?.Capacity == capacity && log.Live == 1;
                }

                return ok;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
