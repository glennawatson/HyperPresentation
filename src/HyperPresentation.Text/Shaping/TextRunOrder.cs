// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.InteropServices;

namespace HyperPresentation.Text.Shaping;

/// <summary>Splits text into runs of one script and one direction.</summary>
internal static class TextRunOrder
{
    /// <summary>Splits text into characters.</summary>
    /// <param name="text">The text.</param>
    /// <param name="codePoints">Receives the characters.</param>
    /// <param name="clusters">Receives the UTF-16 index of each character.</param>
    /// <returns>The number of characters.</returns>
    internal static int Decode(ReadOnlySpan<char> text, int[] codePoints, int[] clusters)
    {
        var count = 0;
        var index = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            codePoints[count] = rune.Value;
            clusters[count] = index;
            count++;
            index += rune.Utf16SequenceLength;
        }

        return count;
    }

    /// <summary>Gets the paragraph level for a direction setting.</summary>
    /// <param name="direction">The setting.</param>
    /// <param name="codePoints">The text.</param>
    /// <returns>0 or 1.</returns>
    internal static byte BaseLevel(TextDirection direction, ReadOnlySpan<int> codePoints) => direction switch
    {
        TextDirection.LeftToRight => Bidi.LeftToRight,
        TextDirection.RightToLeft => Bidi.RightToLeft,
        _ => Bidi.FirstStrongLevel(codePoints),
    };

    /// <summary>Finds the script of each character; characters of no script take the script of their neighbours.</summary>
    /// <param name="codePoints">The text.</param>
    /// <param name="named">The script the caller named, or <see langword="null"/>.</param>
    /// <param name="scripts">Receives the script of each character.</param>
    internal static void ResolveScripts(ReadOnlySpan<int> codePoints, string? named, Span<ShapingScript> scripts)
    {
        if (!string.IsNullOrEmpty(named))
        {
            scripts.Fill(UnicodeScripts.Named(named));
            return;
        }

        var current = ShapingScript.Common;
        for (var i = 0; i < codePoints.Length; i++)
        {
            var script = UnicodeScripts.Of(codePoints[i]);
            current = script.IsCommon ? current : script;
            scripts[i] = current;
        }

        var next = ShapingScript.Common;
        for (var i = codePoints.Length - 1; i >= 0; i--)
        {
            next = scripts[i].IsCommon ? next : scripts[i];
            scripts[i] = next;
        }
    }

    /// <summary>Puts shaped runs in visual order (Unicode Standard Annex #9, rule L2) and reverses the glyphs of right-to-left runs.</summary>
    /// <param name="output">The glyphs, in logical order.</param>
    /// <param name="first">The index of the first glyph of the text.</param>
    /// <param name="segments">The runs in logical order.</param>
    internal static void Reorder(List<ShapedGlyph> output, int first, ReadOnlySpan<RunSpan> segments)
    {
        if (segments.Length == 1)
        {
            if ((segments[0].Level & 1) != 0)
            {
                output.Reverse(segments[0].Start, segments[0].Count);
            }

            return;
        }

        var order = new int[segments.Length];
        var flips = new bool[segments.Length];
        VisualOrder(segments, order, flips);
        var glyphs = CollectionsMarshal.AsSpan(output);
        var copy = ArrayPool<ShapedGlyph>.Shared.Rent(output.Count - first);
        try
        {
            glyphs[first..].CopyTo(copy);
            var at = first;
            foreach (var index in order)
            {
                var segment = segments[index];
                var target = glyphs.Slice(at, segment.Count);
                copy.AsSpan(segment.Start - first, segment.Count).CopyTo(target);
                if (flips[index])
                {
                    target.Reverse();
                }

                at += segment.Count;
            }
        }
        finally
        {
            ArrayPool<ShapedGlyph>.Shared.Return(copy);
        }
    }

    /// <summary>Works out the visual order of runs: from the highest level down to the lowest odd level, each sequence of runs at that level or above is reversed.</summary>
    /// <param name="segments">The runs in logical order.</param>
    /// <param name="order">Receives the runs' indexes in visual order.</param>
    /// <param name="flips">Receives whether each run's glyphs are reversed, which they are when the run is reversed an odd number of times.</param>
    private static void VisualOrder(ReadOnlySpan<RunSpan> segments, int[] order, bool[] flips)
    {
        var highest = 0;
        var lowestOdd = int.MaxValue;
        for (var i = 0; i < segments.Length; i++)
        {
            order[i] = i;
            highest = Math.Max(highest, segments[i].Level);
            lowestOdd = (segments[i].Level & 1) != 0 ? Math.Min(lowestOdd, segments[i].Level) : lowestOdd;
        }

        for (var level = highest; level >= lowestOdd; level--)
        {
            ReverseRunsAtOrAbove(segments, order, flips, level);
        }
    }

    /// <summary>Reverses each sequence of runs whose level is at least a level.</summary>
    /// <param name="segments">The runs in logical order.</param>
    /// <param name="order">The runs' indexes in their present order, changed in place.</param>
    /// <param name="flips">Whether each run is reversed, changed in place.</param>
    /// <param name="level">The level.</param>
    private static void ReverseRunsAtOrAbove(ReadOnlySpan<RunSpan> segments, int[] order, bool[] flips, int level)
    {
        var i = 0;
        while (i < order.Length)
        {
            if (segments[order[i]].Level < level)
            {
                i++;
                continue;
            }

            var end = i;
            while (end < order.Length && segments[order[end]].Level >= level)
            {
                flips[order[end]] = !flips[order[end]];
                end++;
            }

            Array.Reverse(order, i, end - i);
            i = end;
        }
    }
}
