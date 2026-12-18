// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the plain pieces of a block list: blocks, the in-memory source, highlights and typography.</summary>
public sealed class BlockModelTests
{
    /// <summary>A heading level past the last.</summary>
    private const int PastTheLevels = 9;

    /// <summary>The blocks of a source of several groups.</summary>
    private const int Several = 7;

    /// <summary>The size of a group in a source of several.</summary>
    private const int GroupOfThree = 3;

    /// <summary>A group far past the last.</summary>
    private const int FarGroup = 1_000_000;

    /// <summary>A size or spacing that no text is set at.</summary>
    private const double Huge = 100_000;

    /// <summary>What a line spacing that is not a number becomes in the test.</summary>
    private const double Fallback = 3;

    /// <summary>The most blocks or highlights a property generates.</summary>
    private const int Most = 12;

    /// <summary>Checks a block's heading level is a heading from one to six and anything else is a paragraph, and its text is never null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextBlock_KeepsLevelsAndTextInRange()
    {
        var paragraph = new TextBlock("a");
        var heading = new TextBlock("h", TextBlock.MostHeadingLevel);
        var past = new TextBlock("p", PastTheLevels);
        var below = new TextBlock("b", -1);
        var changed = heading with { HeadingLevel = PastTheLevels };
        var promoted = paragraph with { HeadingLevel = 1 + 1 + 1 };
        var none = new TextBlock(null!, 1);
        var cleared = paragraph with { Text = null! };

        await Assert.That(paragraph.HeadingLevel).IsEqualTo(0);
        await Assert.That(heading.HeadingLevel).IsEqualTo(TextBlock.MostHeadingLevel);
        await Assert.That(past.HeadingLevel).IsEqualTo(0);
        await Assert.That(below.HeadingLevel).IsEqualTo(0);
        await Assert.That(changed.HeadingLevel).IsEqualTo(0);
        await Assert.That(promoted.HeadingLevel).IsEqualTo(1 + 1 + 1);
        await Assert.That(none.Text).IsEqualTo(string.Empty);
        await Assert.That(cleared.Text).IsEqualTo(string.Empty);
        await Assert.That(TextBlock.MostHeadingLevel).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1);
    }

    /// <summary>Checks the in-memory source hands over blocks in groups, the last one short, and nothing for a group out of range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListBlockSource_HandsOverGroups()
    {
        var source = BlockSamples.Source(Several, GroupOfThree);
        var first = await source.LoadAsync(0, CancellationToken.None);
        var last = await source.LoadAsync(1 + 1, CancellationToken.None);
        var past = await source.LoadAsync(1 + 1 + 1, CancellationToken.None);
        var far = await source.LoadAsync(FarGroup, CancellationToken.None);
        var before = await source.LoadAsync(-1, CancellationToken.None);
        var zero = new ListBlockSource(BlockSamples.Blocks(1), 0);
        var plain = new ListBlockSource(BlockSamples.Blocks(1));

        await Assert.That(source.Count).IsEqualTo(Several);
        await Assert.That(source.GroupSize).IsEqualTo(GroupOfThree);
        await Assert.That(first.Count).IsEqualTo(GroupOfThree);
        await Assert.That(first[0].Text).IsEqualTo(BlockSamples.Blocks(Several)[0].Text);
        await Assert.That(last.Count).IsEqualTo(1);
        await Assert.That(last[0].Text).IsEqualTo(BlockSamples.Blocks(Several)[Several - 1].Text);
        await Assert.That(past.Count).IsEqualTo(0);
        await Assert.That(far.Count).IsEqualTo(0);
        await Assert.That(before.Count).IsEqualTo(0);
        await Assert.That(zero.GroupSize).IsEqualTo(1);
        await Assert.That(plain.GroupSize).IsEqualTo(ListBlockSource.DefaultGroupSize);
    }

    /// <summary>Checks the in-memory source refuses no blocks and a group asked for after cancelling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListBlockSource_RefusesNothingAndCancelledAsks()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var source = BlockSamples.Source(1, 1);

        await Assert.That(static () => new ListBlockSource(null!)).Throws<ArgumentNullException>();
        await Assert.That(async () => await source.LoadAsync(0, cancelled.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Checks highlights keep only spans that cover text, in order of block and start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Highlights_KeepSpansThatCoverText()
    {
        var sorted = BlockHighlights.Sorted(BlockSamples.Highlights());

        await Assert.That(BlockHighlights.Sorted(null)).IsEmpty();
        await Assert.That(sorted.Length).IsEqualTo(1 + 1 + 1);
        await Assert.That(sorted[0].Block).IsEqualTo(0);
        await Assert.That(sorted[0].Length).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(sorted[1].Block).IsEqualTo(1);
        await Assert.That(sorted[1].Start).IsEqualTo(0);
        await Assert.That(sorted[1 + 1].Start).IsEqualTo(1 + 1 + 1);
    }

    /// <summary>Checks any highlights sort into block order and each block's first is found.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyHighlights_SortAndAreFound() =>
        Gen.Select(Gen.Int[-1, Most], Gen.Int[-1, Most], Gen.Int[-1, Most], static (block, start, length) => new TextHighlight(block, start, length)).Array[0, Most].Sample(static spans =>
        {
            var sorted = BlockHighlights.Sorted(spans);
            var ordered = true;
            for (var i = 1; i < sorted.Length; i++)
            {
                ordered &= sorted[i - 1].Block < sorted[i].Block || (sorted[i - 1].Block == sorted[i].Block && sorted[i - 1].Start <= sorted[i].Start);
            }

            var found = true;
            for (var block = 0; block <= Most; block++)
            {
                var at = BlockHighlights.FirstOf(sorted, block);
                found &= (at == sorted.Length || sorted[at].Block >= block) && (at == 0 || sorted[at - 1].Block < block);
            }

            return ordered && found;
        });

    /// <summary>Checks the typography puts numbers that make no sense in range: not a number becomes the fallback, and huge ones are cut.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typography_PutsOddNumbersInRange()
    {
        var typography = TextTypography.Default;

        await Assert.That(typography.WithSize(double.NaN).Size).IsEqualTo(0);
        await Assert.That(typography.WithSize(-1).Size).IsEqualTo(0);
        await Assert.That(typography.WithSize(double.MaxValue).Size).IsLessThan(Huge);
        await Assert.That(typography.WithSize(double.MaxValue).Size).IsGreaterThan(0);
        await Assert.That(typography.WithLineSpacing(double.NaN, Fallback).LineSpacing).IsEqualTo(Fallback);
        await Assert.That(typography.WithLineSpacing(double.PositiveInfinity, Fallback).LineSpacing).IsLessThan(Huge);
        await Assert.That(typography.WithLineSpacing(0, Fallback).LineSpacing).IsEqualTo(1);
        await Assert.That(typography.WithLineSpacing(-1, Fallback).LineSpacing).IsEqualTo(1);
        await Assert.That(typography.WithParagraphSpacing(double.NaN).ParagraphSpacing).IsEqualTo(TextTypography.DefaultParagraphSpacing);
        await Assert.That(typography.WithParagraphSpacing(-1).ParagraphSpacing).IsEqualTo(0);
        await Assert.That(typography.WithMaxLineChars(-1).MaxLineChars).IsEqualTo(0);
    }

    /// <summary>Checks the default typography is the window's own text with room between lines and paragraphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typography_DefaultsToTheWindowsText()
    {
        var typography = TextTypography.Default;

        await Assert.That(typography.Size).IsEqualTo(0);
        await Assert.That(typography.Paper).IsEqualTo(0U);
        await Assert.That(typography.Ink).IsEqualTo(0U);
        await Assert.That(typography.MaxLineChars).IsEqualTo(0);
        await Assert.That(typography.LineSpacing).IsEqualTo(TextTypography.DefaultLineSpacing);
        await Assert.That(typography.ParagraphSpacing).IsEqualTo(TextTypography.DefaultParagraphSpacing);
    }
}
