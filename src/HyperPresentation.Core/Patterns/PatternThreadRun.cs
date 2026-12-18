// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Matches by following every way through the instructions at once, in order of preference, over the lists of where each
/// place leads. It needs no table, so it serves a pattern's first use and any value a table does not cover.
/// </summary>
internal static class PatternThreadRun
{
    /// <summary>The length from which a value repays keeping each character's mask.</summary>
    private const int LongValue = 64;

    /// <summary>Matches a value.</summary>
    /// <param name="follows">The pattern's places.</param>
    /// <param name="value">The value, which ends in no line feed that an anchor would look past.</param>
    /// <param name="budget">The steps and time left.</param>
    /// <returns>The result.</returns>
    internal static PatternResult Run(PatternFollows follows, ReadOnlySpan<char> value, ref PatternBudget budget)
    {
        var threads = new PatternThreads(stackalloc byte[PatternFollows.Matched], stackalloc byte[PatternFollows.Matched]);
        _ = threads.Add(follows.Leads(follows.Start, Variant(follows, value, 0)), 0);
        threads.Advance();
        var passed = 0;
        for (var at = 0; at < value.Length && threads.Count > 0; at++)
        {
            // Characters passed over count as steps too, so a long value meets the same limits however it is read.
            if (!budget.Spend(threads.Count + passed))
            {
                return new(PatternOutcome.NotChecked, budget.Reason);
            }

            var mask = value.Length < LongValue
                ? follows.Among(threads.Current.Slice(0, threads.Count), value[at])
                : follows.Mask(value[at]);
            var cut = Step(follows, mask, Variant(follows, value, at + 1), at + 1, ref threads);
            var taken = at;
            at = Skip(follows, value, at, mask, ref threads);
            passed = at - taken;
            if (cut)
            {
                threads.Extend(at + 1);
            }

            threads.Advance();
        }

        return threads.End == value.Length ? PatternResult.Matched : PatternResult.NotMatched;
    }

    /// <summary>Gets what anchors are told of a place after the start.</summary>
    /// <param name="follows">The pattern's places.</param>
    /// <param name="value">The value.</param>
    /// <param name="at">The place.</param>
    /// <returns>The variant.</returns>
    private static int Variant(PatternFollows follows, ReadOnlySpan<char> value, int at)
    {
        var end = at == value.Length ? PatternFollows.AtEnd : 0;
        if (!follows.Boundaries)
        {
            return end;
        }

        var before = at > 0 && PatternCharacters.IsWord(value[at - 1]);
        var after = at < value.Length && PatternCharacters.IsWord(value[at]);
        return before == after ? end : end | PatternFollows.AtBoundary;
    }

    /// <summary>Takes one character.</summary>
    /// <param name="follows">The pattern's places.</param>
    /// <param name="mask">The places that take the character.</param>
    /// <param name="variant">What anchors are told of the place after it.</param>
    /// <param name="after">That place.</param>
    /// <param name="threads">The waiting places.</param>
    /// <returns><see langword="true"/> when a match ended here.</returns>
    private static bool Step(PatternFollows follows, ulong mask, int variant, int after, ref PatternThreads threads)
    {
        for (var i = 0; i < threads.Count; i++)
        {
            var place = threads.Current[i];
            if ((mask & (1UL << place)) != 0 && !threads.Add(follows.Leads(place, variant), after))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Passes over the characters that would each leave the places as they are: the same character again, or one already known
    /// to be taken by the same places. The last character is left, since anchors see the end after it.
    /// </summary>
    /// <param name="follows">The pattern's places.</param>
    /// <param name="value">The value.</param>
    /// <param name="at">The character just taken.</param>
    /// <param name="mask">Its mask.</param>
    /// <param name="threads">The places before and after it.</param>
    /// <returns>The last character passed over, or <paramref name="at"/>.</returns>
    private static int Skip(PatternFollows follows, ReadOnlySpan<char> value, int at, ulong mask, ref PatternThreads threads)
    {
        var last = at;
        if (follows.Boundaries || !threads.Unchanged)
        {
            return last;
        }

        var same = value[at];
        while (last + 1 + 1 < value.Length && (value[last + 1] == same || follows.KnownMask(value[last + 1]) == mask))
        {
            last++;
        }

        return last;
    }
}
