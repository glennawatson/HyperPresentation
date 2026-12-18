// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Blocks;

/// <summary>Keeps a list's highlights in the order the painter reads them, and finds a block's.</summary>
public static class BlockHighlights
{
    /// <summary>Makes the sorted copy a list draws from, without the spans that cover nothing or start before the text.</summary>
    /// <param name="highlights">The highlights as set.</param>
    /// <returns>The highlights by block and then start.</returns>
    public static TextHighlight[] Sorted(IReadOnlyList<TextHighlight>? highlights)
    {
        if (highlights is null)
        {
            return [];
        }

        var kept = new List<TextHighlight>(highlights.Count);
        foreach (var highlight in highlights)
        {
            if (highlight.Block >= 0 && highlight.Start >= 0 && highlight.Length > 0)
            {
                kept.Add(highlight);
            }
        }

        TextHighlight[] sorted = [.. kept];
        Array.Sort(sorted, static (a, b) => a.Block != b.Block ? a.Block.CompareTo(b.Block) : a.Start.CompareTo(b.Start));
        return sorted;
    }

    /// <summary>Finds where a block's highlights start in sorted highlights.</summary>
    /// <param name="sorted">The highlights by block and then start.</param>
    /// <param name="block">The block's number.</param>
    /// <returns>The place of the block's first highlight, or where it would be.</returns>
    public static int FirstOf(TextHighlight[] sorted, int block)
    {
        ArgumentNullException.ThrowIfNull(sorted);
        var low = 0;
        var high = sorted.Length;
        while (low < high)
        {
            var middle = low + ((high - low) / Divisors.Half);
            if (sorted[middle].Block < block)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
