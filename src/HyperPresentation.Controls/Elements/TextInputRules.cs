// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Globalization;
using System.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Puts the characters given to a text field through its rules: the limit on how many text elements it holds, the case of its
/// letters, and the characters it allows. Every check costs no allocation; text is copied into a buffer on the stack, or a pooled one
/// for a long paste, only when a rule is set.
/// </summary>
public static class TextInputRules
{
    /// <summary>The first character after ASCII.</summary>
    private const char AsciiLimit = '\u0080';

    /// <summary>Gets whether a character is in a named set.</summary>
    /// <param name="set">The set.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is; always for <see cref="TextCharacterSet.Any"/>.</returns>
    public static bool Allows(TextCharacterSet set, Rune character) => set switch
    {
        TextCharacterSet.Digits => character.Value is >= '0' and <= '9',
        TextCharacterSet.Letters or TextCharacterSet.LettersOrDigits => IsLetterOrMark(character) || (set == TextCharacterSet.LettersOrDigits && Rune.IsDigit(character)),
        TextCharacterSet.Hexadecimal => character.IsAscii && char.IsAsciiHexDigit((char)character.Value),
        TextCharacterSet.DecimalNumber => Rune.IsDigit(character) || IsNumberSign(character),
        TextCharacterSet.PrintableAscii => character.Value is >= ' ' and <= '~',
        _ => true,
    };

    /// <summary>Gets whether a character passes the set and the allowed characters of the rules.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it passes both.</returns>
    public static bool Allows(TextRules rules, Rune character)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return Allows(rules.Set, character) && (rules.Allowed?.Contains(character) ?? true);
    }

    /// <summary>Counts the text elements of a text: what a reader sees as one character, such as a letter with its accents or a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of text elements.</returns>
    public static int Elements(ReadOnlySpan<char> text)
    {
        var count = 0;
        var rest = text;
        while (!rest.IsEmpty)
        {
            rest = rest[ElementLength(rest)..];
            count++;
        }

        return count;
    }

    /// <summary>Gives a character the case the rules ask for.</summary>
    /// <param name="casing">The case.</param>
    /// <param name="character">The character.</param>
    /// <returns>The character in that case.</returns>
    public static Rune Cased(TextCasing casing, Rune character) => casing switch
    {
        TextCasing.Upper => Rune.ToUpperInvariant(character),
        TextCasing.Lower => Rune.ToLowerInvariant(character),
        _ => character,
    };

    /// <summary>Gives a character that is a place of a mask the case the rules ask for.</summary>
    /// <param name="casing">The case.</param>
    /// <param name="character">The character, which is not part of a surrogate pair.</param>
    /// <returns>The character in that case.</returns>
    public static char Cased(TextCasing casing, char character) => casing switch
    {
        TextCasing.Upper => char.ToUpperInvariant(character),
        TextCasing.Lower => char.ToLowerInvariant(character),
        _ => character,
    };

    /// <summary>Works out how many text elements an edit may add before the text is at its limit.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="text">The text now.</param>
    /// <param name="start">Where the edit replaces from.</param>
    /// <param name="end">Where the edit replaces to.</param>
    /// <param name="insertLength">The most characters the edit adds.</param>
    /// <returns>The room, which is <see cref="int.MaxValue"/> when there is no limit or the edit cannot reach it, and never above that.</returns>
    public static int Room(TextRules rules, string text, int start, int end, int insertLength)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(text);

        // A character is at least one UTF-16 unit, so an edit that fits in units fits in elements without counting them.
        return rules.MaxLength <= 0 || text.Length - (end - start) + insertLength <= rules.MaxLength
            ? int.MaxValue
            : Math.Max(0, rules.MaxLength - Elements(text.AsSpan(0, start)) - Elements(text.AsSpan(end)));
    }

    /// <summary>
    /// Puts text through the rules: broken surrogates and characters the rules do not allow are left out, letters are given their case,
    /// and what is past the limit is cut off at a text element.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="source">The text.</param>
    /// <param name="destination">Where the result goes; at least as long as <paramref name="source"/>.</param>
    /// <param name="lineBreaks">Whether line breaks pass whatever the rules say, as they do in a field of several lines.</param>
    /// <param name="room">The most text elements the result may hold.</param>
    /// <param name="refused">What the rules kept out.</param>
    /// <returns>How many characters were written.</returns>
    public static int Shape(TextRules rules, ReadOnlySpan<char> source, Span<char> destination, bool lineBreaks, int room, out TextRefusal refused)
    {
        ArgumentNullException.ThrowIfNull(rules);
        refused = TextRefusal.None;
        var written = 0;
        var at = 0;
        while (at < source.Length)
        {
            var status = Rune.DecodeFromUtf16(source[at..], out var decoded, out var used);
            at += used;

            // Case comes first, so a field that makes capitals and allows A to Z takes a typed a.
            var rune = Cased(rules.Casing, decoded);
            if (status != OperationStatus.Done || (!(lineBreaks && rune.Value == '\n') && !Allows(rules, rune)))
            {
                refused |= TextRefusal.Character;
                continue;
            }

            written += rune.EncodeToUtf16(destination[written..]);
        }

        var kept = Fit(destination[..written], room);
        refused |= kept < written ? TextRefusal.Length : TextRefusal.None;
        return kept;
    }

    /// <summary>Puts a whole text through the rules, as text set from code is.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="text">The text.</param>
    /// <param name="lineBreaks">Whether line breaks pass whatever the rules say.</param>
    /// <returns>The text itself when the rules change nothing, else the text that is kept.</returns>
    public static string Shape(TextRules rules, string text, bool lineBreaks)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(text);
        if (!rules.IsActive || text.Length == 0)
        {
            return text;
        }

        Span<char> stack = stackalloc char[ShapedInsert.StackLength];
        using var shaped = ShapedInsert.Of(rules, text, lineBreaks, rules.MaxLength > 0 ? rules.MaxLength : int.MaxValue, stack);
        return shaped.Text.SequenceEqual(text) ? text : new(shaped.Text);
    }

    /// <summary>Gets the length of the text element a text starts with.</summary>
    /// <param name="text">The text, which is not empty.</param>
    /// <returns>The characters in the element.</returns>
    private static int ElementLength(ReadOnlySpan<char> text)
    {
        // An ASCII character followed by another is a whole element, except a carriage return, which a line feed joins to.
        var plain = text[0] < AsciiLimit && text[0] != '\r' && (text.Length == 1 || text[1] < AsciiLimit);
        return plain ? 1 : StringInfo.GetNextTextElementLength(text);
    }

    /// <summary>Gets how much of a text fits in a number of text elements.</summary>
    /// <param name="text">The text.</param>
    /// <param name="room">The most text elements.</param>
    /// <returns>The characters to keep, ending at the end of a text element.</returns>
    private static int Fit(ReadOnlySpan<char> text, int room)
    {
        if (text.Length <= room)
        {
            return text.Length;
        }

        var at = 0;
        for (var kept = 0; kept < room && at < text.Length; kept++)
        {
            at += ElementLength(text[at..]);
        }

        return at;
    }

    /// <summary>Gets whether a character is a sign or separator a typed number may hold: <c>+</c>, <c>-</c>, <c>.</c>, <c>,</c>, an apostrophe or a space.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsNumberSign(Rune character) => character.Value is '-' or '+' or '.' or ',' or '\'' or ' ';

    /// <summary>Gets whether a character is a letter, or a mark that joins one, such as an accent written as its own character.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsLetterOrMark(Rune character) =>
        Rune.IsLetter(character) || Rune.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
}
