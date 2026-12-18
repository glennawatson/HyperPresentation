// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a block list keeps its current block inside its blocks, keeps its dimming from 0 to 1, and keeps its spacing from going below 0.</summary>
public sealed class BlockListMemberTests
{
    /// <summary>The number of blocks in the example source.</summary>
    private const int ExampleBlocks = 20;

    /// <summary>The number of blocks in a group of the example source.</summary>
    private const int GroupSize = 5;

    /// <summary>The most blocks the fuzz test uses.</summary>
    private const int MostBlocks = 30;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 12;

    /// <summary>The label in the example tests.</summary>
    private const string Chapter = "Chapter one";

    /// <summary>A dimming in the example tests.</summary>
    private const double Dim = 0.4;

    /// <summary>Verifies that a new list has no blocks and no current block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoBlocksAndNoCurrentBlock()
    {
        using var list = new BlockList();

        using (Assert.Multiple())
        {
            await Assert.That(list.Count).IsEqualTo(0);
            await Assert.That(list.Current).IsEqualTo(-1);
            await Assert.That(list.Label).IsEmpty();
        }
    }

    /// <summary>Verifies that the label reads back, and a null label becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_ReadsBack_AndNullBecomesEmpty()
    {
        using var list = new BlockList { Label = Chapter };
        var label = list.Label;

        list.Label = null!;

        using (Assert.Multiple())
        {
            await Assert.That(label).IsEqualTo(Chapter);
            await Assert.That(list.Label).IsEmpty();
        }
    }

    /// <summary>Verifies that the dimming is held from 0 to 1, and one that is not finite is 0.</summary>
    /// <param name="asked">The dimming asked for.</param>
    /// <param name="expected">The dimming kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-Dim, 0.0)]
    [Arguments(Dim, Dim)]
    [Arguments(1.0, 1.0)]
    [Arguments(double.MaxValue, 1.0)]
    [Arguments(double.NaN, 0.0)]
    [Arguments(double.PositiveInfinity, 0.0)]
    public async Task Dimming_IsHeldFromZeroToOne(double asked, double expected)
    {
        using var list = new BlockList { Dimming = asked };

        await Assert.That(list.Dimming).IsEqualTo(expected);
    }

    /// <summary>Verifies that the paragraph spacing never goes below 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParagraphSpacing_NeverGoesBelowZero()
    {
        using var list = new BlockList { ParagraphSpacing = AtRunTime.Value(-Dim) };

        await Assert.That(list.ParagraphSpacing).IsEqualTo(0.0);
    }

    /// <summary>Verifies that the most characters a line holds never goes below 0, which means the whole width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLineChars_NeverGoesBelowZero()
    {
        using var list = new BlockList { MaxLineChars = AtRunTime.Value(int.MinValue) };

        await Assert.That(list.MaxLineChars).IsEqualTo(0);
    }

    /// <summary>Verifies that a source gives the list its blocks, and the current block is held inside them.</summary>
    /// <param name="asked">The block asked for.</param>
    /// <param name="expected">The block kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, -1)]
    [Arguments(-1, -1)]
    [Arguments(0, 0)]
    [Arguments(GroupSize, GroupSize)]
    [Arguments(ExampleBlocks - 1, ExampleBlocks - 1)]
    [Arguments(int.MaxValue, ExampleBlocks - 1)]
    public async Task Current_IsHeldInsideTheBlocks(int asked, int expected)
    {
        using var list = new BlockList { Source = BlockSamples.Source(ExampleBlocks, GroupSize) };

        list.Current = asked;

        using (Assert.Multiple())
        {
            await Assert.That(list.Count).IsEqualTo(ExampleBlocks);
            await Assert.That(list.Current).IsEqualTo(expected);
        }
    }

    /// <summary>Verifies that after any sources and any current blocks, the current block is inside the blocks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheCurrentBlockInsideTheBlocks()
    {
        var cases = 0;
        Gen.Select(Gen.Int[0, MostBlocks], PropertyValues.Int.Array[0, MostSteps]).Sample(
            (blocks, places) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var list = new BlockList { Source = BlockSamples.Source(blocks, GroupSize) };
                foreach (var place in places)
                {
                    list.Current = place;
                    if (list.Current != Math.Clamp(place, -1, blocks - 1) || list.Count != blocks)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, clicks and wheel turns keep the current block inside the blocks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCurrentBlockInsideTheBlocks() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new BlockList { Source = BlockSamples.Source(ExampleBlocks, GroupSize) },
            static list => list.Current >= -1 && list.Current < ExampleBlocks)).IsTrue();
}
