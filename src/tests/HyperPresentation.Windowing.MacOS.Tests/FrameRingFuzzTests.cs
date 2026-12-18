// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes the Metal frame ring with random frames, GPU completions and waits, which needs no Mac.</summary>
public sealed class FrameRingFuzzTests
{
    /// <summary>The steps of a run: draw a frame, let the GPU finish its oldest frame, or wait for a frame's resources.</summary>
    private const int StepKinds = 3;

    /// <summary>The longest run of steps.</summary>
    private const int LongestRun = 80;

    /// <summary>
    /// Verifies that for any run of frames, completions and waits no hold is given back early or twice, at most the slot count is
    /// held, a wait leaves its frame finished, and a drain leaves nothing held.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_NeverReleasesEarlyAndNeverHoldsMoreThanTheSlots()
    {
        var checkedCases = 0;
        var step = Gen.Select(Gen.Int[0, StepKinds - 1], Gen.Int[0, LongestRun], static (kind, pick) => new FrameStep(kind, pick));
        step.List[1, LongestRun].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RunHolds(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs a list of steps against a ring and a stand-in GPU and checks what must always hold.</summary>
    /// <param name="steps">The step kind and a number the step uses to pick a frame.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool RunHolds(List<FrameStep> steps)
    {
        var gpu = new FakeGpu();
        var fences = new FakeFences(gpu);
        var ring = new FrameRing();
        nint submitted = 0;
        nint finishedUpTo = 0;
        var ok = true;
        foreach (var (kind, pick) in steps)
        {
            switch (kind)
            {
                case 0:
                {
                    ring.Acquire(fences);
                    submitted++;
                    ring.Submit(fences, submitted);
                    break;
                }

                case 1:
                {
                    // The GPU runs a queue's buffers in order, so the oldest unfinished frame finishes first.
                    if (finishedUpTo < submitted)
                    {
                        finishedUpTo++;
                        gpu.Finish(finishedUpTo);
                    }

                    break;
                }

                default:
                {
                    if (submitted > 0)
                    {
                        var serial = (pick % submitted) + 1;
                        ring.WaitFor(fences, serial);
                        ok &= gpu.IsFinished(serial) || serial > submitted;
                    }

                    break;
                }
            }

            ok &= ring.Held <= FrameRing.Slots && gpu.Violations == 0;
        }

        ring.Drain(fences);
        return ok && ring.Held == 0 && gpu.HoldsOut == 0 && gpu.Retains == gpu.Releases && gpu.Retains == (int)submitted;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">0 draws a frame, 1 lets the GPU finish its oldest frame, anything else waits for a frame's resources.</param>
    /// <param name="Pick">A number that picks which frame a wait is for.</param>
    private sealed record FrameStep(int Kind, int Pick);
}
