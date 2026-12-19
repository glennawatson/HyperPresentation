// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Fills the cells of a calendar's month.</summary>
internal static class CalendarCells
{
    /// <summary>Fills a set with the days of a list.</summary>
    /// <param name="set">The set, emptied first.</param>
    /// <param name="dates">The days.</param>
    internal static void Fill(HashSet<DateOnly> set, IReadOnlyList<DateOnly> dates)
    {
        set.Clear();
        for (var i = 0; i < dates.Count; i++)
        {
            _ = set.Add(dates[i]);
        }
    }
}
