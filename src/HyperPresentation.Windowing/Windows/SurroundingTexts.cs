// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Cuts the text around a cursor to what an input method takes, and counts in it the way input methods do.</summary>
public static class SurroundingTexts
{
    /// <summary>
    /// Takes the part of a text around the cursor that fits in a number of UTF-8 bytes, as much before it as after it where the
    /// text allows, without splitting a character. An anchor outside the part is brought to its edge.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The cursor, in UTF-16 characters; a place outside the text is brought into it.</param>
    /// <param name="anchor">The other end of the selection.</param>
    /// <param name="maxBytes">The most bytes the part may take.</param>
    /// <returns>The part, where it starts, and the cursor and anchor within it.</returns>
    public static SurroundingWindow Around(string text, int cursor, int anchor, int maxBytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        cursor = Whole(text, Math.Clamp(cursor, 0, text.Length));
        anchor = Whole(text, Math.Clamp(anchor, 0, text.Length));
        var half = Math.Max(0, maxBytes) >> 1;
        var after = Forward(text, cursor, half);
        var start = Back(text, cursor, Math.Max(0, maxBytes) - Encoding.UTF8.GetByteCount(text.AsSpan(cursor, after)));

        // What is not used before the cursor goes to the text after it.
        var end = cursor + Forward(text, cursor, Math.Max(0, maxBytes) - Encoding.UTF8.GetByteCount(text.AsSpan(cursor - start, start)));
        var from = cursor - start;
        var part = from == 0 && end == text.Length ? text : text[from..end];
        return new(part, from, cursor - from, Math.Clamp(anchor - from, 0, part.Length));
    }

    /// <summary>Counts the UTF-16 characters of whole code points that lie within a number of UTF-8 bytes before a place.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The place.</param>
    /// <param name="bytes">The bytes; a code point they reach into is counted whole.</param>
    /// <returns>The characters.</returns>
    public static int UnitsBefore(string text, int index, int bytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        var at = Math.Clamp(index, 0, text.Length);
        var from = at;
        while (from > 0 && bytes > 0)
        {
            _ = Rune.DecodeLastFromUtf16(text.AsSpan(0, from), out var rune, out var units);
            bytes -= rune.Utf8SequenceLength;
            from -= units;
        }

        return at - from;
    }

    /// <summary>Counts the UTF-16 characters of whole code points that lie within a number of UTF-8 bytes after a place.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The place.</param>
    /// <param name="bytes">The bytes; a code point they reach into is counted whole.</param>
    /// <returns>The characters.</returns>
    public static int UnitsAfter(string text, int index, int bytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        var at = Math.Clamp(index, 0, text.Length);
        var to = at;
        while (to < text.Length && bytes > 0)
        {
            _ = Rune.DecodeFromUtf16(text.AsSpan(to), out var rune, out var units);
            bytes -= rune.Utf8SequenceLength;
            to += units;
        }

        return to - at;
    }

    /// <summary>Moves a place off the middle of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The place, within the text.</param>
    /// <returns>The place, before the pair when it was inside one.</returns>
    private static int Whole(string text, int index) =>
        index > 0 && index < text.Length && char.IsSurrogatePair(text[index - 1], text[index]) ? index - 1 : index;

    /// <summary>Counts the characters after a place whose code points fit wholly in a number of bytes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="from">The place.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The characters.</returns>
    private static int Forward(string text, int from, int bytes)
    {
        var to = from;
        while (to < text.Length)
        {
            var status = Rune.DecodeFromUtf16(text.AsSpan(to), out var rune, out var units);

            // A lone surrogate is written as the replacement character, which is what the status leaves in the rune.
            bytes -= status == OperationStatus.Done ? rune.Utf8SequenceLength : Rune.ReplacementChar.Utf8SequenceLength;
            if (bytes < 0)
            {
                break;
            }

            to += units;
        }

        return to - from;
    }

    /// <summary>Counts the characters before a place whose code points fit wholly in a number of bytes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="to">The place.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The characters.</returns>
    private static int Back(string text, int to, int bytes)
    {
        var from = to;
        while (from > 0)
        {
            var status = Rune.DecodeLastFromUtf16(text.AsSpan(0, from), out var rune, out var units);
            bytes -= status == OperationStatus.Done ? rune.Utf8SequenceLength : Rune.ReplacementChar.Utf8SequenceLength;
            if (bytes < 0)
            {
                break;
            }

            from -= units;
        }

        return to - from;
    }
}
