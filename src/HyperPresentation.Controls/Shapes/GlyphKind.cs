// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Shapes;

/// <summary>The small line drawings controls carry.</summary>
public enum GlyphKind
{
    /// <summary>No glyph.</summary>
    None = -1,

    /// <summary>The tick of a checked box.</summary>
    Check = 0,

    /// <summary>The bar of a box that is partly checked.</summary>
    Dash = 1,

    /// <summary>An arrow head pointing down, as on a combo box.</summary>
    ChevronDown = 2,

    /// <summary>An arrow head pointing up.</summary>
    ChevronUp = 3,

    /// <summary>An arrow head pointing left.</summary>
    ChevronLeft = 4,

    /// <summary>An arrow head pointing right, as on a menu row that opens a sub menu.</summary>
    ChevronRight = 5,

    /// <summary>The cross of a close button.</summary>
    Close = 6,

    /// <summary>A filled dot, as in a checked radio button.</summary>
    Dot = 7,

    /// <summary>A plus, as on a button that adds.</summary>
    Plus = 8,

    /// <summary>A minus, as on a button that removes or a window's minimise button.</summary>
    Minus = 9,

    /// <summary>A filled five-pointed star, as on a chosen rating.</summary>
    Star = 10,

    /// <summary>The outline of a five-pointed star, as on a rating not reached.</summary>
    StarOutline = 11,

    /// <summary>A square with a round hole, drawn in the colour behind a picture to show the picture as a circle.</summary>
    CircleMask = 12,
}
