// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The edge of a dock panel an element keeps to.</summary>
public enum DockSide
{
    /// <summary>No edge: the element takes the room the docked elements leave.</summary>
    None = 0,

    /// <summary>The top edge, across the room left.</summary>
    Top = 1,

    /// <summary>The bottom edge, across the room left.</summary>
    Bottom = 2,

    /// <summary>The left edge, down the room left.</summary>
    Left = 3,

    /// <summary>The right edge, down the room left.</summary>
    Right = 4,
}
