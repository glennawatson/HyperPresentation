// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Resolves the direction of paired brackets, and checks the table of pairs against the runtime's own Unicode data.</summary>
public sealed class BidiBracketTests
{
    /// <summary>More opening brackets than may wait for their closing bracket at once.</summary>
    private const int TooManyBrackets = 70;

    /// <summary>The older left-pointing angle bracket, which the newer right angle bracket closes.</summary>
    private const int OldAngleOpen = 0x2329;

    /// <summary>The newer right angle bracket.</summary>
    private const int AngleClose = 0x3009;

    /// <summary>The digit zero the levels are counted from.</summary>
    private const char Zero = '0';

    /// <summary>Verifies the level of every character of a line with brackets, one digit each.</summary>
    /// <param name="text">The text.</param>
    /// <param name="baseLevel">The paragraph level.</param>
    /// <param name="levels">The expected levels as digits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("אב (גד[&ef]!)gh", 1, "111111112211122")]
    [Arguments("א (ב) c", 0, "1111100")]
    [Arguments("a (ב) c", 0, "0001000")]
    [Arguments("a (ב) c", 1, "2111112")]
    [Arguments("א (1) ב", 0, "1112111")]
    [Arguments("א()a", 0, "1000")]
    [Arguments("a(ב[ג)ד", 0, "0011101")]
    [Arguments("א (ב)\u0300 c", 0, "11111100")]
    [Arguments("א \u2329ב\u3009 c", 0, "1111100")]
    [Arguments("\u2067a (ב) c\u2069", 0, "021111120")]
    public async Task ResolveLevels_GivesAPairOfBracketsOneDirection(string text, int baseLevel, string levels)
    {
        int[] points = [.. text.EnumerateRunes().Select(static rune => rune.Value)];
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, (byte)baseLevel, result);

        await Assert.That(string.Concat(result.Select(static level => (char)(Zero + level)))).IsEqualTo(levels);
    }

    /// <summary>Verifies that more opening brackets than the standard lets wait stop the pairing, and the line still resolves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveLevels_StopsPairingAtTheMostOpenBrackets()
    {
        int[] points = [.. Enumerable.Repeat((int)'(', TooManyBrackets), 'א', ')', 'a'];
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, 0, result);

        using (Assert.Multiple())
        {
            await Assert.That((int)result[TooManyBrackets]).IsEqualTo(1);
            await Assert.That((int)result[^1]).IsEqualTo(0);
            await Assert.That((int)result[0]).IsEqualTo(0);
        }
    }

    /// <summary>
    /// Verifies every pair in the table against the runtime's Unicode data: an opening bracket is opening punctuation, its closing
    /// bracket is closing punctuation, and each is found as what it is and not as the other.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task All_AreOpeningAndClosingPunctuation()
    {
        var pairs = BidiBrackets.All.ToArray();
        var wrong = new List<string>();
        for (var at = 0; at < pairs.Length; at += 1 + 1)
        {
            var (open, close) = (pairs[at], pairs[at + 1]);
            var sound = CharUnicodeInfo.GetUnicodeCategory(open) == UnicodeCategory.OpenPunctuation
                && CharUnicodeInfo.GetUnicodeCategory(close) == UnicodeCategory.ClosePunctuation
                && BidiBrackets.ClosingOf(open) == BidiBrackets.AsClosing(close)
                && BidiBrackets.ClosingOf(close) == 0
                && BidiBrackets.AsClosing(open) == 0
                && BidiBrackets.IsBracket(open)
                && BidiBrackets.IsBracket(close);
            if (!sound)
            {
                wrong.Add($"{open:X4}/{close:X4}");
            }
        }

        using (Assert.Multiple())
        {
            await Assert.That(wrong).IsEmpty();
            await Assert.That(pairs.Length % (1 + 1)).IsEqualTo(0);
            await Assert.That(BidiBrackets.ClosingOf(OldAngleOpen)).IsEqualTo(AngleClose);
            await Assert.That(BidiBrackets.IsBracket('a')).IsFalse();
            await Assert.That(BidiBrackets.IsBracket('<')).IsFalse();
            await Assert.That(BidiBrackets.IsBracket(0x4E00)).IsFalse();
        }
    }
}
