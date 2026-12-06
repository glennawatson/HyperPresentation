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
}
