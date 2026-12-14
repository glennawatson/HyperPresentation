// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One kind of step of a session.</summary>
internal enum Act
{
    /// <summary>Presses and releases on a part.</summary>
    Click = 0,

    /// <summary>Presses on one part, moves to another and releases.</summary>
    Drag = 1,

    /// <summary>Moves the pointer over a part, or out of the window.</summary>
    Move = 2,

    /// <summary>Turns the wheel over a part.</summary>
    Scroll = 3,

    /// <summary>Presses a key.</summary>
    Key = 4,

    /// <summary>Types a character.</summary>
    Text = 5,

    /// <summary>A screen reader acts on a part.</summary>
    Reader = 6,

    /// <summary>The app calls a member of an element.</summary>
    Call = 7,

    /// <summary>The app changes the look.</summary>
    Restyle = 8,

    /// <summary>The window system reports a change.</summary>
    Window = 9,

    /// <summary>The app opens or closes one of the dialogs.</summary>
    Dialog = 10,

    /// <summary>The app plays, stops or moves a video.</summary>
    Video = 11,

    /// <summary>The app opens or closes a layer of its window.</summary>
    Host = 12,
}
