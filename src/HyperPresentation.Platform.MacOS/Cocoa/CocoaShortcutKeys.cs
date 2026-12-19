// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Turns a shortcut into the keys Cocoa uses.</summary>
internal static class CocoaShortcutKeys
{
    /// <summary>The Command key; the app reads Command as Control, so a Control shortcut is shown with Command.</summary>
    private const ulong CommandKey = 1 << 20;

    /// <summary>The Shift key.</summary>
    private const ulong ShiftKey = 1 << 17;

    /// <summary>The Option key, which the app reads as Alt.</summary>
    private const ulong OptionKey = 1 << 19;

    /// <summary>The characters AppKit shows for keys that have no character of their own.</summary>
    private static readonly Dictionary<string, string> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Delete"] = "\uF728",
        ["Del"] = "\uF728",
        ["Backspace"] = "\b",
        ["Home"] = "\uF729",
        ["End"] = "\uF72B",
        ["PageUp"] = "\uF72C",
        ["PageDown"] = "\uF72D",
        ["Up"] = "\uF700",
        ["Down"] = "\uF701",
        ["Left"] = "\uF702",
        ["Right"] = "\uF703",
        ["Tab"] = "\t",
        ["Enter"] = "\r",
        ["Esc"] = "\u001B",
        ["Escape"] = "\u001B",
        ["Space"] = " ",
        ["Plus"] = "+",
        ["Minus"] = "-",
        ["F1"] = "\uF704",
        ["F2"] = "\uF705",
        ["F3"] = "\uF706",
        ["F4"] = "\uF707",
        ["F5"] = "\uF708",
        ["F6"] = "\uF709",
        ["F7"] = "\uF70A",
        ["F8"] = "\uF70B",
        ["F9"] = "\uF70C",
        ["F10"] = "\uF70D",
        ["F11"] = "\uF70E",
        ["F12"] = "\uF70F",
    };

    /// <summary>Finds the character of a key.</summary>
    /// <param name="name">The key as the shortcut names it.</param>
    /// <returns>The character, lower case for a letter; empty when AppKit has none for it.</returns>
    internal static string KeyOf(string name) => name.Length == 1 ? name.ToLowerInvariant() : NamedKeys.GetValueOrDefault(name, string.Empty);

    /// <summary>Reads the modifier keys before the key.</summary>
    /// <param name="modifiers">The modifier keys, joined by plus signs.</param>
    /// <returns>The modifier flags.</returns>
    internal static ulong ModifiersOf(ReadOnlySpan<char> modifiers)
    {
        ulong flags = 0;
        foreach (var range in modifiers.Split(CocoaShortcut.Joiner))
        {
            var name = modifiers[range];
            flags |= name switch
            {
                "Ctrl" or "Cmd" => CommandKey,
                "Shift" => ShiftKey,
                "Alt" or "Option" => OptionKey,
                _ => 0,
            };
        }

        return flags;
    }
}
