// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Scripts;

/// <summary>
/// Splits a script into its pieces, which is as much of the language as the style rules need: comments, texts and patterns are
/// kept whole and their insides never read, and every other piece says how many braces are open around it.
/// </summary>
internal static class ScriptTokens
{
    /// <summary>The marks after which a slash starts a pattern and is not a division.</summary>
    private const string BeforePattern = "(,=:[!&|?{};";

    /// <summary>Splits a script into its pieces.</summary>
    /// <param name="source">The script.</param>
    /// <returns>The pieces, in order.</returns>
    internal static List<ScriptToken> Read(string source)
    {
        var tokens = new List<ScriptToken>();
        var at = 0;
        var line = 1;
        var depth = 0;
        while (at < source.Length)
        {
            var start = at;
            var kind = ReadOne(source, ref at, tokens);
            if (kind is { } found)
            {
                var text = source[start..at];
                tokens.Add(new(found, text, line, depth));
                depth += text == "{" ? 1 : 0;
                depth -= text == "}" ? 1 : 0;
            }

            line += source.AsSpan(start, at - start).Count('\n');
        }

        return tokens;
    }

    /// <summary>Reads one piece, or the white space before the next one.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">Where to read, moved past what was read.</param>
    /// <param name="before">The pieces read so far, which say whether a slash divides or starts a pattern.</param>
    /// <returns>What was read, or <see langword="null"/> for white space.</returns>
    private static ScriptTokenKind? ReadOne(string source, ref int at, List<ScriptToken> before)
    {
        var first = source[at];
        if (char.IsWhiteSpace(first))
        {
            at++;
            return null;
        }

        var rest = source.AsSpan(at);
        if (rest.StartsWith("//") || rest.StartsWith("/*"))
        {
            at = rest[1] == '/' ? EndOfLine(source, at) : EndOf(source, at + 1 + 1, "*/");
            return ScriptTokenKind.Comment;
        }

        if (StartsText(first, before))
        {
            at = EndOfText(source, at, first);
            return ScriptTokenKind.Text;
        }

        return ReadPlain(source, ref at);
    }

    /// <summary>Determines whether a character starts a text, a template or a pattern.</summary>
    /// <param name="first">The character.</param>
    /// <param name="before">The pieces read so far, which say whether a slash divides or starts a pattern.</param>
    /// <returns><see langword="true"/> for a quote, a backtick, or a slash that cannot be a division.</returns>
    private static bool StartsText(char first, List<ScriptToken> before) =>
        first is '\'' or '"' or '`' || (first == '/' && StartsPattern(before));

    /// <summary>Reads a number, a word or a mark.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">Where to read, moved past what was read.</param>
    /// <returns>What was read.</returns>
    private static ScriptTokenKind ReadPlain(string source, ref int at)
    {
        var first = source[at];
        if (char.IsAsciiDigit(first))
        {
            at = EndOfNumber(source, at);
            return ScriptTokenKind.Number;
        }

        if (IsWordStart(first))
        {
            while (at < source.Length && (IsWordStart(source[at]) || char.IsAsciiDigit(source[at])))
            {
                at++;
            }

            return ScriptTokenKind.Word;
        }

        at += source.AsSpan(at).StartsWith("=>") ? 1 + 1 : 1;
        return ScriptTokenKind.Mark;
    }

    /// <summary>Determines whether a character can start a name.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a letter, an underscore or a dollar sign.</returns>
    private static bool IsWordStart(char character) => char.IsLetter(character) || character is '_' or '$';

    /// <summary>Determines whether a slash that follows the pieces read so far starts a pattern.</summary>
    /// <param name="before">The pieces read so far.</param>
    /// <returns><see langword="true"/> when the slash cannot be a division.</returns>
    private static bool StartsPattern(List<ScriptToken> before)
    {
        for (var at = before.Count - 1; at >= 0; at--)
        {
            if (before[at].Kind == ScriptTokenKind.Comment)
            {
                continue;
            }

            return before[at].IsWord("return") || (before[at].Kind == ScriptTokenKind.Mark && BeforePattern.Contains(before[at].Text, StringComparison.Ordinal));
        }

        return true;
    }

    /// <summary>Finds the end of the line a place is on.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">The place.</param>
    /// <returns>The place of the line's end.</returns>
    private static int EndOfLine(string source, int at)
    {
        var end = source.IndexOf('\n', at);
        return end < 0 ? source.Length : end;
    }

    /// <summary>Finds the place after a closing mark.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">Where to look from.</param>
    /// <param name="close">The closing mark.</param>
    /// <returns>The place after the mark, or the script's end when it has none.</returns>
    private static int EndOf(string source, int at, string close)
    {
        var end = source.IndexOf(close, at, StringComparison.Ordinal);
        return end < 0 ? source.Length : end + close.Length;
    }

    /// <summary>Finds the place after a text, a template or a pattern, which ends at its opening mark again unless a backslash stands before it.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">The place of the opening mark.</param>
    /// <param name="mark">The opening mark.</param>
    /// <returns>The place after the closing mark, with a pattern's flags.</returns>
    private static int EndOfText(string source, int at, char mark)
    {
        at++;

        // Inside the square brackets of a pattern a slash is only a character, and does not end the pattern.
        var inClass = false;
        while (at < source.Length && (inClass || source[at] != mark))
        {
            inClass = mark == '/' && (inClass ? source[at] != ']' : source[at] == '[');
            at += source[at] == '\\' ? 1 + 1 : 1;
        }

        at = Math.Min(at + 1, source.Length);
        while (mark == '/' && at < source.Length && char.IsLetter(source[at]))
        {
            at++;
        }

        return at;
    }

    /// <summary>Finds the place after a number, which may be hexadecimal, hold underscores, or have an exponent with a sign.</summary>
    /// <param name="source">The script.</param>
    /// <param name="at">The place of the number's first digit.</param>
    /// <returns>The place after the number.</returns>
    private static int EndOfNumber(string source, int at)
    {
        // In a hexadecimal number an E is a digit, and not the start of an exponent that a sign may follow.
        var hexadecimal = source.AsSpan(at).StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        while (at < source.Length && (char.IsAsciiLetterOrDigit(source[at]) || source[at] is '_' or '.'))
        {
            at += !hexadecimal && IsSignedExponent(source.AsSpan(at)) ? 1 + 1 : 1;
        }

        return at;
    }

    /// <summary>Determines whether what follows in a number is the E of an exponent with a sign after it.</summary>
    /// <param name="rest">The number from a place on.</param>
    /// <returns><see langword="true"/> when the sign belongs to the number.</returns>
    private static bool IsSignedExponent(ReadOnlySpan<char> rest) =>
        rest.Length > 1 && rest[0] is 'e' or 'E' && rest[1] is '+' or '-';
}
