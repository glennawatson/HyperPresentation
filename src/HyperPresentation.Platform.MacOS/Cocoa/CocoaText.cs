// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Reads the text a key press types from the characters of its NSEvent.</summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaText
{
    /// <summary>The first character that prints.</summary>
    private const int FirstPrinting = 0x20;

    /// <summary>The character the delete key reports.</summary>
    private const int DeleteCharacter = 0x7F;

    /// <summary>The first of the private characters AppKit reports for arrow and function keys.</summary>
    private const int FirstFunctionKey = 0xF700;

    /// <summary>The last of the private characters AppKit reports for arrow and function keys.</summary>
    private const int LastFunctionKey = 0xF8FF;

    /// <summary>Reports the characters a key press types.</summary>
    /// <param name="characters">The characters of the key event, or <see langword="null"/> when it has none.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="events">Receives one text event for each character.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Report(string? characters, uint modifiers, IObserver<WindowEvent> events) => Report(characters.AsSpan(), modifiers, events);

    /// <summary>Reports the characters a key press types, read into a buffer so a key press allocates nothing.</summary>
    /// <param name="characters">The characters of the key event; empty when it has none.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="events">Receives one text event for each character.</param>
    public static void Report(ReadOnlySpan<char> characters, uint modifiers, IObserver<WindowEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        foreach (var rune in characters.EnumerateRunes())
        {
            if (IsText(rune.Value))
            {
                events.OnNext(new(WindowEventKind.TextInput, 0, 0, (uint)rune.Value, modifiers));
            }
        }
    }

    /// <summary>Tells whether a character a key reports is text. Arrow and function keys report characters from a private range, which are not.</summary>
    /// <param name="scalar">The Unicode scalar value.</param>
    /// <returns><see langword="true"/> for a character that can be typed into a box.</returns>
    public static bool IsText(int scalar) => scalar >= FirstPrinting && scalar != DeleteCharacter && scalar is < FirstFunctionKey or > LastFunctionKey;
}
