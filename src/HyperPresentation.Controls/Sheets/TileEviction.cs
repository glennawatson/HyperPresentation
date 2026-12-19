// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>Picks the tile to give up for another.</summary>
internal static class TileEviction
{
    /// <summary>Finds the entry to evict from a list. Entries looked up since they were last passed get a second chance.</summary>
    /// <param name="list">The list.</param>
    /// <param name="newest">The tile being added, which is never chosen: the tiles already there go before it.</param>
    /// <returns>The node to evict, or <see langword="null"/> when the list holds nothing but the newest tile.</returns>
    internal static LinkedListNode<CacheEntry>? Victim(LinkedList<CacheEntry> list, LinkedListNode<CacheEntry>? newest)
    {
        // A marked entry has its mark cleared and moves to the front, and so does the newest tile, so the loop ends within one
        // lap of the list once any other entry is in it.
        while (list.Last is { } last && (last != newest || list.Count > 1))
        {
            if (!last.Value.Referenced && last != newest)
            {
                return last;
            }

            last.ValueRef = last.ValueRef with { Referenced = false };
            list.Remove(last);
            list.AddFirst(last);
        }

        return null;
    }
}
