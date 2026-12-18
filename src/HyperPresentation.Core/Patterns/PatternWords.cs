// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace HyperPresentation.Core.Patterns;

/// <summary>Finds the plain text in a pattern: the few words it is a choice of, and the start and end every match has.</summary>
internal static class PatternWords
{
    /// <summary>The most words listed.</summary>
    private const int MostWords = 16;

    /// <summary>Gets the values a pattern that is only a choice of words takes whole.</summary>
    /// <param name="steps">The instructions, which end with a match.</param>
    /// <returns>The words; none when the pattern does more than choose among a few.</returns>
    internal static ReadOnlyMemory<string> Of(PatternStep[] steps)
    {
        if (TakesMoreThanCharacters(steps))
        {
            return default;
        }

        var found = new List<string>();
        if (!TryWalk(steps, 0, string.Empty, found))
        {
            return default;
        }

        // The first word the pattern prefers is the match, so a word that begins with an earlier one is never taken whole.
        var taken = new List<string>(found.Count);
        for (var i = 0; i < found.Count; i++)
        {
            if (!StartsWithEarlier(found, i))
            {
                taken.Add(found[i]);
            }
        }

        return taken.ToArray();
    }

    /// <summary>Gets the characters every match begins with.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns>The characters, which may be none.</returns>
    internal static string Start(PatternStep[] steps)
    {
        var length = 0;
        while (steps[length].Op == PatternOp.Character)
        {
            length++;
        }

        // A repetition that comes back into the run does not make its start any less required.
        return Text(steps, 0, length);
    }

    /// <summary>Gets the characters every match ends with.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns>The characters, which may be none.</returns>
    internal static string End(PatternStep[] steps)
    {
        var last = steps.Length - 1;
        while (last > 0 && steps[last - 1].Op == PatternOp.Anchor)
        {
            last--;
        }

        var first = last;
        while (first > 0 && steps[first - 1].Op == PatternOp.Character)
        {
            first--;
        }

        // A way that jumps into the run, or past it, ends a match without all of it.
        for (var at = 0; at < steps.Length; at++)
        {
            first = Math.Max(first, Math.Min(Landing(steps, at, steps[at].First, first), last));
            first = Math.Max(first, Math.Min(Landing(steps, at, steps[at].Second, first), last));
        }

        return Text(steps, first, last);
    }

    /// <summary>Gets whether any instruction takes a set or any character, or asks about its place.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    private static bool TakesMoreThanCharacters(PatternStep[] steps)
    {
        foreach (var step in steps)
        {
            if (step.Op is PatternOp.Set or PatternOp.Any or PatternOp.Anchor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets where a way out of an instruction lands, when that is inside or past a run of characters.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="at">The instruction.</param>
    /// <param name="offset">The way, counted from the instruction; 0 for none.</param>
    /// <param name="first">The start of the run.</param>
    /// <returns>The place the run can then start at.</returns>
    private static int Landing(PatternStep[] steps, int at, int offset, int first) =>
        steps[at].Op is PatternOp.Split or PatternOp.Jump && at + offset > first ? at + offset : first;

    /// <summary>Gets the text of a run of characters.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="first">The first of the run.</param>
    /// <param name="last">The one past its end.</param>
    /// <returns>The text.</returns>
    private static string Text(PatternStep[] steps, int first, int last)
    {
        if (first == last)
        {
            return string.Empty;
        }

        var characters = new char[last - first];
        for (var i = 0; i < characters.Length; i++)
        {
            characters[i] = (char)steps[first + i].Value;
        }

        return new(characters);
    }

    /// <summary>Follows every way through instructions that are characters and forward choices, preferred first.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="at">The place.</param>
    /// <param name="word">The characters so far.</param>
    /// <param name="found">The words so far.</param>
    /// <returns><see langword="false"/> for any other instruction, a way backwards or too many words.</returns>
    private static bool TryWalk(PatternStep[] steps, int at, string word, List<string> found)
    {
        var step = steps[at];
        if (step.Op == PatternOp.Match)
        {
            return Note(found, word);
        }

        if (step.Op == PatternOp.Character)
        {
            return TryWalk(steps, at + 1, word + (char)step.Value, found);
        }

        return step.Op == PatternOp.Jump
            ? step.First > 0 && TryWalk(steps, at + step.First, word, found)
            : step.Op == PatternOp.Split && TryWalk(steps, at + step.First, word, found) && TryWalk(steps, at + step.Second, word, found);
    }

    /// <summary>Adds a word.</summary>
    /// <param name="found">The words.</param>
    /// <param name="word">The word.</param>
    /// <returns><see langword="false"/> when there are too many.</returns>
    private static bool Note(List<string> found, string word)
    {
        found.Add(word);
        return found.Count <= MostWords;
    }

    /// <summary>Gets whether a word begins with one preferred to it.</summary>
    /// <param name="words">The words, preferred first.</param>
    /// <param name="index">The word.</param>
    /// <returns><see langword="true"/> when it does and is longer.</returns>
    private static bool StartsWithEarlier(List<string> words, int index)
    {
        for (var i = 0; i < index; i++)
        {
            if (words[index].Length > words[i].Length && words[index].StartsWith(words[i], StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
