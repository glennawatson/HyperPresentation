// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>The kinds of event a platform window reports to the app.</summary>
public enum WindowEventKind
{
    /// <summary>No event, which is what a default <see cref="WindowEvent"/> holds.</summary>
    None = 0,

    /// <summary>The user asked to close the window.</summary>
    CloseRequested = 1,

    /// <summary>The drawing area changed size. The event carries the new size.</summary>
    Resized = 2,

    /// <summary>Part of the window needs drawing again.</summary>
    Exposed = 3,

    /// <summary>A key went down. The event carries the platform key code and modifier bits.</summary>
    KeyDown = 4,

    /// <summary>A key came up.</summary>
    KeyUp = 5,

    /// <summary>A pointer button went down.</summary>
    PointerDown = 6,

    /// <summary>A pointer button came up.</summary>
    PointerUp = 7,

    /// <summary>The pointer moved.</summary>
    PointerMoved = 8,

    /// <summary>The wheel or touchpad scrolled. The event carries the vertical amount in <c>Y</c> and the horizontal amount in <c>X</c>.</summary>
    Scrolled = 9,

    /// <summary>A character was typed. The event carries its Unicode scalar value in <c>Code</c>. It follows the key down that made it.</summary>
    TextInput = 10,

    /// <summary>The pointer left the client area.</summary>
    PointerLeft = 11,

    /// <summary>The window's states changed. The event carries the new <see cref="WindowStates"/> in <c>Code</c>; see <see cref="WindowStateEvents"/>.</summary>
    StateChanged = 12,

    /// <summary>
    /// The window was rebuilt on a new connection to its display server. <see cref="IPlatformWindow.Backend"/> and
    /// <see cref="IPlatformWindow.NativeHandle"/> have new values, so whatever was made with the old ones is made again before this
    /// event is handled. The old ones are released after it.
    /// </summary>
    Reconnected = 13,

    /// <summary>
    /// An input method removed text beside the cursor: X UTF-16 characters before it and Y after it, of the text the window was
    /// given in <see cref="TextInputState.SurroundingText"/>. Any text committed with it follows.
    /// </summary>
    SurroundingDeleted = 14,

    /// <summary>
    /// An input method selected text of <see cref="TextInputState.SurroundingText"/>, from character X up to character Y, so that
    /// what it composes or commits next replaces it.
    /// </summary>
    SurroundingSelected = 15,

    /// <summary>
    /// The press the pointer events follow ended without a release, as when the window was rebuilt while the button was held: a
    /// held control lets go without acting. X and Y are where the pointer was last seen.
    /// </summary>
    PointerCancelled = 16,

    /// <summary>A display was added, removed or rearranged. The event carries nothing else.</summary>
    DisplaysChanged = 17,
}
