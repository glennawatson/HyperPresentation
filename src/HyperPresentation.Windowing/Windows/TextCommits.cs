// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Turns text an input method committed into the typed text events a text box takes, and finds places in text the way input methods count them.</summary>
public static class TextCommits
{
    /// <summary>Publishes committed text as one <see cref="WindowEventKind.TextInput"/> event for each Unicode scalar value.</summary>
    /// <param name="text">The committed text, or <see langword="null"/> or empty for none.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="events">Receives the events.</param>
    public static void Report(string? text, uint modifiers, IObserver<WindowEvent> events)
    {
        foreach (var rune in (text ?? string.Empty).EnumerateRunes())
        {
            events.OnNext(new(WindowEventKind.TextInput, 0, 0, (uint)rune.Value, modifiers));
        }
    }

    /// <summary>Turns a place counted in UTF-8 bytes, as Wayland and X11 input methods count, into an index in the text's UTF-16 characters.</summary>
    /// <param name="text">The text.</param>
    /// <param name="utf8Offset">The place in bytes. A negative value means none.</param>
    /// <returns>-1 for a negative place; the end of the text for a place past it; the start of the character a place in the middle of one falls in; else the index.</returns>
    public static int Utf16IndexOf(string text, int utf8Offset)
    {
        if (utf8Offset < 0)
        {
            return -1;
        }

        var bytes = 0;
        var index = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var next = bytes + rune.Utf8SequenceLength;
            if (next > utf8Offset)
            {
                return index;
            }

            bytes = next;
            index += rune.Utf16SequenceLength;
        }

        return text.Length;
    }
}
