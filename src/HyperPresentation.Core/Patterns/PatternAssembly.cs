// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Core.Patterns;

/// <summary>Puts the instructions of a pattern together as its parts are read.</summary>
internal static class PatternAssembly
{
    /// <summary>What is wrong with a pattern that compiles to too much.</summary>
    private const string TooLarge = "is too large once its repetitions are written out";

    /// <summary>The instructions a choice between two branches adds: a split before one and a jump after it.</summary>
    private const int ChoiceSteps = 2;

    /// <summary>Adds a thing that takes text, or a whole group, which a repetition may follow.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="steps">Its instructions.</param>
    /// <param name="empty">Whether it can match no characters.</param>
    internal static void Atom(PatternReading reading, List<PatternStep> steps, bool empty)
    {
        var frame = reading.Frame;
        Begin(frame, empty);
        frame.Current.AddRange(steps);
        Measure(reading, frame.Current.Count);
    }

    /// <summary>Adds one instruction that takes text.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="step">The instruction.</param>
    internal static void Atom(PatternReading reading, PatternStep step)
    {
        Begin(reading.Frame, false);
        reading.Frame.Current.Add(step);
        Measure(reading, reading.Frame.Current.Count);
    }

    /// <summary>Ends a group, or the pattern, giving the instructions of its whole.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="frame">The group.</param>
    /// <returns>The instructions; <see cref="PatternFrame.AnyEmpty"/> then says whether they can match no characters.</returns>
    internal static List<PatternStep> Finish(PatternReading reading, PatternFrame frame)
    {
        // A group with no choice in it is its one branch as it stands.
        if (frame.Branches.Count == 0)
        {
            frame.AnyEmpty = frame.BranchEmpty && frame.AtomEmpty;
            return frame.Current;
        }

        EndBranch(frame);
        return Join(reading, frame);
    }

    /// <summary>Adds an anchor, which takes no text and which no repetition may follow.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="anchor">The anchor.</param>
    internal static void Anchor(PatternReading reading, PatternAnchor anchor)
    {
        reading.HasBoundary |= anchor >= PatternAnchor.Boundary;
        reading.HasNonBoundary |= anchor == PatternAnchor.NotBoundary;
        Begin(reading.Frame, true);
        reading.Frame.Current.Add(new(PatternOp.Anchor, (int)anchor, 0, 0));
        reading.Frame.AtomStart = -1;
        Measure(reading, reading.Frame.Current.Count);
    }

    /// <summary>Repeats the last thing read.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="least">The fewest times.</param>
    /// <param name="most">The most times, or -1 for no most.</param>
    /// <param name="lazy">Whether fewer times are preferred.</param>
    internal static void Repeat(PatternReading reading, int least, int most, bool lazy)
    {
        reading.HasLazy |= lazy;
        reading.HasRepeat = true;
        var frame = reading.Frame;
        if (frame.AtomStart < 0)
        {
            reading.Fail("repeats nothing");
            return;
        }

        // A fixed count only writes the run out again; with a choice of count, an empty round would be ambiguous.
        if (frame.AtomEmpty && least != most)
        {
            reading.Fail("repeats something that can match no characters, which is not supported");
            return;
        }

        var start = frame.AtomStart;
        var atom = frame.Current.GetRange(start, frame.Current.Count - start);
        frame.Current.RemoveRange(start, atom.Count);
        if ((long)(most < 0 ? least + 1 : most) * (atom.Count + ChoiceSteps) > reading.Limits.MaxProgram)
        {
            reading.Fail(TooLarge);
            return;
        }

        for (var i = 0; i < least; i++)
        {
            frame.Current.AddRange(atom);
        }

        if (most < 0)
        {
            Loop(frame.Current, atom, lazy);
        }
        else
        {
            Optionals(frame.Current, atom, most - least, lazy);
        }

        frame.AtomEmpty |= least == 0;
        frame.AtomStart = -1;
        Measure(reading, frame.Current.Count);
    }

    /// <summary>Ends the branch being read, at a <c>|</c> or the end of its group.</summary>
    /// <param name="frame">The group.</param>
    internal static void EndBranch(PatternFrame frame)
    {
        frame.AnyEmpty |= frame.BranchEmpty && frame.AtomEmpty;
        frame.Branches.Add([.. frame.Current]);
        frame.Current.Clear();
        frame.AtomStart = -1;
        frame.AtomEmpty = true;
        frame.BranchEmpty = true;
    }

    /// <summary>Joins the branches of a group into one run that tries them in order.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="frame">The group, whose last branch has ended.</param>
    /// <returns>The instructions.</returns>
    internal static List<PatternStep> Join(PatternReading reading, PatternFrame frame)
    {
        if (OneSet(reading, frame.Branches) is { } single)
        {
            return single;
        }

        var joined = frame.Branches[frame.Branches.Count - 1];
        for (var i = frame.Branches.Count - 1 - 1; i >= 0 && joined.Count <= reading.Limits.MaxProgram; i--)
        {
            var branch = frame.Branches[i];
            var choice = new List<PatternStep>(branch.Count + joined.Count + ChoiceSteps) { new(PatternOp.Split, 0, 1, branch.Count + ChoiceSteps) };
            choice.AddRange(branch);
            choice.Add(new(PatternOp.Jump, 0, joined.Count + 1, 0));
            choice.AddRange(joined);
            joined = choice;
        }

        Measure(reading, joined.Count);
        return joined;
    }

    /// <summary>
    /// Writes a choice between single characters or sets as one set, which is one place to follow where each branch would
    /// be another. Every branch goes on to the same instructions, so which is preferred cannot be told.
    /// </summary>
    /// <param name="reading">The reading.</param>
    /// <param name="branches">The branches.</param>
    /// <returns>The one instruction, or <see langword="null"/> when a branch is anything else, or a set of all but some.</returns>
    private static List<PatternStep>? OneSet(PatternReading reading, List<List<PatternStep>> branches)
    {
        var ranges = new List<PatternRange>();
        var categories = new List<PatternCategory>();
        foreach (var branch in branches)
        {
            if (branch.Count != 1 || branch[0] is not { Op: PatternOp.Character or PatternOp.Set } step)
            {
                return null;
            }

            if (step.Op == PatternOp.Character)
            {
                ranges.Add(new((char)step.Value, (char)step.Value));
                continue;
            }

            var set = reading.Sets[step.Value];
            if (set.Negated)
            {
                return null;
            }

            ranges.AddRange(set.Ranges);
            categories.AddRange(set.Categories);
        }

        reading.Sets.Add(new(false, [.. ranges], [.. categories]));
        return [new(PatternOp.Set, reading.Sets.Count - 1, 0, 0)];
    }

    /// <summary>Starts a new last thing.</summary>
    /// <param name="frame">The group.</param>
    /// <param name="empty">Whether it can match no characters.</param>
    private static void Begin(PatternFrame frame, bool empty)
    {
        frame.BranchEmpty &= frame.AtomEmpty;
        frame.AtomStart = frame.Current.Count;
        frame.AtomEmpty = empty;
    }

    /// <summary>Adds a repetition with no most: a split that enters the run or passes it, and a jump back to the split.</summary>
    /// <param name="steps">Where to add.</param>
    /// <param name="atom">The run repeated.</param>
    /// <param name="lazy">Whether passing it is preferred.</param>
    private static void Loop(List<PatternStep> steps, List<PatternStep> atom, bool lazy)
    {
        steps.Add(Choice(atom.Count + ChoiceSteps, lazy));
        steps.AddRange(atom);
        steps.Add(new(PatternOp.Jump, 0, -(atom.Count + 1), 0));
    }

    /// <summary>Adds copies that may each be left out, together with all after it.</summary>
    /// <param name="steps">Where to add.</param>
    /// <param name="atom">The run repeated.</param>
    /// <param name="count">The number of copies.</param>
    /// <param name="lazy">Whether leaving them out is preferred.</param>
    private static void Optionals(List<PatternStep> steps, List<PatternStep> atom, int count, bool lazy)
    {
        for (var i = count; i > 0; i--)
        {
            steps.Add(Choice(i * (atom.Count + 1), lazy));
            steps.AddRange(atom);
        }
    }

    /// <summary>Makes a split between the next instruction and one further on.</summary>
    /// <param name="past">How far on the other way is.</param>
    /// <param name="lazy">Whether the further way is preferred.</param>
    /// <returns>The split.</returns>
    private static PatternStep Choice(int past, bool lazy) =>
        lazy ? new(PatternOp.Split, 0, past, 1) : new(PatternOp.Split, 0, 1, past);

    /// <summary>Stops a pattern that has grown past the limit.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="count">The instructions so far.</param>
    private static void Measure(PatternReading reading, int count)
    {
        if (count <= reading.Limits.MaxProgram)
        {
            return;
        }

        reading.Fail(TooLarge);
    }
}
