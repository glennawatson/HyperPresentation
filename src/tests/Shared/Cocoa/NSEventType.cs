// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The kinds of <c>NSEvent</c>. The values are Apple's, from the SDK's headers.</summary>
internal enum NSEventType : long
{
    /// <summary><c>LeftMouseDown</c>.</summary>
    LeftMouseDown = 1,

    /// <summary><c>LeftMouseUp</c>.</summary>
    LeftMouseUp = 2,

    /// <summary><c>RightMouseDown</c>.</summary>
    RightMouseDown = 3,

    /// <summary><c>RightMouseUp</c>.</summary>
    RightMouseUp = 4,

    /// <summary><c>MouseMoved</c>.</summary>
    MouseMoved = 5,

    /// <summary><c>LeftMouseDragged</c>.</summary>
    LeftMouseDragged = 6,

    /// <summary><c>RightMouseDragged</c>.</summary>
    RightMouseDragged = 7,

    /// <summary><c>MouseEntered</c>.</summary>
    MouseEntered = 8,

    /// <summary><c>MouseExited</c>.</summary>
    MouseExited = 9,

    /// <summary><c>KeyDown</c>.</summary>
    KeyDown = 10,

    /// <summary><c>KeyUp</c>.</summary>
    KeyUp = 11,

    /// <summary><c>SystemDefined</c>.</summary>
    SystemDefined = 14,

    /// <summary><c>ApplicationDefined</c>.</summary>
    ApplicationDefined = 15,

    /// <summary><c>ScrollWheel</c>.</summary>
    ScrollWheel = 22,

    /// <summary><c>OtherMouseDown</c>.</summary>
    OtherMouseDown = 25,

    /// <summary><c>OtherMouseUp</c>.</summary>
    OtherMouseUp = 26,

    /// <summary><c>OtherMouseDragged</c>.</summary>
    OtherMouseDragged = 27,
}
