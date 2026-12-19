// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The words one way of writing a chord uses for the modifiers, and how it names the keys.</summary>
/// <param name="Control">The word for Control.</param>
/// <param name="Alt">The word for Alt.</param>
/// <param name="Shift">The word for Shift.</param>
/// <param name="Meta">The word for Meta.</param>
/// <param name="Names">How the keys are named.</param>
[DebuggerDisplay("KeyChordWords: {Control}, {Alt}, {Shift}, {Meta}, {Names}")]
public readonly record struct KeyChordWords(string Control, string Alt, string Shift, string Meta, KeyNameStyle Names)
{
    /// <summary>The word for Shift, which every way of writing shares.</summary>
    private const string ShiftWord = "Shift";

    /// <summary>Gets the words of the stored form.</summary>
    public static KeyChordWords Stored { get; } = new("Ctrl", "Alt", ShiftWord, "Meta", KeyNameStyle.Stored);

    /// <summary>Gets the words people read on Windows and Linux.</summary>
    public static KeyChordWords Plain { get; } = new("Ctrl", "Alt", ShiftWord, "Meta", KeyNameStyle.Written);

    /// <summary>Gets the words people read on macOS, where Command is the shortcut key.</summary>
    public static KeyChordWords Mac { get; } = new("Cmd", "Option", ShiftWord, "Ctrl", KeyNameStyle.Written);

    /// <summary>Gets the words a screen reader says on Windows and Linux.</summary>
    public static KeyChordWords Spoken { get; } = new("Control", "Alt", ShiftWord, "Meta", KeyNameStyle.Spoken);

    /// <summary>Gets the words a screen reader says on macOS.</summary>
    public static KeyChordWords SpokenMac { get; } = new("Command", "Option", ShiftWord, "Control", KeyNameStyle.Spoken);

    /// <summary>Names a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name, or empty for a key that has none.</returns>
    public string KeyName(Key key)
    {
        if (key == Key.Other)
        {
            return string.Empty;
        }

        return Names == KeyNameStyle.Spoken ? KeySpeech.SpokenName(key) : ShortcutLabels.NameOf(key);
    }
}
