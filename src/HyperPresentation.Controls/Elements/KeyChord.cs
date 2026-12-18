// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>A key and the modifiers held with it, such as Control+Shift+S; the default is no shortcut.</summary>
/// <param name="Key">The key; <see cref="Key.Other"/> for none.</param>
/// <param name="Modifiers">The modifiers held with it.</param>
[DebuggerDisplay("KeyChord: {Modifiers}+{Key}")]
public readonly record struct KeyChord(Key Key, KeyModifiers Modifiers)
{
    /// <summary>Gets a value indicating whether the chord has no key.</summary>
    public bool IsEmpty => Key == Key.Other;

    /// <summary>
    /// Reads a chord written as modifiers and a key joined by plus signs, such as <c>Ctrl+Shift+S</c>. Names are not case sensitive;
    /// <c>Ctrl</c>, <c>Cmd</c> and <c>Win</c> stand for the Control and Meta modifiers, and a digit stands for its digit key.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The chord.</returns>
    /// <exception cref="FormatException">The text is not a chord.</exception>
    public static KeyChord Parse(string text) =>
        TryParse(text, out var chord) ? chord : throw new FormatException($"'{text}' is not a key chord such as Ctrl+Shift+S.");

    /// <summary>Reads a chord written as <see cref="Parse(string)"/> describes.</summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <param name="chord">The chord, or the empty chord when the text is not one.</param>
    /// <returns><see langword="true"/> when the text is a chord.</returns>
    public static bool TryParse(string? text, out KeyChord chord)
    {
        chord = default;
        return text is not null && KeyChordText.TryParse(text, out chord);
    }
}
