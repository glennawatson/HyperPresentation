// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>A shortcut as a Cocoa menu item shows it: the key and the modifier keys held with it.</summary>
/// <param name="Key">The key's character, or empty when the item shows no shortcut.</param>
/// <param name="Modifiers">The <c>NSEventModifierFlags</c> of the keys held with it.</param>
[DebuggerDisplay("CocoaShortcut {Key} {Modifiers}")]
[SupportedOSPlatform("macos26.0")]
public readonly record struct CocoaShortcut(string Key, ulong Modifiers)
{
    /// <summary>The joiner between the keys of a shortcut.</summary>
    internal const char Joiner = '+';

    /// <summary>Gets the shortcut of an item that shows none; its key is empty rather than <see langword="null"/>, as AppKit needs a string.</summary>
    public static CocoaShortcut None { get; } = new(string.Empty, 0);

    /// <summary>Reads a shortcut as the app writes it, such as "Ctrl+Shift+Z", "Ctrl++" or "Delete".</summary>
    /// <param name="gesture">The shortcut, or <see langword="null"/>.</param>
    /// <returns>The shortcut; empty when there is none or its key has no character AppKit shows.</returns>
    public static CocoaShortcut From(string? gesture)
    {
        if (string.IsNullOrEmpty(gesture))
        {
            return None;
        }

        // A plus as the key itself is written as a second plus at the end.
        var keyStart = gesture.EndsWith("++", StringComparison.Ordinal) ? gesture.Length - 1 : gesture.LastIndexOf(Joiner) + 1;
        var key = CocoaShortcutKeys.KeyOf(gesture[keyStart..]);
        return key.Length == 0 ? None : new(key, CocoaShortcutKeys.ModifiersOf(gesture.AsSpan(0, Math.Max(keyStart - 1, 0))));
    }
}
