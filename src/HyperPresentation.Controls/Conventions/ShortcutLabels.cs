// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Conventions;

/// <summary>Writes a keyboard shortcut the way a platform shows it in menus: ⌥⇧⌘S on macOS, Ctrl+Alt+Shift+S elsewhere.</summary>
public static class ShortcutLabels
{
    /// <summary>Writes a shortcut.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifiers held with it.</param>
    /// <returns>The label, or empty for no key.</returns>
    public static string Label(in InputConventions conventions, Key key, KeyModifiers modifiers)
    {
        if (key == Key.Other)
        {
            return string.Empty;
        }

        var label = new StringBuilder();
        if (conventions.SymbolShortcuts)
        {
            // macOS writes Control, Option, Shift, Command, then the key, with nothing between.
            Add(label, modifiers, KeyModifiers.Meta, "⌃", string.Empty);
            Add(label, modifiers, KeyModifiers.Alt, "⌥", string.Empty);
            Add(label, modifiers, KeyModifiers.Shift, "⇧", string.Empty);
            Add(label, modifiers, KeyModifiers.Control, "⌘", string.Empty);
            return label.Append(SymbolOf(key)).ToString();
        }

        Add(label, modifiers, KeyModifiers.Control, "Ctrl", "+");
        Add(label, modifiers, KeyModifiers.Alt, "Alt", "+");
        Add(label, modifiers, KeyModifiers.Shift, "Shift", "+");
        Add(label, modifiers, KeyModifiers.Meta, "Meta", "+");
        return label.Append(NameOf(key)).ToString();
    }

    /// <summary>Adds a modifier's mark when it is held.</summary>
    /// <param name="label">The label so far.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <param name="modifier">The modifier.</param>
    /// <param name="mark">Its mark.</param>
    /// <param name="joiner">What follows the mark.</param>
    private static void Add(StringBuilder label, KeyModifiers modifiers, KeyModifiers modifier, string mark, string joiner)
    {
        if ((modifiers & modifier) != 0)
        {
            _ = label.Append(mark).Append(joiner);
        }
    }

    /// <summary>Names a key in words.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name.</returns>
    private static string NameOf(Key key) => key switch
    {
        Key.PageUp => "Page Up",
        Key.PageDown => "Page Down",
        Key.Escape => "Esc",
        Key.Delete => "Del",
        Key.Back => "Backspace",
        Key.Plus => "+",
        Key.Minus => "-",
        _ => Shared(key),
    };

    /// <summary>Names a key with the symbol macOS shows.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The symbol, or the key's name.</returns>
    private static string SymbolOf(Key key) => key switch
    {
        Key.Left => "←",
        Key.Right => "→",
        Key.Up => "↑",
        Key.Down => "↓",
        Key.Enter => "↩",
        Key.Escape => "⎋",
        Key.Delete => "⌦",
        Key.Back => "⌫",
        Key.Tab => "⇥",
        _ => NameOf(key),
    };

    /// <summary>Names a key the same way on every platform: punctuation by its mark, digits by their figure, others by name.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name.</returns>
    private static string Shared(Key key) => key switch
    {
        Key.Comma => ",",
        Key.Period => ".",
        Key.Digit0 => "0",
        Key.Digit1 => "1",
        Key.Digit2 => "2",
        Key.Digit3 => "3",
        Key.Digit4 => "4",
        Key.Digit5 => "5",
        Key.Digit6 => "6",
        Key.Digit7 => "7",
        Key.Digit8 => "8",
        Key.Digit9 => "9",
        _ => key.ToString(),
    };
}
