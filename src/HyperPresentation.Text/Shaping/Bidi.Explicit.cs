// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

namespace HyperPresentation.Text.Shaping;

/// <content>
/// The explicit direction controls (rules X1 to X10): embeddings, overrides and isolates. A line with none of them never comes here.
/// </content>
public static partial class Bidi
{
    /// <summary>What an isolate's start or end has in place of the other end when it has none.</summary>
    private const int NoMatch = -1;

    /// <summary>The lists of numbers a line with controls needs, each as long as the line: matches, open isolates, and one sequence's places and characters.</summary>
    private const int NumberLists = 4;

    /// <summary>Resolves the levels of a line that holds explicit direction controls.</summary>
    /// <param name="codePoints">The line's characters.</param>
    /// <param name="original">The type of each character.</param>
    /// <param name="work">Room for the type of each character after the controls.</param>
    /// <param name="baseLevel">The paragraph level.</param>
    /// <param name="levels">Receives the level of each character.</param>
    private static void ResolveExplicit(ReadOnlySpan<int> codePoints, ReadOnlySpan<BidiClass> original, Span<BidiClass> work, byte baseLevel, Span<byte> levels)
    {
        var count = original.Length;
        var types = ArrayPool<BidiClass>.Shared.Rent(count + count);
        var numbers = ArrayPool<int>.Shared.Rent(count * NumberLists);
        var depths = ArrayPool<byte>.Shared.Rent(count);
        try
        {
            var line = new BidiLine(codePoints, original, work, numbers.AsSpan(0, count), depths.AsSpan(0, count), baseLevel);

            // The list of open isolates is done with once they are matched, and is then where each sequence's brackets close.
            var spare = numbers.AsSpan(count, count);
            MatchIsolates(original, line.Matches, spare);
            Embed(line);
            var indices = numbers.AsSpan(count + count, count);
            var scratch = new BidiScratch(types.AsSpan(0, count), types.AsSpan(count, count), numbers.AsSpan(count * (NumberLists - 1), count), spare);
            for (var start = 0; start < count; start++)
            {
                if (!StartsSequence(line, start))
                {
                    continue;
                }

                var length = Gather(line, start, indices);
                ResolveSequence(line, indices[..length], scratch, levels);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(depths);
            ArrayPool<int>.Shared.Return(numbers);
            ArrayPool<BidiClass>.Shared.Return(types);
        }
    }

    /// <summary>Pairs each isolate's start with its end (definition BD9): an end closes the last start still open.</summary>
    /// <param name="original">The type of each character.</param>
    /// <param name="matches">Receives where each start's end and each end's start is, and <see cref="NoMatch"/> everywhere else.</param>
    /// <param name="open">Room for the starts still open.</param>
    private static void MatchIsolates(ReadOnlySpan<BidiClass> original, Span<int> matches, Span<int> open)
    {
        matches.Fill(NoMatch);
        var opened = 0;
        for (var at = 0; at < original.Length; at++)
        {
            if (IsIsolateStart(original[at]))
            {
                open[opened] = at;
                opened++;
            }
            else if (original[at] == BidiClass.PDI && opened > 0)
            {
                opened--;
                var start = open[opened];
                matches[start] = at;
                matches[at] = start;
            }
        }
    }

    /// <summary>
    /// Applies rules X1 to X9: sets the level the controls put each character at, makes a letter under an override read the way the
    /// override says, and leaves each embedding control as a boundary neutral at the level outside what it opens or closes.
    /// </summary>
    /// <param name="line">The line.</param>
    private static void Embed(BidiLine line)
    {
        Span<int> entries = stackalloc int[BidiEmbeddings.Capacity];
        var open = new BidiEmbeddings(entries, line.BaseLevel);
        for (var at = 0; at < line.Original.Length; at++)
        {
            var type = line.Original[at];
            if (IsEmbeddingStart(type))
            {
                line.Embedded[at] = open.Level;
                line.Work[at] = BidiClass.BN;
                open.Embed(type);
            }
            else if (IsIsolateStart(type))
            {
                line.Embedded[at] = open.Level;
                line.Work[at] = open.Forced;
                open.Isolate(ReadsRightToLeft(line.Original, line.Matches, at));
            }
            else
            {
                Close(ref open, type);
                line.Embedded[at] = open.Level;
                line.Work[at] = Placed(open.Forced, type);
            }
        }
    }

    /// <summary>Closes what a character closes, if it closes anything.</summary>
    /// <param name="open">What is open at the character.</param>
    /// <param name="type">The character's type.</param>
    private static void Close(ref BidiEmbeddings open, BidiClass type)
    {
        if (type == BidiClass.PDF)
        {
            open.EndEmbedding();
        }
        else if (type == BidiClass.PDI)
        {
            open.EndIsolate();
        }
    }

    /// <summary>Gets the type a character has once the controls open at it are applied (rules X6, X6a and X7).</summary>
    /// <param name="forced">The direction an override forces, or <see cref="BidiClass.ON"/> for none.</param>
    /// <param name="type">The character's own type.</param>
    /// <returns>The type the later rules see.</returns>
    private static BidiClass Placed(BidiClass forced, BidiClass type) => type switch
    {
        // An isolate's end is a neutral to the text around it, unless an override makes it a letter.
        BidiClass.PDI => forced,
        BidiClass.PDF => BidiClass.BN,
        BidiClass.BN or BidiClass.B => type,
        _ => forced == BidiClass.ON ? type : forced,
    };

    /// <summary>Determines the direction an isolate reads: as its control says, or for a first strong isolate as its own first letter does.</summary>
    /// <param name="original">The type of each character.</param>
    /// <param name="matches">Where each isolate's other end is.</param>
    /// <param name="start">The place of the isolate's start.</param>
    /// <returns><see langword="true"/> when it reads right to left.</returns>
    private static bool ReadsRightToLeft(ReadOnlySpan<BidiClass> original, ReadOnlySpan<int> matches, int start)
    {
        if (original[start] != BidiClass.FSI)
        {
            return original[start] == BidiClass.RLI;
        }

        var end = matches[start] < 0 ? original.Length : matches[start];
        for (var at = start + 1; at < end; at++)
        {
            var type = original[at];
            if (type is BidiClass.L or BidiClass.R or BidiClass.AL)
            {
                return type != BidiClass.L;
            }

            if (IsIsolateStart(type))
            {
                // The letters of an isolate inside this one are not this one's. One with no end takes the rest of the line.
                at = matches[at] < 0 ? end : matches[at];
            }
        }

        return false;
    }

    /// <summary>Determines whether a run of one level starts at a character, and is not the rest of an isolating run sequence begun earlier.</summary>
    /// <param name="line">The line.</param>
    /// <param name="start">The character's place.</param>
    /// <returns><see langword="true"/> when a sequence starts there.</returns>
    private static bool StartsSequence(BidiLine line, int start)
    {
        var startsRun = start == 0 || line.Embedded[start - 1] != line.Embedded[start];
        return startsRun && !(line.Original[start] == BidiClass.PDI && line.Matches[start] >= 0);
    }

    /// <summary>
    /// Lists the characters of the isolating run sequence that starts at a character (rule X10): the run of its level, and where that
    /// run ends at an isolate's start, the run that the isolate's end begins, and so on.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="start">The place of the sequence's first character.</param>
    /// <param name="indices">Receives the place of each character of the sequence.</param>
    /// <returns>The number of characters in the sequence.</returns>
    private static int Gather(BidiLine line, int start, Span<int> indices)
    {
        var count = 0;
        var at = start;
        var level = line.Embedded[start];
        while (at < line.Original.Length && line.Embedded[at] == level)
        {
            indices[count] = at;
            count++;
            var next = at + 1;

            // An isolate that took a level hides its text from this sequence, which goes on at the isolate's end.
            var crosses = line.Matches[at] > next && IsIsolateStart(line.Original[at]) && line.Embedded[next] != level;
            at = crosses ? line.Matches[at] : next;
        }

        return count;
    }

    /// <summary>Applies the weak, neutral and implicit rules to one isolating run sequence and writes its characters' levels.</summary>
    /// <param name="line">The line.</param>
    /// <param name="indices">The place of each character of the sequence.</param>
    /// <param name="scratch">Room to gather the sequence in.</param>
    /// <param name="levels">Receives the levels.</param>
    private static void ResolveSequence(BidiLine line, ReadOnlySpan<int> indices, BidiScratch scratch, Span<byte> levels)
    {
        var types = scratch.Types[..indices.Length];
        var original = scratch.Original[..indices.Length];
        var codePoints = scratch.CodePoints[..indices.Length];
        var first = indices[0];
        var last = indices[^1];
        int level = line.Embedded[first];
        int before = first == 0 ? line.BaseLevel : line.Embedded[first - 1];

        // A sequence that ends at an isolate with no end runs to the end of the paragraph.
        var unended = IsIsolateStart(line.Original[last]) && line.Matches[last] < 0;
        int after = last == line.Original.Length - 1 || unended ? line.BaseLevel : line.Embedded[last + 1];
        for (var at = 0; at < indices.Length; at++)
        {
            types[at] = line.Work[indices[at]];
            original[at] = line.Original[indices[at]];
            codePoints[at] = line.CodePoints[indices[at]];
        }

        var start = DirectionOf(Math.Max(level, before));
        ResolveWeak(types, start);
        ResolveBrackets(codePoints, original, types, scratch.Closes, start, DirectionOf(level));
        ResolveNeutral(types, start, DirectionOf(Math.Max(level, after)), DirectionOf(level));
        for (var at = 0; at < indices.Length; at++)
        {
            levels[indices[at]] = (byte)(level + Rise(level, types[at]));
        }
    }

    /// <summary>Gets the direction text at a level reads.</summary>
    /// <param name="level">The level.</param>
    /// <returns><see cref="BidiClass.R"/> for an odd level, and <see cref="BidiClass.L"/> for an even one.</returns>
    private static BidiClass DirectionOf(int level) => (level & 1) == 0 ? BidiClass.L : BidiClass.R;

    /// <summary>Determines whether a type opens an embedding or an override.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for the four controls that do.</returns>
    private static bool IsEmbeddingStart(BidiClass type) => type is >= BidiClass.LRE and <= BidiClass.RLO;

    /// <summary>Determines whether a type opens an isolate.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for the three controls that do.</returns>
    private static bool IsIsolateStart(BidiClass type) => type is >= BidiClass.LRI and <= BidiClass.FSI;
}
