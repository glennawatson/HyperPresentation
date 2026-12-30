// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser;

/// <summary>What one record from the page says happened. The numbers are the ones <c>Browser.js</c> writes.</summary>
public enum BrowserEventKind
{
    /// <summary>A record this version does not know, which is skipped.</summary>
    None = 0,

    /// <summary>The canvas has a new size: width, height and scale.</summary>
    Resize = 1,

    /// <summary>A pointer button went down: x, y, the button and the modifiers.</summary>
    PointerDown = 2,

    /// <summary>A pointer button came up: x, y, the button and the modifiers.</summary>
    PointerUp = 3,

    /// <summary>The pointer moved: x, y, the buttons held and the modifiers.</summary>
    PointerMove = 4,

    /// <summary>The pointer left the canvas.</summary>
    PointerLeave = 5,

    /// <summary>A press ended without the button coming up: x and y.</summary>
    PointerCancel = 6,

    /// <summary>The wheel turned: notches left, notches up, nothing, and the modifiers.</summary>
    Wheel = 7,

    /// <summary>A key went down: the number of its name's text, nothing, whether it repeats, and the modifiers.</summary>
    KeyDown = 8,

    /// <summary>A key came up: the number of its name's text, nothing, nothing, and the modifiers.</summary>
    KeyUp = 9,

    /// <summary>The display is ready for the frame that was asked for.</summary>
    Frame = 10,

    /// <summary>The canvas got or lost the keyboard: 1 or 0.</summary>
    Active = 11,

    /// <summary>The page was hidden or shown: 1 or 0.</summary>
    Hidden = 12,

    /// <summary>The canvas filled the screen or stopped: 1 or 0.</summary>
    FullScreen = 13,

    /// <summary>The person pasted: the number of the pasted text.</summary>
    Paste = 14,

    /// <summary>What the person prefers changed: dark colours, more contrast and less motion, each 1 or 0.</summary>
    Preferences = 15,

    /// <summary>The browser gave the GPU back after taking it away, so the window makes a new device.</summary>
    ContextRestored = 16,

    /// <summary>An input method is building text: the text's number, then where its cursor starts and ends. An empty text ends it.</summary>
    Composition = 17,

    /// <summary>Text arrived whole, from an input method, an on-screen keyboard or dictation: the text's number.</summary>
    TextCommitted = 18,

    /// <summary>The person is leaving the page, and the program is asked whether its window may close.</summary>
    CloseAsked = 19,

    /// <summary>Files were dropped on the canvas: first and second are where, in device pixels.</summary>
    Drop = 20,

    /// <summary>The page's address moved to another place in the app.</summary>
    Place = 21,
}
