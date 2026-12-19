// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fails the making of a larger view heap and checks the pipeline is not left believing it has room. Skips off Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12HeapFailureFuzzTests
{
    /// <summary>The most replacements in one run.</summary>
    private const int MostSteps = 16;

    /// <summary>The fewest views no driver can hold in one heap.</summary>
    private const int TooManyViews = 1 << 30;

    /// <summary>The most views a frame here needs.</summary>
    private const int MostViews = 8;

    /// <summary>Verifies that any run of replacements, failing ones included, lets go of each object once and holds nothing after a failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFailingReplacement_LeavesNothingHeld()
    {
        var checkedCases = 0;
        Gen.Bool.Array[1, MostSteps].Sample(
            fails =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Runs(fails);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a pipeline whose larger heap could not be made makes a new one for the next frame, however small.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameAfterAFailedHeap_HasAHeapAgain()
    {
        using var device = new Direct3D12Device(0);
        device.Resize(MostViews, MostViews);
        var checkedCases = 0;
        Gen.Select(Gen.Int[TooManyViews, int.MaxValue], Gen.Int[1, MostViews]).Sample(
            (tooMany, views) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var pipeline = Direct3D12Pipeline.Create(device);
                var refused = Refused(pipeline, tooMany);
                pipeline.Reserve(0, views);
                device.BeginFrame();
                pipeline.BeginFrame([]);
                device.EndFrame();
                return refused;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether a heap of this many views is refused.</summary>
    /// <param name="pipeline">The pipeline.</param>
    /// <param name="views">The views.</param>
    /// <returns>Whether it threw.</returns>
    private static bool Refused(Direct3D12Pipeline pipeline, int views)
    {
        try
        {
            pipeline.Reserve(0, views);
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Replaces a held object once for each step, failing where the step says.</summary>
    /// <param name="fails">Which steps fail.</param>
    /// <returns>Whether every object was let go of once and a failure left nothing held.</returns>
    private static bool Runs(bool[] fails)
    {
        StandIn? held = null;
        var made = new List<StandIn>();
        foreach (var failing in fails)
        {
            try
            {
                Direct3D12PipelineParts.Replace(ref held, failing, static refuse => refuse ? throw new InvalidOperationException("No memory.") : new StandIn());
                made.Add(held!);
            }
            catch (InvalidOperationException)
            {
                if (held is not null)
                {
                    return false;
                }
            }
        }

        return made.TrueForAll(one => one.Disposals == (ReferenceEquals(one, held) ? 0 : 1));
    }

    /// <summary>An object that counts how often it is let go of.</summary>
    private sealed class StandIn : IDisposable
    {
        /// <summary>Gets the times it was disposed.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => Disposals++;
    }
}
