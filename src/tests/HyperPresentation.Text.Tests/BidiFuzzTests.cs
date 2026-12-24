// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Resolves the levels of lines whose directions are known in advance, and refuses what the documentation says it refuses.</summary>
public sealed class BidiFuzzTests
{
    /// <summary>The most characters in a line.</summary>
    private const int MostCharacters = 20;

    /// <summary>The first Hebrew letter.</summary>
    private const int FirstHebrew = 0x05D0;

    /// <summary>The last Hebrew letter.</summary>
    private const int LastHebrew = 0x05EA;

    /// <summary>The first Arabic letter.</summary>
    private const int FirstArabic = 0x0627;

    /// <summary>The last Arabic letter.</summary>
    private const int LastArabic = 0x064A;

    /// <summary>The left-to-right level.</summary>
    private const byte Left = 0;

    /// <summary>The right-to-left level.</summary>
    private const byte Right = 1;

    /// <summary>The level of left-to-right text inside right-to-left text.</summary>
    private const byte RaisedLeft = 2;

    /// <summary>
    /// The highest level any character may get: the deepest level an embedding control may open, which the standard sets at
    /// 125, and one more for a number or a letter of the other direction inside it.
    /// </summary>
    private const byte HighestLevel = 126;

    /// <summary>A generator of Latin letters.</summary>
    private static readonly Gen<int> Latin = Gen.Int['a', 'z'];

    /// <summary>A generator of right-to-left letters, Hebrew and Arabic.</summary>
    private static readonly Gen<int> RightToLeftLetters = Gen.OneOf(Gen.Int[FirstHebrew, LastHebrew], Gen.Int[FirstArabic, LastArabic]);

    /// <summary>A generator of the characters that have no direction of their own: spaces and punctuation.</summary>
    private static readonly Gen<int> Neutrals = Gen.OneOf(0x20, 0x2E, 0x21, 0x2D);

    /// <summary>Verifies a line of only left-to-right letters gets the base level, raised to the next even level on a right-to-left base.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LeftToRightLetters_GetTheEvenLevelAtOrAboveTheBase()
    {
        var cases = new CaseCount();
        Gen.Select(Latin.Array[1, MostCharacters], Gen.Bool).Sample(
            (letters, rightToLeftBase) =>
            {
                _ = cases.Add();
                var baseLevel = rightToLeftBase ? Right : Left;
                var levels = new byte[letters.Length];
                Bidi.ResolveLevels(letters, baseLevel, levels);
                var expected = rightToLeftBase ? RaisedLeft : Left;
                return Array.TrueForAll(levels, level => level == expected) && Bidi.FirstStrongLevel(letters) == Left;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a line of only right-to-left letters is at the right-to-left level on either base, and its first strong level is right-to-left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RightToLeftLetters_GetTheRightToLeftLevel()
    {
        var cases = new CaseCount();
        Gen.Select(RightToLeftLetters.Array[1, MostCharacters], Gen.Bool).Sample(
            (letters, rightToLeftBase) =>
            {
                _ = cases.Add();
                var levels = new byte[letters.Length];
                Bidi.ResolveLevels(letters, rightToLeftBase ? Right : Left, levels);
                return Array.TrueForAll(levels, static level => level == Right) && Bidi.FirstStrongLevel(letters) == Right;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the first strong level is the direction of the first letter after any run of neutral characters, and left-to-right when there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task FirstStrongLevel_IsTheDirectionOfTheFirstLetter()
    {
        var cases = new CaseCount();
        Gen.Select(Neutrals.Array[0, MostCharacters], Gen.Bool, Latin, RightToLeftLetters).Sample(
            (neutrals, firstIsRight, latin, hebrew) =>
            {
                _ = cases.Add();
                int[] line = [.. neutrals, firstIsRight ? hebrew : latin, firstIsRight ? latin : hebrew];
                return Bidi.FirstStrongLevel(line) == (firstIsRight ? Right : Left) && Bidi.FirstStrongLevel(neutrals) == Left;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any line gets one level for each character, never above the highest level the algorithm allows, and spare room in the levels is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLine_GetsALevelForEachCharacter()
    {
        var cases = new CaseCount();
        Gen.Select(EnumValues.CodePoints.Array[0, MostCharacters], Gen.Bool, Gen.Int[0, MostCharacters]).Sample(
            (line, rightToLeftBase, spare) =>
            {
                _ = cases.Add();
                const byte untouched = 0xFF;
                var levels = new byte[line.Length + spare];
                Array.Fill(levels, untouched);
                Bidi.ResolveLevels(line, rightToLeftBase ? Right : Left, levels);
                var written = levels.Take(line.Length).All(static level => level <= HighestLevel);
                return written && levels.Skip(line.Length).All(static level => level == untouched);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a base level that is neither 0 nor 1, and levels too short for the line, are refused with the documented exceptions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BadArguments_AreRefusedWithTheDocumentedExceptions()
    {
        var cases = new CaseCount();
        Gen.Select(Latin.Array[1, MostCharacters], Gen.Byte[2, byte.MaxValue], Gen.Int[0, MostCharacters]).Sample(
            (line, baseLevel, shortBy) =>
            {
                _ = cases.Add();
                var tooShort = line.Length - 1 - (shortBy % line.Length);
                return Refuses<ArgumentOutOfRangeException>(line, baseLevel, line.Length) && Refuses<ArgumentException>(line, Left, tooShort);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Resolves a line and reports whether it was refused with the exception that was named.</summary>
    /// <typeparam name="TException">The exception the call must throw.</typeparam>
    /// <param name="line">The code points.</param>
    /// <param name="baseLevel">The base level.</param>
    /// <param name="levelCount">The length of the levels.</param>
    /// <returns><see langword="true"/> when that exception, or one derived from it, was thrown.</returns>
    private static bool Refuses<TException>(int[] line, byte baseLevel, int levelCount)
        where TException : ArgumentException
    {
        try
        {
            Bidi.ResolveLevels(line, baseLevel, new byte[levelCount]);
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }
}
