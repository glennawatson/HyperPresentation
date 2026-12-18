// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockFlow"/> with any steps of measuring, dropping and rebuilding.</summary>
public sealed class BlockFlowFuzzTests
{
    /// <summary>The most blocks in a flow.</summary>
    private const int MostBlocks = 12;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 20;

    /// <summary>The widest a block is wrapped to.</summary>
    private const double Widest = 300;

    /// <summary>What adding heights may be out by.</summary>
    private const double Rounding = 0.000001;

    /// <summary>Verifies that the tops are the sum of the heights, each place is found in its own block, and only measured blocks have lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Flow_AnySteps_KeepsTopsHeightsAndLinesTogether()
    {
        var checkedCases = 0;
        var steps = Gen.Select(Gen.Bool, Gen.Int[0, MostBlocks - 1], Gen.String, static (measure, index, text) => new StepRecord(measure, index, text));
        Gen.Select(Gen.Int[0, MostBlocks], steps.Array[0, MostSteps], Gen.Double[1, Widest]).Sample(
            (count, taken, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var flow = new BlockFlow();
                flow.Reset(count);
                var lined = new bool[count];
                foreach (var step in taken)
                {
                    if (step.Index >= count)
                    {
                        continue;
                    }

                    if (step.Measure)
                    {
                        flow.Measure(look, TextTypography.Default, width, step.Index, new(step.Text));
                    }
                    else
                    {
                        flow.Drop(step.Index);
                    }

                    lined[step.Index] = step.Measure;
                }

                _ = flow.Rebuild(look, TextTypography.Default);
                var held = flow.Count == count && Stacked(flow, lined);
                flow.Forget();
                return held && Enumerable.Range(0, count).All(i => flow.LinesOf(i) is null) && (count != 0 || flow.IndexAt(width) == -1);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether each block starts where the one before ends, and is found at its middle.</summary>
    /// <param name="flow">The flow.</param>
    /// <param name="lined">Whether each block holds lines.</param>
    /// <returns>Whether it does.</returns>
    private static bool Stacked(BlockFlow flow, bool[] lined)
    {
        for (var i = 0; i < lined.Length; i++)
        {
            var height = flow.HeightOf(i);
            var next = flow.TopOf(i) + height;
            if (Math.Abs(flow.TopOf(i + 1) - next) > Rounding || (flow.LinesOf(i) is not null) != lined[i] || (height > 1 && flow.IndexAt(flow.TopOf(i) + 1) != i))
            {
                return false;
            }
        }

        return Math.Abs(flow.Total - flow.TopOf(lined.Length)) <= Rounding;
    }

    /// <summary>One step against a flow.</summary>
    /// <param name="Measure">Whether it measures rather than drops.</param>
    /// <param name="Index">The block.</param>
    /// <param name="Text">The block's text.</param>
    private readonly record struct StepRecord(bool Measure, int Index, string Text);
}
