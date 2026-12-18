// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>AppKit's <c>NSEventType</c> values the window reads. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
[SupportedOSPlatform("macos26.0")]
public enum CocoaEventType
{
    /// <summary>No event; AppKit has no type of this value.</summary>
    None = 0,

    /// <summary>The left button went down.</summary>
    LeftMouseDown = 1,

    /// <summary>The left button came up.</summary>
    LeftMouseUp = 2,

    /// <summary>The right button went down.</summary>
    RightMouseDown = 3,

    /// <summary>The right button came up.</summary>
    RightMouseUp = 4,

    /// <summary>The pointer moved with no button held.</summary>
    MouseMoved = 5,

    /// <summary>The pointer moved with the left button held.</summary>
    LeftMouseDragged = 6,

    /// <summary>The pointer moved with the right button held.</summary>
    RightMouseDragged = 7,

    /// <summary>The pointer entered a tracking area.</summary>
    MouseEntered = 8,

    /// <summary>The pointer left a tracking area.</summary>
    MouseExited = 9,

    /// <summary>A key went down.</summary>
    KeyDown = 10,

    /// <summary>A key came up.</summary>
    KeyUp = 11,

    /// <summary>An event the app posted, such as the one that wakes the window.</summary>
    ApplicationDefined = 15,

    /// <summary>A wheel turned or a trackpad scrolled.</summary>
    ScrollWheel = 22,

    /// <summary>Another button, such as the middle one, went down.</summary>
    OtherMouseDown = 25,

    /// <summary>Another button came up.</summary>
    OtherMouseUp = 26,

    /// <summary>The pointer moved with another button held.</summary>
    OtherMouseDragged = 27,
}
