// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Replaces the GPU images a Wayland window shares, before and after the compositor answers, in generated runs.</summary>
[NotInParallel]
public sealed class WaylandDmabufPoolFuzzTests
{
    /// <summary>The width of a frame.</summary>
    private const int FrameWidth = 64;

    /// <summary>The height of a frame.</summary>
    private const int FrameHeight = 32;

    /// <summary>The bytes in each line of a frame.</summary>
    private const int FrameStride = FrameWidth * 4;

    /// <summary>The most frames the window keeps.</summary>
    private const int MostFrames = 4;

    /// <summary>The most sets of frames in a run.</summary>
    private const int MostSets = 5;

    /// <summary>The name of the request that lets go of a params object.</summary>
    private const string DestroyRequest = "zwp_linux_buffer_params_v1.destroy";

    /// <summary>Verifies every buffer asked for is let go of once answered, and only the newest frames are used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrameSets_KeepsOnlyTheNewest()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
            return;
        }

        var checkedCases = 0;
        var sets = Gen.Select(Gen.Int[0, MostFrames], Gen.Bool, static (count, pumped) => new FrameSet(count, pumped)).Array[1, MostSets];
        Gen.Select(Gen.Bool, sets).Sample(
            (refused, run) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Replace(refused, run);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Shares the sets of frames in turn and then waits for every answer.</summary>
    /// <param name="refused">Whether the compositor refuses every buffer.</param>
    /// <param name="run">The sets.</param>
    /// <returns><see langword="true"/> when every request was let go of and the frames offered are right.</returns>
    private static bool Replace(bool refused, FrameSet[] run)
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDmabuf = true, DmabufAnswer = refused ? FakeDmabufAnswer.Failed : FakeDmabufAnswer.Created });
        IDmabufWindow window = harness.Window;
        var asked = 0;
        foreach (var set in run)
        {
            var frames = new DmabufFrame[set.Count];
            for (var i = 0; i < frames.Length; i++)
            {
                frames[i] = new(WaylandNative.MemfdCreate("hyperpresentation-frame", 0), FrameWidth, FrameHeight, FrameStride, 0);
            }

            _ = window.SetFrames(frames);
            asked += set.Count;
            if (set.Pumped)
            {
                _ = harness.Flush();
            }
        }

        return harness.PumpUntil(() => harness.Compositor.Count(DestroyRequest) >= asked)
            && harness.Flush()
            && window.TakeFreeFrame() == (!refused && run[^1].Count > 0 ? 0 : -1);
    }

    /// <summary>One set of frames.</summary>
    /// <param name="Count">How many frames.</param>
    /// <param name="Pumped">Whether the compositor's answers are read before the next set.</param>
    private sealed record FrameSet(int Count, bool Pumped);
}
