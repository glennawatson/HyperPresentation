// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Says whether a whole value matches a compiled pattern, as a regular expression attribute does: the first way the pattern
/// prefers must take the value from its start to its end. It never backtracks, allocates nothing once warm, and is bounded in
/// steps and time.
/// </summary>
public static class PatternMatcher
{
    /// <summary>The line feed.</summary>
    private const char LineFeed = '\n';

    /// <summary>The entries any match may add to a table: few enough that building costs no use much.</summary>
    private const int FewExtensions = 2;

    /// <summary>The characters of a value that pay for one more entry, a long value saving by each.</summary>
    private const int CharactersPerExtension = 128;

    /// <summary>Matches within the usual limits.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="token">Cancels the match.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PatternResult Match(TextPattern pattern, ReadOnlySpan<char> value, CancellationToken token) =>
        Match(pattern, value, PatternLimits.Default, token);

    /// <summary>Matches a whole value.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="limits">The limits on steps and time.</param>
    /// <param name="token">Cancels the match.</param>
    /// <returns>The result; <see cref="PatternOutcome.NotChecked"/> for a pattern that is not supported or a limit reached.</returns>
    public static PatternResult Match(TextPattern pattern, ReadOnlySpan<char> value, PatternLimits limits, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (pattern.Problem.Length > 0)
        {
            return new(PatternOutcome.NotChecked, $"the pattern {pattern.Problem}");
        }

        if (value.Length < pattern.Shortest || value.Length > pattern.Longest)
        {
            return PatternResult.NotMatched;
        }

        if (!pattern.Words.IsEmpty)
        {
            return Among(pattern.Words.Span, value);
        }

        return value.StartsWith(pattern.Start.AsSpan(), StringComparison.Ordinal) && value.EndsWith(pattern.End.AsSpan(), StringComparison.Ordinal)
            ? Scan(pattern, value, new(limits, token))
            : PatternResult.NotMatched;
    }

    /// <summary>Matches a value against the words a pattern is a choice of.</summary>
    /// <param name="words">The words.</param>
    /// <param name="value">The value.</param>
    /// <returns>The result.</returns>
    private static PatternResult Among(ReadOnlySpan<string> words, ReadOnlySpan<char> value)
    {
        foreach (var word in words)
        {
            if (value.SequenceEqual(word.AsSpan()))
            {
                return PatternResult.Matched;
            }
        }

        return PatternResult.NotMatched;
    }

    /// <summary>Matches a value whose length fits, by the table when it covers the value and by the instructions when not.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="budget">The steps and time.</param>
    /// <returns>The result.</returns>
    private static PatternResult Scan(TextPattern pattern, ReadOnlySpan<char> value, PatternBudget budget)
    {
        budget.Extensions = FewExtensions + (value.Length / CharactersPerExtension);
        var endsInLineFeed = pattern.HasLineEndAnchor && !value.IsEmpty && value[value.Length - 1] == LineFeed;
        if (endsInLineFeed)
        {
            return PatternSimulation.Run(pattern, value, ref budget);
        }

        return pattern.TableFor() is { } table && PatternTableRun.TryRun(table, value, ref budget, out var result)
            ? result
            : Untabled(pattern, value, ref budget);
    }

    /// <summary>Matches without a table: over the pattern's places, or its instructions when it has too many for that.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="value">The value.</param>
    /// <param name="budget">The steps and time.</param>
    /// <returns>The result.</returns>
    private static PatternResult Untabled(TextPattern pattern, ReadOnlySpan<char> value, ref PatternBudget budget) =>
        pattern.Follows() is { } follows
            ? PatternThreadRun.Run(follows, value, ref budget)
            : PatternSimulation.Run(pattern, value, ref budget);
}
