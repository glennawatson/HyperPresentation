// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests;

/// <summary>Blocks and sources of text the block list tests read.</summary>
internal static class BlockSamples
{
    /// <summary>The text of a paragraph, which wraps over a few lines in a narrow column.</summary>
    internal const string Paragraph = "The quick brown fox jumps over the lazy dog and runs on past the river bank";

    /// <summary>The text of a heading.</summary>
    internal const string Heading = "A heading";

    /// <summary>The blocks of a sample source, one in every five a heading.</summary>
    private const int HeadingEvery = 5;

    /// <summary>The blocks of a small sample source.</summary>
    private const int Small = 3;

    /// <summary>The groups of a small sample source hold this many blocks.</summary>
    private const int SmallGroup = 2;

    /// <summary>The last character of a highlight that runs past the text.</summary>
    private const int PastTheText = 400;

    /// <summary>Makes a list of blocks, one in every five a heading.</summary>
    /// <param name="count">The number of blocks.</param>
    /// <returns>The blocks.</returns>
    internal static TextBlock[] Blocks(int count)
    {
        var blocks = new TextBlock[count];
        for (var i = 0; i < count; i++)
        {
            blocks[i] = i % HeadingEvery == 0 ? new($"{Heading} {i}", 1 + (i / HeadingEvery % TextBlock.MostHeadingLevel)) : new($"{Paragraph} {i}");
        }

        return blocks;
    }

    /// <summary>Makes a source of sample blocks.</summary>
    /// <param name="count">The number of blocks.</param>
    /// <param name="groupSize">How many blocks a group holds.</param>
    /// <returns>The source.</returns>
    internal static ListBlockSource Source(int count, int groupSize) => new(Blocks(count), groupSize);

    /// <summary>Makes a small source of a heading and two paragraphs.</summary>
    /// <returns>The source.</returns>
    internal static ListBlockSource SmallSource() => new([new(Heading, 1), new(Paragraph), new("Another")], SmallGroup);

    /// <summary>Gets a few highlights, some that cover nothing and one that runs past the text.</summary>
    /// <returns>The highlights.</returns>
    internal static TextHighlight[] Highlights() => [new(-1, 0, 1), new(0, -1, 1), new(0, 0, 0), new(0, 0, Small + 1), new(1, Small, PastTheText), new(1, 0, Small)];
}
