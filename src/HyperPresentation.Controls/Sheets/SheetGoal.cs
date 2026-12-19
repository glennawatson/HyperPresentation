// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A place a sheet view is asked to go to, such as a search match, a link's target or where someone stopped reading. The zoom stays as it is.</summary>
/// <param name="Version">A number the app changes to ask again for a place the view has since been scrolled away from.</param>
/// <param name="Spot">The place to put at the top of the view when no area is given.</param>
[DebuggerDisplay("SheetGoal {Version}: {Spot}, {Area}")]
public readonly record struct SheetGoal(int Version, SheetSpot Spot)
{
    /// <summary>Gets the area to show instead, a third of the way down the view; an area with no size is a point.</summary>
    public SheetArea? Area { get; init; }

    /// <summary>Gets a value indicating whether the view scrolls just enough to show the area, and not at all while it shows, as following a text caret does.</summary>
    public bool IsGentle { get; init; }
}
