// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Text.Shaping;

/// <content>
/// Paired brackets (rule N0): an opening bracket and the bracket that closes it take one direction together, so a bracketed
/// phrase is not split where the text around it changes direction.
/// </content>
public static partial class Bidi
{
    /// <summary>The most opening brackets that may wait for their closing bracket at once (definition BD16).</summary>
    private const int MostOpenBrackets = 63;

    /// <summary>What a character that opens no pair has in place of its closing bracket's place.</summary>
    private const int NoPair = -1;

    /// <summary>Applies rule N0 to a line that is one run, which only a line that holds a bracket needs.</summary>
    /// <param name="codePoints">The line's characters.</param>
    /// <param name="original">The type of each character as the standard classes it.</param>
    /// <param name="types">The types after the weak rules, changed in place.</param>
    /// <param name="direction">The direction of the paragraph.</param>
    private static void ResolveBracketsOfLine(ReadOnlySpan<int> codePoints, ReadOnlySpan<BidiClass> original, Span<BidiClass> types, BidiClass direction)
    {
        var closes = ArrayPool<int>.Shared.Rent(types.Length);
        try
        {
            ResolveBrackets(codePoints, original, types, closes, direction, direction);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(closes);
        }
    }

    /// <summary>Applies rule N0 to one run: pairs its brackets, then gives each pair the direction of what it holds or follows.</summary>
    /// <param name="codePoints">The run's characters.</param>
    /// <param name="original">The type of each character as the standard classes it.</param>
    /// <param name="types">The types after the weak rules, changed in place.</param>
    /// <param name="closes">Room for one number for each character.</param>
    /// <param name="start">The direction that stands before the run.</param>
    /// <param name="embedding">The direction of the run's level.</param>
    private static void ResolveBrackets(
        ReadOnlySpan<int> codePoints,
        ReadOnlySpan<BidiClass> original,
        Span<BidiClass> types,
        Span<int> closes,
        BidiClass start,
        BidiClass embedding)
    {
        closes = closes[..types.Length];
        if (!PairBrackets(codePoints, types, closes))
        {
            return;
        }

        for (var open = 0; open < types.Length; open++)
        {
            var close = closes[open];
            if (close < 0)
            {
                continue;
            }

            var direction = PairDirection(types, open, close, start, embedding);
            if (direction == BidiClass.ON)
            {
                continue;
            }

            SetBracket(original, types, open, direction);
            SetBracket(original, types, close, direction);
        }
    }

    /// <summary>Finds the pairs of brackets in a run (definition BD16). Only a bracket that is still a neutral can be one of a pair.</summary>
    /// <param name="codePoints">The run's characters.</param>
    /// <param name="types">The types after the weak rules.</param>
    /// <param name="closes">Receives, for each opening bracket of a pair, the place of its closing bracket, and <see cref="NoPair"/> everywhere else.</param>
    /// <returns><see langword="true"/> when the run holds a pair.</returns>
    private static bool PairBrackets(ReadOnlySpan<int> codePoints, ReadOnlySpan<BidiClass> types, Span<int> closes)
    {
        closes.Fill(NoPair);
        Span<int> waiting = stackalloc int[MostOpenBrackets + MostOpenBrackets];
        var open = 0;
        var paired = false;
        for (var at = 0; at < types.Length; at++)
        {
            if (types[at] != BidiClass.ON)
            {
                continue;
            }

            var closing = BidiBrackets.ClosingOf(codePoints[at]);
            if (closing == 0)
            {
                paired |= ClosePair(waiting, ref open, BidiBrackets.AsClosing(codePoints[at]), at, closes);
                continue;
            }

            if (open == MostOpenBrackets)
            {
                // The standard stops pairing here, and keeps the pairs it has.
                break;
            }

            waiting[open + open] = closing;
            waiting[open + open + 1] = at;
            open++;
        }

        return paired;
    }

    /// <summary>Pairs a closing bracket with the last opening bracket still waiting for it, and forgets every opening bracket after that one.</summary>
    /// <param name="waiting">The opening brackets that wait: the bracket that closes each, then its place.</param>
    /// <param name="open">The number that wait, changed when a pair is made.</param>
    /// <param name="closing">The closing bracket, or 0 when the character is none.</param>
    /// <param name="at">The closing bracket's place.</param>
    /// <param name="closes">Receives the pair.</param>
    /// <returns><see langword="true"/> when a pair was made.</returns>
    private static bool ClosePair(ReadOnlySpan<int> waiting, ref int open, int closing, int at, Span<int> closes)
    {
        if (closing == 0)
        {
            return false;
        }

        for (var entry = open - 1; entry >= 0; entry--)
        {
            if (waiting[entry + entry] != closing)
            {
                continue;
            }

            closes[waiting[entry + entry + 1]] = at;
            open = entry;
            return true;
        }

        return false;
    }

    /// <summary>Decides the direction of one pair of brackets from the strong text it holds, and failing that from the text before it.</summary>
    /// <param name="types">The types, with the pairs before this one already resolved.</param>
    /// <param name="open">The place of the opening bracket.</param>
    /// <param name="close">The place of the closing bracket.</param>
    /// <param name="start">The direction that stands before the run.</param>
    /// <param name="embedding">The direction of the run's level.</param>
    /// <returns>The direction, or <see cref="BidiClass.ON"/> when the pair holds no strong text and is left to the neutral rules.</returns>
    private static BidiClass PairDirection(ReadOnlySpan<BidiClass> types, int open, int close, BidiClass start, BidiClass embedding)
    {
        var opposite = false;
        for (var at = open + 1; at < close; at++)
        {
            var strong = Strong(types[at]);
            if (strong == embedding)
            {
                return embedding;
            }

            opposite |= strong != BidiClass.ON;
        }

        // A pair that holds only text that runs against its level runs that way too when the text before it does, and with its
        // level otherwise. Either way that is the direction of the text before it.
        return opposite ? StrongBefore(types, open, start) : BidiClass.ON;
    }

    /// <summary>Gets the direction of the last strong text before a place.</summary>
    /// <param name="types">The types.</param>
    /// <param name="place">The place.</param>
    /// <param name="start">The direction that stands before the run, which is the answer when no strong text comes before the place.</param>
    /// <returns><see cref="BidiClass.L"/> or <see cref="BidiClass.R"/>.</returns>
    private static BidiClass StrongBefore(ReadOnlySpan<BidiClass> types, int place, BidiClass start)
    {
        for (var at = place - 1; at >= 0; at--)
        {
            var strong = Strong(types[at]);
            if (strong != BidiClass.ON)
            {
                return strong;
            }
        }

        return start;
    }

    /// <summary>Gets the direction a type counts as in rule N0: a letter's own, and right to left for a number.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see cref="BidiClass.L"/>, <see cref="BidiClass.R"/>, or <see cref="BidiClass.ON"/> for a type with no direction.</returns>
    private static BidiClass Strong(BidiClass type) => type switch
    {
        BidiClass.L => BidiClass.L,
        BidiClass.R or BidiClass.EN or BidiClass.AN => BidiClass.R,
        _ => BidiClass.ON,
    };

    /// <summary>Gives a bracket its direction, and with it the marks that sit on the bracket.</summary>
    /// <param name="original">The type of each character as the standard classes it.</param>
    /// <param name="types">The types, changed in place.</param>
    /// <param name="at">The bracket's place.</param>
    /// <param name="direction">The direction.</param>
    private static void SetBracket(ReadOnlySpan<BidiClass> original, Span<BidiClass> types, int at, BidiClass direction)
    {
        types[at] = direction;
        for (var mark = at + 1; mark < types.Length && original[mark] == BidiClass.NSM; mark++)
        {
            types[mark] = direction;
        }
    }
}
