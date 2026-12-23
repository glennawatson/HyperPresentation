// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser;

/// <summary>Turns what the page says of keys, buttons and cursors into the toolkit's own types.</summary>
public static class BrowserInput
{
    /// <summary>The bits of the four modifier keys, which the page writes in the order of <see cref="KeyModifiers"/>.</summary>
    private const int ModifierMask = 0xF;

    /// <summary>The page's number for the second button, which is the right one for a right hand.</summary>
    private const double SecondButton = 2;

    /// <summary>The page's bit for the left button among the buttons held.</summary>
    private const int HeldLeft = 1;

    /// <summary>The page's bit for the right button among the buttons held.</summary>
    private const int HeldRight = 2;

    /// <summary>The page's bit for the middle button among the buttons held.</summary>
    private const int HeldMiddle = 4;

    /// <summary>The keys the page names with a word, by that word.</summary>
    private static readonly Dictionary<string, Key> Named = new(StringComparer.Ordinal)
    {
        ["ArrowLeft"] = Key.Left,
        ["ArrowRight"] = Key.Right,
        ["ArrowUp"] = Key.Up,
        ["ArrowDown"] = Key.Down,
        ["PageUp"] = Key.PageUp,
        ["PageDown"] = Key.PageDown,
        ["Home"] = Key.Home,
        ["End"] = Key.End,
        ["Enter"] = Key.Enter,
        ["Escape"] = Key.Escape,
        ["Delete"] = Key.Delete,
        ["Backspace"] = Key.Back,
        ["Tab"] = Key.Tab,
        ["Insert"] = Key.Insert,
        ["ContextMenu"] = Key.Menu,
        ["F1"] = Key.F1,
        ["F2"] = Key.F2,
        ["F3"] = Key.F3,
        ["F4"] = Key.F4,
        ["F5"] = Key.F5,
        ["F6"] = Key.F6,
        ["F7"] = Key.F7,
        ["F8"] = Key.F8,
        ["F9"] = Key.F9,
        ["F10"] = Key.F10,
        ["F11"] = Key.F11,
        ["F12"] = Key.F12,
    };

    /// <summary>The keys the page names with the character they type, by that character in capitals.</summary>
    private static readonly Dictionary<char, Key> Typed = new()
    {
        [' '] = Key.Space,
        ['+'] = Key.Plus,
        ['='] = Key.Plus,
        ['-'] = Key.Minus,
        [','] = Key.Comma,
        ['.'] = Key.Period,
        ['0'] = Key.Digit0,
        ['1'] = Key.Digit1,
        ['2'] = Key.Digit2,
        ['3'] = Key.Digit3,
        ['4'] = Key.Digit4,
        ['5'] = Key.Digit5,
        ['6'] = Key.Digit6,
        ['7'] = Key.Digit7,
        ['8'] = Key.Digit8,
        ['9'] = Key.Digit9,
        ['A'] = Key.A,
        ['B'] = Key.B,
        ['C'] = Key.C,
        ['D'] = Key.D,
        ['E'] = Key.E,
        ['F'] = Key.F,
        ['G'] = Key.G,
        ['H'] = Key.H,
        ['I'] = Key.I,
        ['J'] = Key.J,
        ['K'] = Key.K,
        ['L'] = Key.L,
        ['M'] = Key.M,
        ['N'] = Key.N,
        ['O'] = Key.O,
        ['P'] = Key.P,
        ['Q'] = Key.Q,
        ['R'] = Key.R,
        ['S'] = Key.S,
        ['T'] = Key.T,
        ['U'] = Key.U,
        ['V'] = Key.V,
        ['W'] = Key.W,
        ['X'] = Key.X,
        ['Y'] = Key.Y,
        ['Z'] = Key.Z,
    };

    /// <summary>Reads the modifier keys of an event.</summary>
    /// <param name="bits">The number the page wrote.</param>
    /// <returns>The modifiers.</returns>
    public static KeyModifiers Modifiers(double bits) => (KeyModifiers)((int)bits & ModifierMask);

    /// <summary>Reads the button that went down or came up.</summary>
    /// <param name="button">The page's number for the button: 0 for the main one, 1 for the middle and 2 for the second.</param>
    /// <returns>The button, or none for a button the toolkit does not follow.</returns>
    public static PointerButtons Button(double button) => button switch
    {
        0 => PointerButtons.Left,
        1 => PointerButtons.Middle,
        SecondButton => PointerButtons.Right,
        _ => PointerButtons.None,
    };

    /// <summary>Reads the buttons held while the pointer moves.</summary>
    /// <param name="buttons">The page's bits for the buttons held.</param>
    /// <returns>The buttons.</returns>
    public static PointerButtons Held(double buttons)
    {
        var bits = (int)buttons;
        return ((bits & HeldLeft) != 0 ? PointerButtons.Left : PointerButtons.None)
            | ((bits & HeldRight) != 0 ? PointerButtons.Right : PointerButtons.None)
            | ((bits & HeldMiddle) != 0 ? PointerButtons.Middle : PointerButtons.None);
    }

    /// <summary>Finds the key the page names.</summary>
    /// <param name="name">The page's name for the key, such as <c>ArrowLeft</c> or the character it types.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for one the toolkit has no name for.</returns>
    public static Key KeyOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (Named.TryGetValue(name, out var named))
        {
            return named;
        }

        return name.Length == 1 && Typed.TryGetValue(char.ToUpperInvariant(name[0]), out var typed) ? typed : Key.Other;
    }

    /// <summary>Finds the character a key types, when it types one.</summary>
    /// <param name="name">The page's name for the key.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="character">Receives the character.</param>
    /// <returns>
    /// <see langword="true"/> when the name is one character and no shortcut key is held. Control with Alt still types, because that is
    /// how the AltGr key arrives.
    /// </returns>
    public static bool TryTyped(string name, KeyModifiers held, out Rune character)
    {
        ArgumentNullException.ThrowIfNull(name);
        character = default;
        var shortcut = (held & KeyModifiers.Meta) != 0 || (held & (KeyModifiers.Control | KeyModifiers.Alt)) == KeyModifiers.Control;
        return !shortcut
            && Rune.DecodeFromUtf16(name, out character, out var used) == System.Buffers.OperationStatus.Done
            && used == name.Length
            && !Rune.IsControl(character);
    }

    /// <summary>Finds the HTML input mode that asks an on-screen keyboard for the keys a kind of text needs.</summary>
    /// <param name="purpose">The kind of text.</param>
    /// <returns>The input mode.</returns>
    public static string InputModeOf(TextContentPurpose purpose) => purpose switch
    {
        TextContentPurpose.Digits or TextContentPurpose.Pin => "numeric",
        TextContentPurpose.Number => "decimal",
        TextContentPurpose.Phone => "tel",
        TextContentPurpose.Url => "url",
        TextContentPurpose.Email => "email",
        _ => "text",
    };

    /// <summary>Finds the page's name for a pointer shape.</summary>
    /// <param name="cursor">The shape.</param>
    /// <returns>The CSS cursor.</returns>
    public static string CursorOf(PointerCursor cursor) => cursor switch
    {
        PointerCursor.Hand => "pointer",
        PointerCursor.Cross => "crosshair",
        PointerCursor.Text => "text",
        PointerCursor.Move => "move",
        PointerCursor.ResizeAcross => "ew-resize",
        PointerCursor.ResizeDown => "ns-resize",
        _ => "default",
    };
}
