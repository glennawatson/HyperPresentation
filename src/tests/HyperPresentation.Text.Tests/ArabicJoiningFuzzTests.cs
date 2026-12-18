// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the joining forms runs of Arabic letters, marks, joiners and other characters, and checks each form against a plain look at the neighbours.</summary>
public sealed class ArabicJoiningFuzzTests
{
    /// <summary>The most characters in a run.</summary>
    private const int MostCharacters = 14;

    /// <summary>The first Arabic letter.</summary>
    private const int FirstLetter = 0x0621;

    /// <summary>The last Arabic letter.</summary>
    private const int LastLetter = 0x064A;

    /// <summary>The first Arabic mark.</summary>
    private const int FirstMark = 0x064B;

    /// <summary>The last Arabic mark.</summary>
    private const int LastMark = 0x0652;

    /// <summary>The tatweel, which joins on both sides.</summary>
    private const int Tatweel = 0x0640;

    /// <summary>The zero width joiner.</summary>
    private const int ZeroWidthJoiner = 0x200D;

    /// <summary>The zero width non-joiner.</summary>
    private const int ZeroWidthNonJoiner = 0x200C;

    /// <summary>The characters a run is made of.</summary>
    private static readonly Gen<int> Characters = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[FirstLetter, LastLetter]),
        (FuzzCounts.Common, Gen.Int[FirstMark, LastMark]),
        (FuzzCounts.Rare, Gen.OneOf(Tatweel, ZeroWidthJoiner, ZeroWidthNonJoiner, ' ', 'a', 0x06F0)));

    /// <summary>Verifies every character of any run takes the form a plain look at its neighbours gives, skipping transparent marks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_TakesTheFormOfItsNeighbours()
    {
        var cases = new CaseCount();
        Gen.Select(Characters.Array[0, MostCharacters], Gen.Int[0, MostCharacters]).Sample(
            (run, spare) =>
            {
                _ = cases.Add();
                var masks = new uint[run.Length + spare];
                Array.Fill(masks, uint.MaxValue);
                ArabicJoining.AssignForms(run, masks);
                for (var i = 0; i < run.Length; i++)
                {
                    if (masks[i] != Expected(run, i))
                    {
                        return false;
                    }
                }

                return masks.Skip(run.Length).All(static mask => mask == uint.MaxValue);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies masks too short for the run, and a character that is not a code point, are refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BadArguments_AreRefusedWithTheDocumentedException()
    {
        var cases = new CaseCount();
        Gen.Select(Characters.Array[1, MostCharacters], Gen.Int[0, MostCharacters], EnumValues.NotCodePoints).Sample(
            (run, shortBy, notACodePoint) =>
            {
                _ = cases.Add();
                return Refuses(run, run.Length - 1 - (shortBy % run.Length)) && Refuses([.. run, notACodePoint], run.Length + 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Works out the form of a character the plain way: look at the nearest letters on each side that are not transparent.</summary>
    /// <param name="run">The run.</param>
    /// <param name="at">The place of the character.</param>
    /// <returns>The mask of the form.</returns>
    private static uint Expected(int[] run, int at)
    {
        var type = ArabicJoining.TypeOf(run[at]);
        if (!ReachesBack(type))
        {
            return 0;
        }

        var joinsBefore = ReachesAhead(NearestType(run, at, -1));
        var joinsAfter = ReachesAhead(type) && ReachesBack(NearestType(run, at, 1));
        if (joinsBefore)
        {
            return joinsAfter ? ShapeMasks.Medial : ShapeMasks.Final;
        }

        return joinsAfter ? ShapeMasks.Initial : ShapeMasks.Isolated;
    }

    /// <summary>Determines whether a character of a type can join the letter before it.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for dual, right and join-causing characters.</returns>
    private static bool ReachesBack(JoiningType type) => type is JoiningType.Dual or JoiningType.Right or JoiningType.Causing;

    /// <summary>Determines whether a character of a type can join the letter after it.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for dual and join-causing characters.</returns>
    private static bool ReachesAhead(JoiningType type) => type is JoiningType.Dual or JoiningType.Causing;

    /// <summary>Finds the joining type of the nearest character in a direction that is not transparent.</summary>
    /// <param name="run">The run.</param>
    /// <param name="at">The place to start from, which is not looked at.</param>
    /// <param name="step">-1 to look back, 1 to look ahead.</param>
    /// <returns>The type, or none when there is no such character.</returns>
    private static JoiningType NearestType(int[] run, int at, int step)
    {
        for (var i = at + step; i >= 0 && i < run.Length; i += step)
        {
            var type = ArabicJoining.TypeOf(run[i]);
            if (type != JoiningType.Transparent)
            {
                return type;
            }
        }

        return JoiningType.None;
    }

    /// <summary>Assigns forms with masks of a length and reports whether it was refused with an argument exception.</summary>
    /// <param name="run">The run.</param>
    /// <param name="maskCount">The length of the masks.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool Refuses(int[] run, int maskCount)
    {
        try
        {
            ArabicJoining.AssignForms(run, new uint[maskCount]);
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}
