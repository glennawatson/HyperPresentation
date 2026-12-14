// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the direction of a paragraph and the embedding level of each character follow the Unicode bidirectional rules.</summary>
public sealed class BidiTests
{
    /// <summary>The paragraph separator, a character of the class B, that the text marks as a bar.</summary>
    private const int ParagraphSeparator = 0x2029;

    /// <summary>The zero width space, a boundary neutral character, that the text marks as a tilde.</summary>
    private const int ZeroWidthSpace = 0x200B;

    /// <summary>The combining grave accent, a non-spacing mark, that the text marks as a caret.</summary>
    private const int CombiningGrave = 0x0300;

    /// <summary>The digit zero the levels are counted from.</summary>
    private const char Zero = '0';

    /// <summary>Verifies the direction the first strong character gives.</summary>
    /// <param name="text">The text.</param>
    /// <param name="level">The expected level: 0 for left to right, 1 for right to left.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("abc", 0)]
    [Arguments("אבג", 1)]
    [Arguments("بa", 1)]
    [Arguments("123 !?", 0)]
    [Arguments("1א", 1)]
    [Arguments("", 0)]
    public async Task FirstStrongLevel_FollowsTheFirstLetter(string text, int level) =>
        await Assert.That((int)Bidi.FirstStrongLevel(CodePoints(text))).IsEqualTo(level);

    /// <summary>Verifies the level of every character of a text, one digit each. A bar, a tilde and a caret stand for characters of other classes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="baseLevel">The paragraph level.</param>
    /// <param name="levels">The expected levels as digits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a1", 0, "00")]
    [Arguments("א1", 0, "12")]
    [Arguments("ب1", 0, "12")]
    [Arguments("1+2", 1, "222")]
    [Arguments("1,2", 1, "222")]
    [Arguments("١,٢", 1, "222")]
    [Arguments("1,٢", 1, "212")]
    [Arguments("$1", 1, "22")]
    [Arguments("1$", 1, "22")]
    [Arguments("$a", 0, "00")]
    [Arguments("$", 0, "0")]
    [Arguments("א^", 0, "11")]
    [Arguments("^א", 1, "11")]
    [Arguments("א א", 0, "111")]
    [Arguments("a א", 0, "001")]
    [Arguments("א ", 0, "10")]
    [Arguments("א~", 0, "10")]
    [Arguments("a1", 1, "22")]
    [Arguments("a (", 1, "211")]
    [Arguments("א|a", 0, "100")]
    [Arguments("abc אבג 123", 0, "00001111222")]
    [Arguments("אבג abc 123", 1, "11112222222")]
    public async Task ResolveLevels_AssignsEmbeddingLevels(string text, int baseLevel, string levels)
    {
        var points = CodePoints(text);
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, (byte)baseLevel, result);

        await Assert.That(string.Concat(result.Select(static level => (char)(Zero + level)))).IsEqualTo(levels);
    }

    /// <summary>Verifies that a level buffer shorter than the text is refused, as is a base level that is neither direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveLevels_RefusesWhatItCannotFill()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => Bidi.ResolveLevels(CodePoints("abc"), 0, new byte[1])).Throws<ArgumentException>();
            await Assert.That(static () => Bidi.ResolveLevels(CodePoints("abc"), 1 + 1, new byte[1 + 1 + 1])).Throws<ArgumentOutOfRangeException>();
        }
    }

    /// <summary>Lists the code points of a text, with the stand-in characters replaced.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The code points.</returns>
    private static int[] CodePoints(string text) => [.. text.EnumerateRunes().Select(static rune => rune.Value switch
    {
        '|' => ParagraphSeparator,
        '~' => ZeroWidthSpace,
        '^' => CombiningGrave,
        var other => other,
    })];
}
