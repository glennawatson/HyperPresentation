// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list works out where each block stands, from the heights measured and an estimate for the rest.</summary>
public sealed class BlockFlowTests
{
    /// <summary>A column wide enough for the sample paragraph on one line.</summary>
    private const double Wide = 2_000;

    /// <summary>A column that breaks the sample paragraph over several lines.</summary>
    private const double Narrow = 90;

    /// <summary>The blocks of a flow.</summary>
    private const int Three = 3;

    /// <summary>The most blocks a generated flow has.</summary>
    private const int MostBlocks = 20;

    /// <summary>Checks a flow with nothing measured guesses the height of each block, and a rebuild with nothing new changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rebuild_GuessesBlocksNotYetMeasured()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var flow = new BlockFlow();
        flow.Reset(Three);

        var first = flow.Rebuild(look, TextTypography.Default);
        var again = flow.Rebuild(look, TextTypography.Default);

        await Assert.That(first).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(flow.Count).IsEqualTo(Three);
        await Assert.That(flow.Total).IsGreaterThan(0);
        await Assert.That(flow.HeightOf(0)).IsEqualTo(flow.Total / Three);
        await Assert.That(flow.LinesOf(0)).IsNull();
    }

    /// <summary>Checks measured blocks take their own height, the rest take the average, and a block is found by its distance from the top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_SetsHeightsAndFindsBlocks()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var flow = new BlockFlow();
        var empty = new BlockFlow();
        flow.Reset(Three);
        var typography = TextTypography.Default;
        flow.Measure(look, typography, Wide, 0, new("short"));
        flow.Measure(look, typography, Narrow, 1, new(BlockSamples.Paragraph));
        _ = flow.Rebuild(look, typography);
        var tall = flow.HeightOf(1);
        var short_ = flow.HeightOf(0);

        await Assert.That(tall).IsGreaterThan(short_);
        await Assert.That(flow.HeightOf(1 + 1)).IsEqualTo((tall + short_) / (1 + 1));
        await Assert.That(flow.TopOf(1)).IsEqualTo(short_);
        await Assert.That(flow.TopOf(-1)).IsEqualTo(0);
        await Assert.That(flow.TopOf(Three + 1)).IsEqualTo(flow.Total);
        await Assert.That(flow.IndexAt(-1)).IsEqualTo(0);
        await Assert.That(flow.IndexAt(short_ - 1)).IsEqualTo(0);
        await Assert.That(flow.IndexAt(short_)).IsEqualTo(1);
        await Assert.That(flow.IndexAt(short_ + tall)).IsEqualTo(1 + 1);
        await Assert.That(flow.IndexAt(flow.Total * (1 + 1))).IsEqualTo(Three - 1);
        await Assert.That(empty.IndexAt(0)).IsEqualTo(-1);
        await Assert.That(flow.LinesOf(1)!.Lines.Length).IsGreaterThan(1);
    }

    /// <summary>Checks measuring a block again replaces its height, and forgetting returns the flow to guessing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_ReplacesAnEarlierHeightAndForgetStartsAgain()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var flow = new BlockFlow();
        flow.Reset(1);
        var typography = TextTypography.Default;
        flow.Measure(look, typography, Narrow, 0, new(BlockSamples.Paragraph));
        flow.Measure(look, typography, Wide, 0, new(BlockSamples.Paragraph));
        _ = flow.Rebuild(look, typography);
        var wide = flow.Total;
        flow.Forget();
        _ = flow.Rebuild(look, typography);

        await Assert.That(flow.LinesOf(0)).IsNull();
        await Assert.That(flow.Total).IsNotEqualTo(wide);
    }

    /// <summary>Checks letting go of a block's lines keeps its height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drop_KeepsTheHeight()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var flow = new BlockFlow();
        flow.Reset(1);
        flow.Measure(look, TextTypography.Default, Narrow, 0, new(BlockSamples.Paragraph));
        _ = flow.Rebuild(look, TextTypography.Default);
        var total = flow.Total;

        flow.Drop(0);

        await Assert.That(flow.LinesOf(0)).IsNull();
        await Assert.That(flow.Total).IsEqualTo(total);
    }

    /// <summary>Checks any flow finds the block whose span holds a distance, with no gaps and no overlaps.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyFlow_FindsEachDistanceInItsBlock() =>
        Gen.Select(Gen.Int[1, MostBlocks], Gen.Double[0, 1], static (count, share) => new BlockFlowSample(count, share)).Sample(static sample =>
        {
            using var frame = new CpuFrame(1, 1);
            var look = TestLook.For(frame.Shapes);
            var flow = new BlockFlow();
            flow.Reset(sample.Count);
            for (var i = 0; i < sample.Count; i += 1 + 1)
            {
                flow.Measure(look, TextTypography.Default, Narrow, i, new(BlockSamples.Paragraph));
            }

            _ = flow.Rebuild(look, TextTypography.Default);
            var y = flow.Total * sample.Share;
            var at = flow.IndexAt(y);
            return at >= 0 && at < sample.Count && flow.TopOf(at) <= y && (y < flow.TopOf(at + 1) || at == sample.Count - 1);
        });
}
