// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>One block of text in a <see cref="Elements.BlockList"/>: a paragraph, or a heading.</summary>
/// <param name="Text">The text, wrapped to the list's width; a block with none is an empty line.</param>
/// <param name="HeadingLevel">0 for a paragraph, or 1 to 6 for a heading, the biggest first; a value outside that is a paragraph.</param>
[DebuggerDisplay("TextBlock: {HeadingLevel} {Text}")]
public sealed record TextBlock(string Text, int HeadingLevel)
{
    /// <summary>The most levels of heading.</summary>
    private const int MostLevel = 6;

    /// <summary>Initializes a new instance of the <see cref="TextBlock"/> class as a paragraph.</summary>
    /// <param name="text">The text.</param>
    public TextBlock(string text)
        : this(text, 0)
    {
    }

    /// <summary>Gets the most levels of heading, 6.</summary>
    public static int MostHeadingLevel => MostLevel;

    /// <summary>Gets the text; a block made with none has an empty line.</summary>
    public string Text
    {
        get => field ?? string.Empty;
        init;
    } = Text;

    /// <summary>Gets the heading level, 1 to <see cref="MostHeadingLevel"/>, or 0 for a paragraph, which is also what any other value means.</summary>
    public int HeadingLevel
    {
        get;
        init => field = value is >= 1 and <= MostLevel ? value : 0;
    } = HeadingLevel is >= 1 and <= MostLevel ? HeadingLevel : 0;
}
