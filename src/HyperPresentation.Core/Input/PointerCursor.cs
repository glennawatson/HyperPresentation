// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Input;

/// <summary>The pointer shapes the document view asks for, which each platform layer draws in its own way.</summary>
public enum PointerCursor
{
    /// <summary>No shape is asked for, so the pointer follows what is under it.</summary>
    Inherit = 0,

    /// <summary>The ordinary arrow.</summary>
    Arrow = 1,

    /// <summary>The hand, over something that can be clicked or dragged.</summary>
    Hand = 2,

    /// <summary>The cross, for choosing an area or point.</summary>
    Cross = 3,

    /// <summary>The text beam, over text that can be selected.</summary>
    Text = 4,

    /// <summary>The arrows of all four directions, while the pages are being moved.</summary>
    Move = 5,

    /// <summary>The left and right arrows, over a divider that resizes side by side panes.</summary>
    ResizeAcross = 6,

    /// <summary>The up and down arrows, over a divider that resizes stacked panes.</summary>
    ResizeDown = 7,
}
