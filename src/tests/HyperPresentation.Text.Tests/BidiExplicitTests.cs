// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Resolves the levels of lines that hold explicit direction controls: embeddings, overrides and isolates.</summary>
public sealed class BidiExplicitTests
{
    /// <summary>The right-to-left embedding control.</summary>
    private const int Rle = 0x202B;

    /// <summary>The control that ends an embedding.</summary>
    private const int Pdf = 0x202C;

    /// <summary>The right-to-left isolate control.</summary>
    private const int Rli = 0x2067;

    /// <summary>The control that ends an isolate.</summary>
    private const int Pdi = 0x2069;

    /// <summary>More controls than there are levels, so the last of them open nothing.</summary>
    private const int TooManyControls = 200;

    /// <summary>The level of a left-to-right letter at the deepest right-to-left level.</summary>
    private const int DeepestLetterLevel = 126;

    /// <summary>The most characters in a fuzzed line.</summary>
    private const int MostCharacters = 40;

    /// <summary>The highest level any character can have: the deepest level and the two a number rises.</summary>
    private const int HighestLevel = 127;

    /// <summary>The digit zero the levels are counted from.</summary>
    private const char Zero = '0';

    /// <summary>A generator of letters, digits, spaces and every explicit control.</summary>
    private static readonly Gen<int> Characters = Gen.OneOf(
        Gen.Int['a', 'c'],
        Gen.Int[0x05D0, 0x05D2],
        Gen.Int[0x0627, 0x0629],
        Gen.Int['0', '2'],
        Gen.Const(0x20),
        Gen.Int[0x202A, 0x202E],
        Gen.Int[0x2066, 0x2069]);

    /// <summary>Verifies the level of every character of a line with controls, one digit each.</summary>
    /// <param name="text">The text.</param>
    /// <param name="baseLevel">The paragraph level.</param>
    /// <param name="levels">The expected levels as digits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a\u202Bb\u202Cc", 0, "00200")]
    [Arguments("a\u202Ebc\u202Cd", 0, "001100")]
    [Arguments("א\u202Bב\u202Cג", 1, "11311")]
    [Arguments("א\u202Dבג\u202Cד", 1, "112211")]
    [Arguments("a\u2067b\u2069c", 0, "00200")]
    [Arguments("a\u2068אb\u2069c", 0, "001200")]
    [Arguments("א\u2068aב\u2069", 1, "11231")]
    [Arguments("א\u20661\u2069", 0, "1020")]
    [Arguments("a\u202Cb\u2069c", 0, "00000")]
    [Arguments("a\u2067b", 0, "002")]
    [Arguments("\u2067\u202Ba\u2069b", 0, "01400")]
    [Arguments("\u2067\u202Ca\u2069", 0, "0120")]
    [Arguments("\u2068\u2067א\u2069a\u2069", 0, "023220")]
    [Arguments("\u2068\u2067א", 0, "023")]
    [Arguments("\u202E\u2066a\u2069\u202Cb", 0, "012100")]
    [Arguments("\u202E\u2066a\u2069\u202C", 0, "01200")]
    [Arguments("\u202Ea\u200Bb\u202C", 0, "01110")]
    public async Task ResolveLevels_FollowsExplicitControls(string text, int baseLevel, string levels)
    {
        int[] points = [.. text.EnumerateRunes().Select(static rune => rune.Value)];
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, (byte)baseLevel, result);

        await Assert.That(string.Concat(result.Select(static level => (char)(Zero + level)))).IsEqualTo(levels);
    }

    /// <summary>Verifies that controls nested deeper than the standard's deepest level open nothing, and that their ends close only what was opened.</summary>
    /// <param name="open">The control that opens.</param>
    /// <param name="close">The control that closes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Rle, Pdf)]
    [Arguments(Rli, Pdi)]
    public async Task ResolveLevels_StopsAtTheDeepestLevel(int open, int close)
    {
        int[] points = [.. Enumerable.Repeat(open, TooManyControls), 'a', .. Enumerable.Repeat(close, TooManyControls), 'b', 'c'];
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, 0, result);

        using (Assert.Multiple())
        {
            await Assert.That((int)result[TooManyControls]).IsEqualTo(DeepestLetterLevel);
            await Assert.That((int)result[^1]).IsEqualTo(0);
            await Assert.That((int)result[^(1 + 1)]).IsEqualTo(0);
        }
    }

    /// <summary>Verifies an embedding opened inside isolates that are too deep opens nothing, and its end closes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveLevels_IgnoresAnEmbeddingInsideTooDeepAnIsolate()
    {
        int[] points = [.. Enumerable.Repeat(Rli, TooManyControls), Rle, 'a', Pdf, .. Enumerable.Repeat(Pdi, TooManyControls), 'b', 'c'];
        var result = new byte[points.Length];

        Bidi.ResolveLevels(points, 0, result);

        using (Assert.Multiple())
        {
            await Assert.That((int)result[TooManyControls + 1]).IsEqualTo(DeepestLetterLevel);
            await Assert.That((int)result[^1]).IsEqualTo(0);
        }
    }

    /// <summary>
    /// Verifies any line of letters, digits, spaces and controls resolves, on either base, to levels no higher than the standard
    /// allows, and that a control-free line is not changed by an isolate's end with no start, which the standard says to ignore.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ResolveLevels_ResolvesAnyLineWithControls()
    {
        var cases = new CaseCount();
        Gen.Select(Characters.Array[1, MostCharacters], Gen.Bool).Sample(
            (points, rightToLeftBase) =>
            {
                _ = cases.Add();
                var baseLevel = rightToLeftBase ? Bidi.RightToLeft : Bidi.LeftToRight;
                var levels = new byte[points.Length];
                Bidi.ResolveLevels(points, baseLevel, levels);
                return Array.TrueForAll(levels, static level => level <= HighestLevel) && Array.Exists(levels, level => level >= baseLevel);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
