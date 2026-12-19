// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>What a control is going through, which decides how it is drawn.</summary>
[Flags]
public enum ControlState
{
    /// <summary>At rest.</summary>
    None = 0,

    /// <summary>The pointer is over it.</summary>
    Hovered = 1 << 0,

    /// <summary>It is held down.</summary>
    Pressed = 1 << 1,

    /// <summary>The keyboard is on it.</summary>
    Focused = 1 << 2,

    /// <summary>It cannot be used.</summary>
    Disabled = 1 << 3,

    /// <summary>It is checked, chosen or on.</summary>
    Checked = 1 << 4,

    /// <summary>It is the button the Enter key presses.</summary>
    Default = 1 << 5,

    /// <summary>It is partly checked, as a box over a mixed group.</summary>
    Mixed = 1 << 6,

    /// <summary>It can be read and selected but not changed.</summary>
    ReadOnly = 1 << 7,

    /// <summary>Its value is not valid, and a message says why.</summary>
    Invalid = 1 << 8,

    /// <summary>It stands on a bar or fills a docked pane, so it shows no frame until it is pointed at, pressed, checked or focused.</summary>
    Flat = 1 << 9,
}
