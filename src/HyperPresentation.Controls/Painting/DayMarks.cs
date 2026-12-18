// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>How a day in a calendar is marked.</summary>
[Flags]
public enum DayMarks
{
    /// <summary>An ordinary day of the month shown.</summary>
    None = 0,

    /// <summary>The chosen day.</summary>
    Chosen = 1 << 0,

    /// <summary>The day it is now.</summary>
    Today = 1 << 1,

    /// <summary>A day of the month before or after.</summary>
    Outside = 1 << 2,

    /// <summary>The day under the pointer.</summary>
    Hovered = 1 << 3,

    /// <summary>The day the keyboard is on, while the keyboard is shown.</summary>
    Keyboard = 1 << 4,

    /// <summary>A day the app marks: drawn bold with a dot under it.</summary>
    Marked = 1 << 5,

    /// <summary>A day the user cannot choose: drawn faint, with no hover.</summary>
    Blocked = 1 << 6,

    /// <summary>A day inside a chosen run: a band across the whole cell.</summary>
    InRange = 1 << 7,

    /// <summary>The first day of a chosen run: a band on the cell's right half, under the chosen day's circle.</summary>
    RangeStart = 1 << 8,

    /// <summary>The last day of a chosen run: a band on the cell's left half, under the chosen day's circle.</summary>
    RangeEnd = 1 << 9,
}
