// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>What an input method is told about the control that takes the text.</summary>
/// <param name="Caret">The text cursor's rectangle in the drawing area, in device pixels.</param>
/// <param name="Purpose">What the text is for.</param>
/// <param name="Hints">How the text should be treated.</param>
[DebuggerDisplay("TextInputState {Purpose} at {Caret}")]
public readonly record struct TextInputState(TextInputArea Caret, TextContentPurpose Purpose, TextContentHints Hints)
{
    /// <summary>
    /// Gets the control\x27s text around which the input method composes, without the composition, or <see langword="null"/> when
    /// it is not to be told: a password, sensitive text, or no text control.
    /// </summary>
    public string? SurroundingText { get; init; }

    /// <summary>Gets where the cursor is in <see cref="SurroundingText"/>, in UTF-16 characters.</summary>
    public int SurroundingCursor { get; init; }

    /// <summary>Gets the other end of the selection in <see cref="SurroundingText"/>; the cursor\x27s place when nothing is selected.</summary>
    public int SurroundingAnchor { get; init; }

    /// <summary>
    /// Gets a value indicating whether the control's text can only be read. The platform is still told where the cursor is, so that a screen
    /// magnifier can follow it, and is asked for no on-screen keyboard.
    /// </summary>
    public bool IsReadOnly { get; init; }
}
