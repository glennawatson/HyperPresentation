// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Shapes;

/// <summary>A piece of a soft shadow: a corner tile, or a strip one pixel thick that is stretched along an edge.</summary>
public enum ShadowPart
{
    /// <summary>The top left corner.</summary>
    TopLeft = 0,

    /// <summary>The top right corner.</summary>
    TopRight = 1,

    /// <summary>The bottom left corner.</summary>
    BottomLeft = 2,

    /// <summary>The bottom right corner.</summary>
    BottomRight = 3,

    /// <summary>The strip along the top edge, one pixel wide.</summary>
    Top = 4,

    /// <summary>The strip along the bottom edge, one pixel wide.</summary>
    Bottom = 5,

    /// <summary>The strip along the left edge, one pixel tall.</summary>
    Left = 6,

    /// <summary>The strip along the right edge, one pixel tall.</summary>
    Right = 7,
}
