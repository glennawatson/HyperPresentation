// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Controls.Generator;

/// <summary>Measures the text of a layout.</summary>
internal static class LayoutStreamText
{
    /// <summary>The bytes of a two byte character, which is also what a surrogate takes counted as half of a pair's four.</summary>
    private const int TwoBytes = 2;

    /// <summary>The highest character that takes one byte.</summary>
    private const char LastOneByte = '\u007F';

    /// <summary>The highest character that takes two bytes.</summary>
    private const char LastTwoBytes = '߿';

    /// <summary>Gets the first character at or after a place that is no white space and no part of a comment.</summary>
    /// <param name="text">The text.</param>
    /// <param name="at">The place.</param>
    /// <returns>The place of the character, or the text's length.</returns>
    internal static int PastBlank(string text, int at)
    {
        while (at < text.Length)
        {
            if (char.IsWhiteSpace(text[at]))
            {
                at++;
                continue;
            }

            var next = at + 1;
            if (text[at] != '/' || next >= text.Length)
            {
                return at;
            }

            var block = text[next] == '*';
            var close = block ? "*/" : "\n";
            var end = text.IndexOf(close, next + 1, StringComparison.Ordinal);
            at = end < 0 ? text.Length : end + close.Length;
        }

        return text.Length;
    }

    /// <summary>Gets the bytes a character takes in UTF-8, counting a surrogate as half of a pair's four.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The bytes.</returns>
    internal static int Utf8Length(char character)
    {
        if (character <= LastOneByte)
        {
            return 1;
        }

        return character <= LastTwoBytes || char.IsSurrogate(character) ? TwoBytes : LayoutStream.MaxBytesPerChar;
    }
}
