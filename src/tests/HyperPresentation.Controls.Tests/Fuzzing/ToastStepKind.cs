// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>The things a run of toast fuzzing does.</summary>
internal enum ToastStepKind
{
    /// <summary>Shows a toast with an action.</summary>
    ShowAction = 0,

    /// <summary>Shows a toast with no action.</summary>
    ShowPlain = 1,

    /// <summary>Moves the pointer to a point.</summary>
    MoveAnywhere = 2,

    /// <summary>Moves the pointer onto the action.</summary>
    MoveToAction = 3,

    /// <summary>Presses the left button at a point.</summary>
    PressAnywhere = 4,

    /// <summary>Presses the left button on the action.</summary>
    PressAction = 5,

    /// <summary>Lets go of the left button at a point.</summary>
    ReleaseAnywhere = 6,

    /// <summary>Lets go of the left button on the action.</summary>
    ReleaseAction = 7,

    /// <summary>Takes the pointer out of the window.</summary>
    PointerLeave = 8,

    /// <summary>Presses F6.</summary>
    F6 = 9,

    /// <summary>Presses Enter or Space.</summary>
    Confirm = 10,

    /// <summary>Presses Escape or Tab.</summary>
    Leave = 11,

    /// <summary>Moves the clock on and asks the toast to expire.</summary>
    AdvanceAndExpire = 12,

    /// <summary>Draws a frame.</summary>
    Draw = 13,

    /// <summary>Takes the toast down.</summary>
    Dismiss = 14,

    /// <summary>Moves the keyboard to the other button or off every control.</summary>
    FocusOther = 15,

    /// <summary>Resizes the window and draws.</summary>
    Resize = 16,
}
