// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Draws generated runs of frames on a Vulkan backend beside the CPU backend, with a window that takes dmabufs among the
/// steps. Skips without a Vulkan driver.
/// </summary>
public sealed class VulkanFrameSequenceFuzzTests
{
    /// <summary>Any run of frames draws what the CPU backend draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_MatchesTheCpuBackend()
    {
        using (var probe = VulkanContext.TryCreate())
        {
            if (probe is null)
            {
                Skip.Test("This machine has no Vulkan driver.");
                return;
            }
        }

        var checkedCases = 0;
        FrameSequences.Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(run);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Runs one sequence.</summary>
    /// <param name="run">The sequence.</param>
    /// <returns><see langword="true"/> when every compared frame matched.</returns>
    private static bool Run(FrameSequences.FrameRun run)
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            return false;
        }

        var gpu = new VulkanRenderBackend(context);
        return FrameSequences.Match(
            run,
            new(gpu, gpu.ReadPixels, () => gpu.Size),
            static backend => ((VulkanRenderBackend)backend).TryPresentToDmabufWindow(new RecordingDmabufWindow()));
    }
}
