// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Compiles the pattern syntax validation attributes use. It reads in one pass with no recursion, and a pattern it does not
/// support gives a <see cref="TextPattern"/> that says why, never one that matches differently.
/// </summary>
public static class PatternCompiler
{
    /// <summary>Compiles a pattern within the usual limits.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="token">Cancels the reading.</param>
    /// <returns>The compiled pattern.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TextPattern Compile(string pattern, CancellationToken token) => Compile(pattern, PatternLimits.Default, token);

    /// <summary>Compiles a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="limits">The limits.</param>
    /// <param name="token">Cancels the reading.</param>
    /// <returns>The compiled pattern.</returns>
    public static TextPattern Compile(string pattern, PatternLimits limits, CancellationToken token)
    {
        if (pattern.Length > limits.MaxPatternLength)
        {
            return Refused($"is longer than {limits.MaxPatternLength} characters");
        }

        var reading = new PatternReading(pattern, limits);
        while (reading.More)
        {
            token.ThrowIfCancellationRequested();
            Next(reading);
        }

        if (reading.Frames.Count > 1)
        {
            reading.Fail("has a group that is not closed");
        }

        FailWhereTheFrameworkDiffers(reading);
        var steps = PatternAssembly.Finish(reading, reading.Frame);
        if (reading.Problem.Length > 0)
        {
            return Refused(reading.Problem);
        }

        steps.Add(new(PatternOp.Match, 0, 0, 0));
        var compiled = new TextPattern(string.Empty, [.. steps], [.. reading.Sets]);
        PatternAnalysis.Apply(compiled);
        return compiled;
    }

    /// <summary>
    /// Refuses the patterns whose answer from the framework is not the one they describe: it makes some repetitions before a
    /// boundary give nothing back, when giving back would have matched.
    /// </summary>
    /// <param name="reading">The reading.</param>
    private static void FailWhereTheFrameworkDiffers(PatternReading reading)
    {
        if (reading is { HasLazy: true, HasBoundary: true } or { HasRepeat: true, HasNonBoundary: true })
        {
            reading.Fail("repeats something beside \\B, or lazily beside \\b, which the framework does not match as written");
        }
    }

    /// <summary>Makes a pattern that is never matched.</summary>
    /// <param name="problem">Why.</param>
    /// <returns>The pattern.</returns>
    private static TextPattern Refused(string problem) => new(problem, [], []);

    /// <summary>Reads the next part of a pattern.</summary>
    /// <param name="reading">The reading.</param>
    private static void Next(PatternReading reading)
    {
        var next = reading.Take();
        switch (next)
        {
            case '(':
                {
                    Open(reading);
                    break;
                }

            case ')':
                {
                    Close(reading);
                    break;
                }

            case '|':
                {
                    PatternAssembly.EndBranch(reading.Frame);
                    break;
                }

            case '[':
                {
                    PatternSetReader.Read(reading);
                    break;
                }

            case '\\':
                {
                    PatternEscapes.Read(reading);
                    break;
                }

            default:
                {
                    Plain(reading, next);
                    break;
                }
        }
    }

    /// <summary>Reads a part that is one character of the pattern, or a repetition.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="next">The character.</param>
    private static void Plain(PatternReading reading, char next)
    {
        switch (next)
        {
            case '^':
                {
                    PatternAssembly.Anchor(reading, PatternAnchor.Start);
                    break;
                }

            case '$':
                {
                    PatternAssembly.Anchor(reading, PatternAnchor.End);
                    break;
                }

            case '.':
                {
                    PatternAssembly.Atom(reading, new(PatternOp.Any, 0, 0, 0));
                    break;
                }

            case '*' or '+' or '?':
                {
                    Repeat(reading, next == '+' ? 1 : 0, next == '?' ? 1 : -1);
                    break;
                }

            case '{' when TryCounts(reading, out var counts):
                {
                    Counted(reading, counts);
                    break;
                }

            default:
                {
                    PatternAssembly.Atom(reading, new(PatternOp.Character, next, 0, 0));
                    break;
                }
        }
    }

    /// <summary>Repeats the last thing, preferring fewer times when a <c>?</c> follows.</summary>
    /// <param name="reading">The reading, after the repetition.</param>
    /// <param name="least">The fewest times.</param>
    /// <param name="most">The most times, or -1.</param>
    private static void Repeat(PatternReading reading, int least, int most)
    {
        var lazy = reading.TryTake('?');
        PatternAssembly.Repeat(reading, least, most, lazy);
    }

    /// <summary>Repeats the last thing a counted number of times, checking the counts.</summary>
    /// <param name="reading">The reading, after the <c>}</c>.</param>
    /// <param name="counts">The counts.</param>
    private static void Counted(PatternReading reading, RepeatCounts counts)
    {
        var (least, most) = counts;
        if (least > reading.Limits.MaxRepeat || most > reading.Limits.MaxRepeat)
        {
            reading.Fail($"repeats more than {reading.Limits.MaxRepeat} times");
            return;
        }

        if (most >= 0 && most < least)
        {
            reading.Fail("has a repetition with its counts backwards");
            return;
        }

        Repeat(reading, least, most);
    }

    /// <summary>Reads the counts of a <c>{</c>, which is an ordinary character when none follow it.</summary>
    /// <param name="reading">The reading, after the <c>{</c>; moved past the <c>}</c> when there are counts.</param>
    /// <param name="counts">The counts.</param>
    /// <returns><see langword="true"/> when there are counts.</returns>
    private static bool TryCounts(PatternReading reading, out RepeatCounts counts)
    {
        counts = default;
        var close = reading.Text.IndexOf('}', reading.Position);
        if (close < 0)
        {
            return false;
        }

        var parts = reading.Text.Substring(reading.Position, close - reading.Position).Split(',');
        if (parts.Length > 1 + 1 || !TryCount(parts[0], out var least))
        {
            return false;
        }

        var most = least;
        if (parts.Length > 1 && !TryMost(parts[1], out most))
        {
            return false;
        }

        counts = new(least, most);
        reading.Position = close + 1;
        return true;
    }

    /// <summary>Reads the count after a comma, which may be left out for no most.</summary>
    /// <param name="text">The text.</param>
    /// <param name="most">The count, or -1.</param>
    /// <returns><see langword="true"/> when the text is a count or empty.</returns>
    private static bool TryMost(string text, out int most)
    {
        most = -1;
        return text.Length == 0 || TryCount(text, out most);
    }

    /// <summary>Reads a count: digits only. One too long to hold is kept as the largest, which the limit refuses.</summary>
    /// <param name="text">The text.</param>
    /// <param name="count">The count.</param>
    /// <returns><see langword="true"/> when it is digits.</returns>
    private static bool TryCount(string text, out int count)
    {
        count = 0;
        foreach (var character in text)
        {
            if (character is < '0' or > '9')
            {
                return false;
            }
        }

        if (text.Length == 0)
        {
            return false;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count))
        {
            count = int.MaxValue;
        }

        return true;
    }

    /// <summary>Opens a group.</summary>
    /// <param name="reading">The reading, after the <c>(</c>.</param>
    private static void Open(PatternReading reading)
    {
        if (reading.TryTake('?') && !TryGroupKind(reading))
        {
            reading.Fail("uses a lookaround, atomic group, option, comment or condition, which is not supported");
            return;
        }

        if (reading.Frames.Count > reading.Limits.MaxDepth)
        {
            reading.Fail($"has more than {reading.Limits.MaxDepth} groups inside one another");
            return;
        }

        reading.Frames.Add(new());
    }

    /// <summary>Reads the kind of a <c>(?</c> group, of which plain and named groups are supported.</summary>
    /// <param name="reading">The reading, after the <c>?</c>.</param>
    /// <returns><see langword="true"/> for a supported kind.</returns>
    private static bool TryGroupKind(PatternReading reading)
    {
        if (reading.TryTake(':'))
        {
            return true;
        }

        var closing = reading.Take() switch
        {
            '<' => '>',
            '\'' => '\'',
            _ => '\0',
        };
        var start = reading.Position;
        var end = closing == '\0' || start >= reading.Text.Length ? -1 : reading.Text.IndexOf(closing, start);
        for (var i = start; i < end; i++)
        {
            if (!PatternCharacters.IsWord(reading.Text[i]))
            {
                return false;
            }
        }

        reading.Position = end + 1;
        return end > start;
    }

    /// <summary>Closes a group.</summary>
    /// <param name="reading">The reading, after the <c>)</c>.</param>
    private static void Close(PatternReading reading)
    {
        if (reading.Frames.Count == 1)
        {
            reading.Fail("closes a group that is not open");
            return;
        }

        var frame = reading.Frame;
        var steps = PatternAssembly.Finish(reading, frame);
        reading.Frames.RemoveAt(reading.Frames.Count - 1);
        PatternAssembly.Atom(reading, steps, frame.AnyEmpty);
    }
}
