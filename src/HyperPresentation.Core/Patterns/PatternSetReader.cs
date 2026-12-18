// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Core.Patterns;

/// <summary>Reads a set in square brackets.</summary>
internal static class PatternSetReader
{
    /// <summary>Reads a set and adds it.</summary>
    /// <param name="reading">The reading, after the <c>[</c>.</param>
    internal static void Read(PatternReading reading)
    {
        var negated = reading.TryTake('^');
        var ranges = new List<PatternRange>();
        var categories = new List<PatternCategory>();

        // A ] that comes first is a character of the set.
        var first = true;
        while (reading.More && (first || reading.Peek() != ']'))
        {
            Member(reading, ranges, categories);
            first = false;
        }

        if (!reading.TryTake(']'))
        {
            reading.Fail("has a set that is not closed");
            return;
        }

        reading.Sets.Add(new(negated, [.. ranges], [.. categories]));
        PatternAssembly.Atom(reading, new(PatternOp.Set, reading.Sets.Count - 1, 0, 0));
    }

    /// <summary>Reads one character, run or class of a set.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="ranges">The runs so far.</param>
    /// <param name="categories">The classes so far.</param>
    private static void Member(PatternReading reading, List<PatternRange> ranges, List<PatternCategory> categories)
    {
        var next = reading.Take();
        if (next == '\\' && PatternEscapes.TryCategory(reading, out var category))
        {
            categories.Add(category);
            if (IsRange(reading))
            {
                reading.Fail("has a set with a run that starts at a class, which is not supported");
            }

            return;
        }

        if (next == '-' && reading.Peek() == '[')
        {
            reading.Fail("takes one set from another, which is not supported");
            return;
        }

        var low = next == '\\' ? Escaped(reading) : next;
        if (!IsRange(reading))
        {
            ranges.Add(new(low, low));
            return;
        }

        reading.Position++;
        Run(reading, ranges, low);
    }

    /// <summary>Reads the end of a run.</summary>
    /// <param name="reading">The reading, after the <c>-</c>.</param>
    /// <param name="ranges">The runs so far.</param>
    /// <param name="low">The run's first character.</param>
    private static void Run(PatternReading reading, List<PatternRange> ranges, char low)
    {
        var next = reading.Take();
        if (next == '\\' && PatternEscapes.TryCategory(reading, out _))
        {
            reading.Fail("has a set with a run that ends at a class, which is not supported");
            return;
        }

        var high = next == '\\' ? Escaped(reading) : next;
        if (high < low)
        {
            reading.Fail("has a set with a run that is backwards");
            return;
        }

        ranges.Add(new(low, high));
    }

    /// <summary>Gets whether a <c>-</c> that makes a run comes next: one that does not end the set.</summary>
    /// <param name="reading">The reading.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsRange(PatternReading reading) =>
        reading.Peek() == '-' && reading.Position + 1 < reading.Text.Length && reading.Text[reading.Position + 1] is not (']' or '[');

    /// <summary>Reads an escaped character in a set, where <c>\b</c> is a backspace.</summary>
    /// <param name="reading">The reading, after the backslash.</param>
    /// <returns>The character.</returns>
    private static char Escaped(PatternReading reading) => reading.TryTake('b') ? '\b' : PatternEscapes.Character(reading);
}
