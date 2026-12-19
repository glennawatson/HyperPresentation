// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a sheet takes the place of the one before it while one row shows at a time.</summary>
public enum SheetTurnEffect
{
    /// <summary>The sheet appears at once.</summary>
    None = 0,

    /// <summary>The sheet fades in over the one before it.</summary>
    Fade = 1,

    /// <summary>A line sweeps across and leaves the sheet behind it.</summary>
    Wipe = 2,

    /// <summary>The sheet shows from the middle outwards, or from the edges inwards, along one axis.</summary>
    Split = 3,

    /// <summary>The sheet shows in a box that grows from the middle, or in a frame that closes in from the edges.</summary>
    Box = 4,

    /// <summary>The sheet slides in from one side over an empty view.</summary>
    Slide = 5,

    /// <summary>The sheet shows through strips that open together, like blinds.</summary>
    Blinds = 6,

    /// <summary>The sheet shows cell by cell in no pattern.</summary>
    Dissolve = 7,

    /// <summary>The sheet shows cell by cell in a sparkling sweep.</summary>
    Glitter = 8,

    /// <summary>The sheet slides in and pushes the one before it out.</summary>
    Push = 9,

    /// <summary>The sheet slides in over the one before it, which stays.</summary>
    Cover = 10,

    /// <summary>The sheet before slides away and uncovers the sheet under it, which stays.</summary>
    Uncover = 11,
}
