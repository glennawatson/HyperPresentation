// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>Works out in advance what lets a value be refused or accepted quickly.</summary>
internal static class PatternAnalysis
{
    /// <summary>A length larger than any match, for a way that leads nowhere.</summary>
    private const int Unreachable = int.MaxValue / 2;

    /// <summary>Records on a compiled pattern its lengths and its plain text.</summary>
    /// <param name="pattern">The pattern.</param>
    internal static void Apply(TextPattern pattern)
    {
        var steps = pattern.Steps;
        var repeats = false;
        foreach (var step in steps)
        {
            repeats |= step.Op == PatternOp.Jump && step.First < 0;
            pattern.HasLineEndAnchor |= step.Op == PatternOp.Anchor && step.Value == (int)PatternAnchor.End;
        }

        pattern.Shortest = Length(steps, false);
        pattern.Longest = repeats ? int.MaxValue : Length(steps, true);
        pattern.Words = PatternWords.Of(steps);
        pattern.Start = PatternWords.Start(steps);
        pattern.End = PatternWords.End(steps);
    }

    /// <summary>
    /// Gets the fewest or most characters from the start to the end, working back from the end. A way backwards is a repetition,
    /// which cannot make a match shorter, so it is left out.
    /// </summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="longest">Whether the most is wanted.</param>
    /// <returns>The number of characters.</returns>
    private static int Length(PatternStep[] steps, bool longest)
    {
        var lengths = new int[steps.Length];
        for (var i = steps.Length - 1 - 1; i >= 0; i--)
        {
            var step = steps[i];
            lengths[i] = step.Op switch
            {
                PatternOp.Anchor => lengths[i + 1],
                PatternOp.Jump => At(lengths, i + step.First, i),
                PatternOp.Split => Either(At(lengths, i + step.First, i), At(lengths, i + step.Second, i), longest),
                _ => lengths[i + 1] + 1,
            };
        }

        return lengths[0];
    }

    /// <summary>Gets the length from a place, treating a way backwards as leading nowhere.</summary>
    /// <param name="lengths">The lengths found.</param>
    /// <param name="target">The place.</param>
    /// <param name="from">The place it is reached from.</param>
    /// <returns>The length.</returns>
    private static int At(int[] lengths, int target, int from) => target > from ? lengths[target] : Unreachable;

    /// <summary>Gets the length of the better of two ways.</summary>
    /// <param name="first">One way's length.</param>
    /// <param name="second">The other's.</param>
    /// <param name="longest">Whether the longer is wanted.</param>
    /// <returns>The length.</returns>
    private static int Either(int first, int second, bool longest) => longest ? Math.Max(first, second) : Math.Min(first, second);
}
