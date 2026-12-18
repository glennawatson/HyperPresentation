// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Matches by following every way through the instructions at once, in order of preference, one character at a time. Its time
/// grows with the value's length times the pattern's size at most.
/// </summary>
internal static class PatternSimulation
{
    /// <summary>The room taken for each instruction: two lists, a mark and twice on the stack.</summary>
    private const int RoomPerStep = 5;

    /// <summary>Matches a value.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="budget">The steps and time left.</param>
    /// <returns>The result.</returns>
    internal static PatternResult Run(TextPattern pattern, ReadOnlySpan<char> value, ref PatternBudget budget)
    {
        var count = pattern.Steps.Length;
        var rented = ArrayPool<int>.Shared.Rent((count * RoomPerStep) + 1);
        try
        {
            var room = rented.AsSpan(0, (count * RoomPerStep) + 1);
            room.Clear();
            var lists = new PatternLists(room, count);
            return Walk(pattern, value, ref lists, ref budget);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rented);
        }
    }

    /// <summary>Walks the value.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="lists">The room.</param>
    /// <param name="budget">The steps and time left.</param>
    /// <returns>The result.</returns>
    private static PatternResult Walk(TextPattern pattern, ReadOnlySpan<char> value, ref PatternLists lists, ref PatternBudget budget)
    {
        var work = lists.Work;
        var current = lists.Current;
        var next = lists.Next;
        var waiting = PatternClosure.Add(pattern.Steps, Place(value, 0), 0, current, 0, work);
        var end = -1;
        for (var at = 0; waiting > 0; at++)
        {
            if (!budget.Spend(waiting))
            {
                return new(PatternOutcome.NotChecked, budget.Reason);
            }

            var following = 0;
            var place = at < value.Length ? Place(value, at + 1) : default;
            for (var i = 0; i < waiting; i++)
            {
                var step = pattern.Steps[current[i]];
                if (step.Op == PatternOp.Match)
                {
                    // Ways less preferred than a match are dropped.
                    end = at;
                    break;
                }

                if (at < value.Length && PatternCharacters.Takes(step, pattern.Sets, value[at]))
                {
                    following = PatternClosure.Add(pattern.Steps, place, current[i] + 1, next, following, work);
                }
            }

            var spent = current;
            current = next;
            next = spent;
            waiting = following;
        }

        return end == value.Length ? PatternResult.Matched : PatternResult.NotMatched;
    }

    /// <summary>Describes a place in a value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="at">The place, from 0 to the value's length.</param>
    /// <returns>The place.</returns>
    private static PatternPlace Place(ReadOnlySpan<char> value, int at)
    {
        var before = at > 0 && PatternCharacters.IsWord(value[at - 1]);
        var after = at < value.Length && PatternCharacters.IsWord(value[at]);
        return new(at + 1, at == 0, at == value.Length, at == value.Length - 1 && value[at] == '\n', before != after);
    }
}
